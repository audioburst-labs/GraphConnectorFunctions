using System.Net.Http.Headers;
using System.Text.Json;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using GraphConnectorFunctions.Models;
using Microsoft.Extensions.Logging;

namespace GraphConnectorFunctions.Services;

public interface IAzureSearchService
{
    bool ValidateConfiguration();
    Task<bool> SetupSchemaAndUploadDataAsync();
}

public class AzureSearchService : IAzureSearchService
{
    private readonly IConfigurationService _configurationService;
    private readonly ILogger<AzureSearchService> _logger;

    public AzureSearchService(IConfigurationService configurationService, ILogger<AzureSearchService> logger)
    {
        _configurationService = configurationService;
        _logger = logger;
    }

    public bool ValidateConfiguration()
    {
        var settings = _configurationService.GetSettings();

        if (!Uri.TryCreate(settings.AzureSearch.Endpoint, UriKind.Absolute, out _))
        {
            _logger.LogError("AzureSearch_Endpoint is missing or invalid");
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.AzureSearch.AdminKey))
        {
            _logger.LogError("AzureSearch_AdminKey is missing or empty");
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.AzureSearch.IndexName))
        {
            _logger.LogError("AzureSearch_IndexName is missing or empty");
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.Api.BaseUrl))
        {
            _logger.LogError("Api_BaseUrl is missing or empty");
            return false;
        }

        return true;
    }

    public async Task<bool> SetupSchemaAndUploadDataAsync()
    {
        if (!ValidateConfiguration())
        {
            return false;
        }

        try
        {
            var settings = _configurationService.GetSettings();
            var endpoint = new Uri(settings.AzureSearch.Endpoint);
            var credential = new AzureKeyCredential(settings.AzureSearch.AdminKey);

            var indexClient = new SearchIndexClient(endpoint, credential);
            var searchClient = new SearchClient(endpoint, settings.AzureSearch.IndexName, credential);

            await CreateOrUpdateIndexAsync(indexClient, settings.AzureSearch.IndexName);

            var entries = await GetApiDataAsync(settings);
            _logger.LogInformation("Retrieved {Count} records from source API for Azure AI Search upload", entries.Count);

            var documents = new List<SearchDocument>();
            foreach (var entry in entries)
            {
                try
                {
                    var document = CreateDocument(entry);
                    if (document is not null)
                    {
                        documents.Add(document);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Skipping one record due to document mapping failure");
                }
            }

            if (documents.Count == 0)
            {
                _logger.LogWarning("No records found to upload to Azure AI Search index '{IndexName}'", settings.AzureSearch.IndexName);
                return false;
            }

            const int batchSize = 500;
            var uploadedCount = 0;
            var failedCount = 0;

            foreach (var batch in documents.Chunk(batchSize))
            {
                var response = await searchClient.IndexDocumentsAsync(
                    IndexDocumentsBatch.MergeOrUpload(batch),
                    new IndexDocumentsOptions { ThrowOnAnyError = false });

                uploadedCount += response.Value.Results.Count(result => result.Succeeded);

                var failed = response.Value.Results.Where(result => !result.Succeeded).ToList();
                if (failed.Count > 0)
                {
                    failedCount += failed.Count;
                    _logger.LogWarning("Failed to upload {FailedCount} items in current batch", failed.Count);

                    foreach (var item in failed.Take(10))
                    {
                        _logger.LogWarning(
                            "Indexing failure. Key: {Key}, Status: {Status}, Error: {ErrorMessage}",
                            item.Key,
                            item.Status,
                            item.ErrorMessage ?? "n/a");
                    }
                }
            }

            _logger.LogInformation(
                "Azure AI Search upload complete for index '{IndexName}'. Uploaded {UploadedCount}/{TotalCount} items. Failed: {FailedCount}",
                settings.AzureSearch.IndexName,
                uploadedCount,
                documents.Count,
                failedCount);

            if (uploadedCount == 0 || failedCount > 0)
            {
                _logger.LogWarning("Azure AI Search indexing completed with failures. Check warning logs for item-level errors.");
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating schema or uploading data to Azure AI Search");
            return false;
        }
    }

    private async Task CreateOrUpdateIndexAsync(SearchIndexClient indexClient, string indexName)
    {
        var fields = new List<SearchField>
        {
            new SimpleField("id", SearchFieldDataType.String) { IsKey = true, IsFilterable = true },
            new SearchableField("title") { IsSortable = true },
            new SearchableField("content"),
            new SearchableField("description"),
            new SimpleField("url", SearchFieldDataType.String),
            new SimpleField("iconUrl", SearchFieldDataType.String),
            new SimpleField("organizationId", SearchFieldDataType.String) { IsFilterable = true },
            new SimpleField("opportunityId", SearchFieldDataType.String) { IsFilterable = true },
            new SimpleField("volunteerId", SearchFieldDataType.String) { IsFilterable = true },
            new SimpleField("registrationId", SearchFieldDataType.String) { IsFilterable = true },
            new SimpleField("lastModified", SearchFieldDataType.DateTimeOffset) { IsFilterable = true, IsSortable = true }
        };

        var index = new SearchIndex(indexName)
        {
            Fields = fields
        };

        await indexClient.CreateOrUpdateIndexAsync(index);
        _logger.LogInformation("Azure AI Search index '{IndexName}' schema created/updated", indexName);
    }

    private async Task<List<GoldenEntry>> GetApiDataAsync(AppSettings settings)
    {
        var offset = 0;
        const int pageSize = 100;
        var moreData = true;
        var entries = new List<GoldenEntry>();

        while (moreData)
        {
            using var client = GetClient(settings);
            var url = $"{settings.Api.BaseUrl}?limit={pageSize}&offset={offset}";
            var response = await client.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            var batch = JsonSerializer.Deserialize<List<GoldenEntry>>(json);

            if (batch is { Count: > 0 })
            {
                entries.AddRange(batch);
                offset += pageSize;
                continue;
            }

            moreData = false;
        }

        return entries;
    }

    private HttpClient GetClient(AppSettings settings)
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", settings.Api.BearerToken);
        client.DefaultRequestHeaders.Add("User-Agent", settings.Api.UserAgent);
        client.DefaultRequestHeaders.Add(settings.Api.APIKeyName, settings.Api.APIKeyValue);
        return client;
    }

    private SearchDocument? CreateDocument(GoldenEntry entry)
    {
        if (entry.volunteer is null)
        {
            return null;
        }

        entry.volunteer.name = $"{entry.volunteer.firstName} {entry.volunteer.lastName}".Trim();

        if (entry.volunteer.dateOfBirth == null || entry.volunteer.dateOfBirth.Value.Year < 1000)
        {
            entry.volunteer.dateOfBirth = new DateTime(1900, 1, 1);
        }

        var location = entry.opportunity.location == null ? "Unknown" : entry.opportunity.location.address;
        var qna = string.Join(", ",
            from e in entry.registration.answers ?? new List<Answer>()
            select $"{e.question} {e.AnswerAsString}");

        var contentText = $"Organization:\n* Name: {entry.opportunity.name}\n" +
                          $"Opportunity:\n * ID: {entry.opportunity.id}\n* Name:{entry.opportunity.name}\n* Status: {entry.opportunity.status}\n* Description: {entry.opportunity.description}\n" +
                          $"* Location: {location}\n* Contact: {entry.opportunity.contactName} {entry.opportunity.contactNumber}\n" +
                          $"Volunteer:\n * ID: {entry.volunteer.id}\n* Name: {entry.volunteer.name}\n* Email: {entry.volunteer.email}\n* Phone: {entry.volunteer.phone}\n* Is 18+: {entry.volunteer.is18Plus}\n" +
                          $"* Emergency Contact: {entry.volunteer.emergencyContactName} {entry.volunteer.emergencyContactNumber}\n* Date of Birth: {entry.volunteer.dateOfBirth}\n" +
                          $"* Shirt Size: {entry.volunteer.unisexShirtSize} {entry.volunteer.shirtSize}\n* Questions and Answers: {qna}\n\nRegistrationData:\n";

        var contentString = string.Join(", ",
            from e in entry.volunteer.volunteerQuestionAnswers ?? new List<VolunteerQuestionAnswer>()
            select $"{e.question} {e.AnswerAsString}");

        contentString += "\n" + string.Join(", ",
            from e in entry.registration.answers ?? new List<Answer>()
            select $"{e.question} {e.AnswerAsString}");

        contentString = contentText + contentString;

        var id = $"{entry.organization.id}_{entry.opportunity.id}_{entry.volunteer.id}_{entry.registration.id}";

        return new SearchDocument
        {
            ["id"] = id,
            ["title"] = $"{entry.organization.name} - {entry.opportunity.name} - {entry.volunteer.name}",
            ["content"] = contentString,
            ["description"] = contentString,
            ["url"] = $"https://app.volunteermatch.org/volopps/{entry.opportunity.id}/?ref=apivolunteer",
            ["iconUrl"] = "https://res.cdn.office.net/midgard/versionless/fluentui-resources/1.1.1/assets/brand-icons/product/svg/teams_24x1.svg",
            ["organizationId"] = entry.organization.id,
            ["opportunityId"] = entry.opportunity.id,
            ["volunteerId"] = entry.volunteer.id,
            ["registrationId"] = entry.registration.id,
            ["lastModified"] = entry.registration.updatedAt == default
                ? DateTimeOffset.UtcNow
                : new DateTimeOffset(DateTime.SpecifyKind(entry.registration.updatedAt, DateTimeKind.Utc))
        };
    }
}
