using Azure.Identity;
using GraphConnectorFunctions.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models.ExternalConnectors;
using Microsoft.Graph.Models.ODataErrors;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;
using System.Text;
using System.Net.Http.Headers;
using System.Text.Json;

namespace GraphConnectorFunctions.Services;

public interface IGraphService
{
    Task<bool> SetupConnectionAsync();
    Task<bool> UpdateSchemaAsync();
    Task<string> CheckStatusAsync();
    Task<string> GetItemsAsync(int top = 10);
    Task RunCrawlAsync();
}

public class GraphService : IGraphService
{
    private readonly IConfigurationService _configurationService;
    private readonly ILogger<GraphService> _logger;
    private readonly Lazy<GraphServiceClient> _graphClient;

    public GraphService(IConfigurationService configurationService, ILogger<GraphService> logger)
    {
        _configurationService = configurationService;
        _logger = logger;
        
        // Use Lazy<T> to defer initialization until first use
        _graphClient = new Lazy<GraphServiceClient>(() => InitializeGraphClient());
    }

    public async Task<string> GetItemsAsync(int top = 10)
    {
        try
        {
            _logger.LogInformation("Getting up to {Top} items from connector...", top);

            var settings = _configurationService.GetSettings();
            var graphClient = GetGraphClient();

            var itemsResponse = await graphClient.External.Connections[settings.GraphConnector.ConnectorId]
                .Items
                .GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Top = top;
                });

            var items = (itemsResponse?.Value ?? new List<ExternalItem>())
                .Select(i => new
                {
                    id = i.Id,
                    aclCount = i.Acl?.Count ?? 0,
                    content = i.Content?.Value,
                    properties = i.Properties?.AdditionalData
                });

            return JsonSerializer.Serialize(new
            {
                connectorId = settings.GraphConnector.ConnectorId,
                count = itemsResponse?.Value?.Count ?? 0,
                items
            }, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting connector items");
            return JsonSerializer.Serialize(new
            {
                error = "Failed to get connector items",
                message = ex.Message
            }, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    private GraphServiceClient InitializeGraphClient()
    {
        var settings = _configurationService.GetSettings();
        
        var clientSecretCredential = new ClientSecretCredential(
            settings.AzureAd.TenantId,
            settings.AzureAd.ClientId,
            settings.AzureAd.ClientSecret
        );

        return new GraphServiceClient(clientSecretCredential);
    }

    private GraphServiceClient GetGraphClient() => _graphClient.Value;

    public async Task<bool> SetupConnectionAsync()
    {
        try
        {
            _logger.LogInformation("Setting up Graph connector connection...");
            
            var settings = _configurationService.GetSettings();
            var graphClient = GetGraphClient();

            // Check if connection already exists
            try
            {
                var existingConnection = await graphClient.External.Connections[settings.GraphConnector.ConnectorId]
                    .GetAsync();
                
                if (existingConnection != null)
                {
                    _logger.LogInformation("Connection '{ConnectorId}' already exists", settings.GraphConnector.ConnectorId);
                    return true;
                }
            }
            catch (Exception)
            {
                // Connection doesn't exist, we'll create it
                _logger.LogInformation("Connection does not exist, creating new connection...");
            }

            // Create the external connection
            var newConnection = new ExternalConnection
            {
                Id = settings.GraphConnector.ConnectorId,
                Name = settings.GraphConnector.ConnectorName,
                Description = settings.GraphConnector.ConnectorDescription,
                State = ConnectionState.Draft,
                Configuration = new Configuration
                {
                    AuthorizedAppIds = new List<string>
                    {
                        settings.AzureAd.ClientId
                    }
                }
            };

            var createdConnection = await graphClient.External.Connections
                .PostAsync(newConnection);

            if (createdConnection != null)
            {
                _logger.LogInformation("Successfully created connection '{ConnectorId}'", settings.GraphConnector.ConnectorId);
                
                // Define the schema for the connection
                await DefineSchemaAsync(graphClient, settings.GraphConnector.ConnectorId);
                
                return true;
            }

            _logger.LogError("Failed to create connection");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting up connection");
            return false;
        }
    }

    private async Task DefineSchemaAsync(GraphServiceClient graphClient, string connectorId)
    {
        try
        {   
            _logger.LogInformation("Defining schema for connector '{ConnectorId}'...", connectorId);

            // Schema updates require the connection to be in Draft state.
            // Also, if a schema already exists, delete it first so we can recreate it cleanly.
            await EnsureConnectionInDraftStateAsync(graphClient, connectorId);
            //await DeleteSchemaIfExistsAsync(graphClient, connectorId);

            var schemaPayload = """
                {
                  "baseType": "microsoft.graph.externalItem",
                  "properties": [
                    {
                      "name": "title",
                      "type": "string",
                      "isQueryable": true,
                      "isSearchable": true,
                      "isRetrievable": true,
                      "isRefinable": false,
                      "labels": ["title"]
                    },
                    {
                      "name": "content",
                      "type": "string",
                      "isQueryable": true,
                      "isSearchable": true,
                      "isRetrievable": true,
                      "isRefinable": false,
                      "labels": ["content"]
                    },
                    {
                      "name": "url",
                      "type": "string",
                      "isQueryable": false,
                      "isSearchable": false,
                      "isRetrievable": true,
                      "isRefinable": false,
                      "labels": ["url"]
                    },
                    {
                      "name": "iconUrl",
                      "type": "string",
                      "isQueryable": false,
                      "isSearchable": false,
                      "isRetrievable": true,
                      "isRefinable": false,
                      "labels": ["iconUrl"]
                    }
                  ]
                }
                """;

            _logger.LogInformation(
                "Schema payload (for troubleshooting): {Schema}",
                schemaPayload);

            try
            {
                var requestInfo = new RequestInformation
                {
                    HttpMethod = Method.PATCH,
                    UrlTemplate = "{+baseurl}/external/connections/{externalConnection%2Did}/schema",
                    PathParameters = new Dictionary<string, object>
                    {
                        ["externalConnection%2Did"] = connectorId
                    }
                };

                requestInfo.SetStreamContent(
                    new MemoryStream(Encoding.UTF8.GetBytes(schemaPayload)),
                    "application/json");

                var errorMapping = new Dictionary<string, ParsableFactory<IParsable>>
                {
                    { "4XX", ODataError.CreateFromDiscriminatorValue },
                    { "5XX", ODataError.CreateFromDiscriminatorValue }
                };

                await graphClient.RequestAdapter.SendNoContentAsync(requestInfo, errorMapping, default);
            }
            catch (ODataError ex)
            {
                _logger.LogError(
                    "Schema request failed. Code: {Code}, Message: {Message}, InnerError: {InnerError}",
                    ex.Error?.Code,
                    ex.Error?.Message,
                    ex.Error?.InnerError is null ? "n/a" : JsonSerializer.Serialize(ex.Error.InnerError));
                throw;
            }
            catch (ApiException ex)
            {
                _logger.LogError(
                    ex,
                    "Graph returned an error while creating/updating the schema for connector '{ConnectorId}'. StatusCode: {StatusCode}, ResponseHeaders: {Headers}",
                    connectorId,
                    ex.ResponseStatusCode,
                    ex.ResponseHeaders is null ? "n/a" : JsonSerializer.Serialize(ex.ResponseHeaders));
                throw;
            }

            _logger.LogInformation("Schema provisioning started for connector '{ConnectorId}'", connectorId);
            await WaitForSchemaProvisioningAsync(graphClient, connectorId);
            _logger.LogInformation("Schema provisioning completed for connector '{ConnectorId}'", connectorId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error defining schema for connector '{ConnectorId}'", connectorId);
            throw;
        }
    }

    private async Task EnsureConnectionInDraftStateAsync(GraphServiceClient graphClient, string connectorId)
    {
        var connection = await graphClient.External.Connections[connectorId].GetAsync();

        if (connection?.State == ConnectionState.Draft)
        {
            return;
        }

        _logger.LogInformation(
            "Connection '{ConnectorId}' is in state '{State}'. Switching to Draft to update schema...",
            connectorId,
            connection?.State?.ToString() ?? "Unknown");

        await graphClient.External.Connections[connectorId].PatchAsync(new ExternalConnection
        {
            State = ConnectionState.Draft
        });

        // Give the service a moment to reflect the state change.
        await Task.Delay(TimeSpan.FromSeconds(2));
    }

    private async Task DeleteSchemaIfExistsAsync(GraphServiceClient graphClient, string connectorId)
    {
        try
        {
            _logger.LogInformation("Deleting existing schema for connector '{ConnectorId}' (if any)...", connectorId);

            // Microsoft.Graph 5.42.0 doesn't currently surface a strongly-typed DeleteAsync() for the schema request builder.
            // Issue a raw DELETE to /external/connections/{id}/schema via the Kiota request adapter.
            var requestInfo = new RequestInformation
            {
                HttpMethod = Method.DELETE,
                UrlTemplate = "{+baseurl}/external/connections/{externalConnection%2Did}/schema",
                PathParameters = new Dictionary<string, object>
                {
                    ["externalConnection%2Did"] = connectorId
                }
            };

            await graphClient.RequestAdapter.SendNoContentAsync(requestInfo, default);

            _logger.LogInformation("Existing schema deleted for connector '{ConnectorId}'", connectorId);

            // Small delay to avoid racing the subsequent PatchAsync call.
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
        catch (ApiException ex) when (ex.ResponseStatusCode == 404)
        {
            // No schema exists yet.
            _logger.LogInformation("No existing schema found for connector '{ConnectorId}'.", connectorId);
        }
    }

    private async Task WaitForSchemaProvisioningAsync(GraphServiceClient graphClient, string connectorId)
    {
        const int maxRetries = 60; // 60 attempts
        const int delaySeconds = 5; // 5 seconds between checks
        int attempt = 0;

        while (attempt < maxRetries)
        {
            attempt++;

            try
            {
                var connection = await graphClient.External.Connections[connectorId].GetAsync();

                if (connection?.State == ConnectionState.Ready)
                {
                    _logger.LogInformation("Schema provisioning completed. Connection is ready after {Seconds} seconds", attempt * delaySeconds);
                    return;
                }

                if (connection?.State == ConnectionState.Draft)
                {
                    _logger.LogInformation("Schema provisioning in progress... (attempt {Attempt}/{MaxRetries})", attempt, maxRetries);
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                    continue;
                }

                // Handle unexpected states
                _logger.LogWarning("Unexpected connection state: {State}", connection?.State?.ToString() ?? "null");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error checking schema provisioning status (attempt {Attempt}/{MaxRetries})", attempt, maxRetries);
            }

            await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
        }

        throw new TimeoutException($"Schema provisioning did not complete within {maxRetries * delaySeconds} seconds");
    }
    public async Task<string> CheckStatusAsync()
    {
        try
        {
            _logger.LogInformation("Checking connection status...");
            
            var settings = _configurationService.GetSettings();
            var graphClient = GetGraphClient();

            var connection = await graphClient.External.Connections[settings.GraphConnector.ConnectorId]
                .GetAsync();

            if (connection == null)
            {
                _logger.LogWarning("Connection '{ConnectorId}' not found", settings.GraphConnector.ConnectorId);
                return $"Connection '{settings.GraphConnector.ConnectorId}' not found";
            }

            var status = new
            {
                Id = connection.Id,
                Name = connection.Name,
                State = connection.State?.ToString() ?? "Unknown",
                Description = connection.Description
            };

            _logger.LogInformation("Connection status: {Status}", System.Text.Json.JsonSerializer.Serialize(status));
            
            return System.Text.Json.JsonSerializer.Serialize(status, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking connection status");
            return $"Error: {ex.Message}";
        }
    }

    public async Task RunCrawlAsync()
    {
        try
        {
            _logger.LogInformation("Starting crawl process...");

            await IngestGoldenAsync();

            _logger.LogInformation("Crawl process completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during crawl process");
            throw;
        }
    }

    private async Task IngestGoldenAsync()
    {
        var settings = _configurationService.GetSettings();
        _logger.LogInformation("Ingesting Data...");
        List<GoldenEntry> entries = await GetAPIData();
        var graphClient = GetGraphClient();
        int counter = 0;
        foreach (var entry in entries)
        {
            try
            {
                var externalItem = CreateGoldenEntryExternalItem(entry);
                if (externalItem == null)
                {
                    _logger.LogWarning("Skipping entry with missing volunteer name: {Id}", $"golden_{entry.opportunity.id}");
                    continue;
                }
                else
                {
                    graphClient.External.Connections[settings.GraphConnector.ConnectorId]
                        .Items[externalItem.Id]
                        .PutAsync(externalItem);
                    Thread.Sleep(100);
                    counter++;
                    if (counter % 10 == 0)
                    {
                        _logger.LogInformation("Processed {Count} Golden Entities...", counter);
                        Thread.Sleep(500); // Sleep for 1 second after every 10 items to avoid overwhelming the API
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ingesting Golden Enity: {Id}", $"golden_{entry.opportunity.id}_{entry.volunteer.id}");
            }
        }

        _logger.LogInformation("Completed ingesting opportunities");
    }

    public async Task<List<GoldenEntry>> GetAPIData()
    {
        var settings = _configurationService.GetSettings();
        int offset = 0;
        int pageSize = 100;
        bool moreData = true;
        List<GoldenEntry> entries = new List<GoldenEntry>();
        while (moreData)
        {
            using (var _client = GetClient(settings))
            {
                string url = $"{settings.Api.BaseUrl}?limit={pageSize}&offset={offset}";
                HttpResponseMessage response = await _client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync();
                var batch = JsonSerializer.Deserialize<List<GoldenEntry>>(json);
                if (batch != null && batch.Count > 0)
                {
                    entries.AddRange(batch);
                    Console.WriteLine($"Retrieved {batch.Count} entries. Total so far: {entries.Count}");
                    offset += pageSize;
                }
                else
                {
                    moreData = false;
                }
            }
        }
        return entries;

    }

    public HttpClient GetClient(AppSettings settings)
    {
        var _client = new HttpClient();
        // Set Bearer token authentication
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", settings.Api.BearerToken);
        // Add User-Agent header
        _client.DefaultRequestHeaders.Add("User-Agent", settings.Api.UserAgent);
        // Add X-Golden-API-Key header
        _client.DefaultRequestHeaders.Add(settings.Api.APIKeyName, settings.Api.APIKeyValue);
        return _client;
    }

    private ExternalItem CreateGoldenEntryExternalItem(GoldenEntry entry)
    {
        bool addACL = false;

        if (entry.volunteer != null)
        {
            {
                entry.volunteer.name = $"{entry.volunteer.firstName} {entry.volunteer.lastName}".Trim();
            }
            if (entry.volunteer.dateOfBirth == null || entry.volunteer.dateOfBirth.Value.Year < 1000)
            {
                entry.volunteer.dateOfBirth = new DateTime(1900, 1, 1);
            }

            string location = entry.opportunity.location == null ? "Unknown" : entry.opportunity.location.address;
            string qna = string.Join(", ", from e in entry.registration.answers ?? new List<Answer>() select $"{e.question} {e.AnswerAsString}");
            string contentText = $"Organization:\n* Name: {entry.opportunity.name}\n" +
                $"Opportunity:\n * ID: {entry.opportunity.id}\n* Name:{entry.opportunity.name}\n* Status: {entry.opportunity.status}\n* Description: {entry.opportunity.description}\n" +
                $"* Location: {location}\n* Contact: {entry.opportunity.contactName} {entry.opportunity.contactNumber}\n" +
                $"Volunteer:\n * ID: {entry.volunteer.id}\n* Name: {entry.volunteer.name}\n* Email: {entry.volunteer.email}\n* Phone: {entry.volunteer.phone}\n* Is 18+: {entry.volunteer.is18Plus}\n" +
                $"* Emergency Contact: {entry.volunteer.emergencyContactName} {entry.volunteer.emergencyContactNumber}\n* Date of Birth: {entry.volunteer.dateOfBirth}\n" +
                $"* Shirt Size: {entry.volunteer.unisexShirtSize} {entry.volunteer.shirtSize}\n* Questions and Answers: {qna}\n\nRegistrationData:\n";
            string contentString = string.Join(", ", from e in entry.volunteer.volunteerQuestionAnswers ?? new List<VolunteerQuestionAnswer>() select $"{e.question} {e.AnswerAsString}");
            contentString += "\n" + string.Join(", ", from e in entry.registration.answers ?? new List<Answer>() select $"{e.question} {e.AnswerAsString}");

            contentString = contentText + contentString;

            var properties = new Properties
            {
                AdditionalData = new Dictionary<string, object>
                {
                    //["Organization_ID"] = entry.organization.id,
                    //["Organization_Name"] = entry.organization.name,
                    //["Opportunity_ID"] = entry.opportunity.id,
                    //["Opportunity_Type"] = entry.opportunity.type,
                    //["Opportunity_Name"] = entry.opportunity.name,
                    //["Opportunity_Status"] = entry.opportunity.status,
                    //["Opportunity_Description"] = entry.opportunity.description,
                    //["Opportunity_Location"] = entry.opportunity.location == null ? "Unknown" : entry.opportunity.location.address,
                    //["Opportunity_Contact"] = $"{entry.opportunity.contactName} {entry.opportunity.contactNumber}",
                    //["Volunteer_ID"] = entry.volunteer.id,
                    //["Volunteer_Name"] = entry.volunteer.name ?? $"{entry.volunteer.firstName} {entry.volunteer.lastName}".Trim(),
                    //["Volunteer_Email"] = entry.volunteer.email,
                    //["Volunteer_Phone"] = $"{entry.volunteer.phoneCountry} {entry.volunteer.phone}",
                    //["Volunteer_Is18Plus"] = entry.volunteer.is18Plus,
                    //["Volunteer_EmergencyContact"] = $"{entry.volunteer.emergencyContactName} {entry.volunteer.emergencyContactNumber}",
                    //["Volunteer_DateOfBirth"] = entry.volunteer.dateOfBirth,
                    //["Volunteer_Shirt"] = $"{entry.volunteer.unisexShirtSize} {entry.volunteer.shirtSize}",
                    //["Registration_ID"] = entry.registration.id,
                    //["Registration_Status"] = entry.registration.status,
                    //["Registration_CreatedAt"] = entry.registration.createdAt,
                    //["Registration_UpdatedAt"] = entry.registration.updatedAt,
                    //["Registration_Hours"] = entry.registration.hours,
                    //["Registration_Value"] = entry.registration.value,
                    ["lastModified"] = entry.registration.updatedAt,
                    ["url"] = $"https://app.volunteermatch.org/volopps/{entry.opportunity.id}/?ref=apivolunteer",
                    ["iconUrl"] = "https://res.cdn.office.net/midgard/versionless/fluentui-resources/1.1.1/assets/brand-icons/product/svg/teams_24x1.svg",
                    ["content"] = contentString,
                    ["description"] = contentString,
                    ["title"] = $"{entry.organization.name} - {entry.opportunity.name} - {entry.volunteer.name}"
                }
            };

            var content = new ExternalItemContent
            {
                Type = ExternalItemContentType.Text,
                Value = contentString
            };

            //Let's Discuss the need and usage for this ACL
            if (addACL && 1 == 2)
            {
                return new ExternalItem
                {
                    Id = $"{entry.organization.id}_{entry.opportunity.id}_{entry.volunteer.id}_{entry.registration.id}",
                    Properties = properties,
                    Content = content,
                    Acl = new List<Acl>
            {
                new Acl
                {
                    Type = AclType.User,
                    Value = entry.volunteer.email,
                    AccessType = AccessType.Grant
                }
            }
                };
            }

            return new ExternalItem
            {
                Id = $"{entry.organization.id}_{entry.opportunity.id}_{entry.volunteer.id}_{entry.registration.id}",
                Properties = properties,
                Content = content,
                Acl = new List<Acl>
            {
                new Acl
                {
                    Type = AclType.Everyone,
                    Value = "everyone",
                    AccessType = AccessType.Grant
                }
            }
            };
        }

        return null;
    }

    public async Task<bool> UpdateSchemaAsync()
    {
        try
        {
            var settings = _configurationService.GetSettings();
            var graphClient = GetGraphClient();

            _logger.LogInformation("Updating schema for connection '{ConnectorId}'...", settings.GraphConnector.ConnectorId);

            // Ensure the connection exists
            var existingConnection = await graphClient.External.Connections[settings.GraphConnector.ConnectorId].GetAsync();
            if (existingConnection is null)
            {
                _logger.LogError("Connection '{ConnectorId}' not found. Run SetupConnection first.", settings.GraphConnector.ConnectorId);
                return false;
            }

            await DefineSchemaAsync(graphClient, settings.GraphConnector.ConnectorId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating schema");
            return false;
        }
    }
}
