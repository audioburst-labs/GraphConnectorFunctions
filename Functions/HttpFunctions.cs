using System.Net;
using GraphConnectorFunctions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace GraphConnectorFunctions.Functions;

public class HttpFunctions
{
    private readonly ILogger<HttpFunctions> _logger;
    private readonly IConfigurationService _configurationService;
    private readonly IGraphService _graphService;
    private readonly IAzureSearchService _azureSearchService;

    public HttpFunctions(
        ILogger<HttpFunctions> logger,
        IConfigurationService configurationService,
        IGraphService graphService,
        IAzureSearchService azureSearchService)
    {
        _logger = logger;
        _configurationService = configurationService;
        _graphService = graphService;
        _azureSearchService = azureSearchService;
    }

    [Function("ValidateConfiguration")]
    public async Task<HttpResponseData> ValidateConfiguration(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
    {
        _logger.LogInformation("ValidateConfiguration function triggered");

        try
        {
            var isValid = _configurationService.ValidateConfiguration();
            
            var response = req.CreateResponse(isValid ? HttpStatusCode.OK : HttpStatusCode.BadRequest);
            await response.WriteAsJsonAsync(new
            {
                isValid = isValid,
                message = isValid 
                    ? "Configuration is valid" 
                    : "Configuration validation failed. Check logs for details.",
                timestamp = DateTime.UtcNow
            });

            return response;
        }   
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ValidateConfiguration function");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("SetupConnection")]
    public async Task<HttpResponseData> SetupConnection(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("SetupConnection function triggered");

        try
        {
            // First validate configuration
            if (!_configurationService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Configuration validation failed. Cannot setup connection.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            // Setup the connection
            var success = await _graphService.SetupConnectionAsync();
            
            var response = req.CreateResponse(success ? HttpStatusCode.OK : HttpStatusCode.InternalServerError);
            await response.WriteAsJsonAsync(new
            {
                success = success,
                message = success 
                    ? "Connection setup completed successfully" 
                    : "Connection setup failed. Check logs for details.",
                timestamp = DateTime.UtcNow
            });

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SetupConnection function");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                success = false,
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("CheckStatus")]
    public async Task<HttpResponseData> CheckStatus(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("CheckStatus function triggered");

        try
        {
            // First validate configuration
            if (!_configurationService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Configuration validation failed. Cannot check status.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            // Check the connection status
            var status = await _graphService.CheckStatusAsync();
            
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            await response.WriteStringAsync(status);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CheckStatus function");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("RunCrawlManual")]
    public async Task<HttpResponseData> RunCrawlerManual(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("RunCrawlManual function triggered");

        try
        {
            // Validate configuration before running
            if (!_configurationService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Configuration validation failed. Cannot run crawl.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            // Run the crawl process
            await _graphService.RunCrawlAsync();

            var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new
            {
                success = true,
                message = "Crawl completed successfully",
                timestamp = DateTime.UtcNow
            });

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RunCrawlManual function");

            var errorResponse = req.CreateResponse(System.Net.HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                success = false,
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("UpdateSchema")]
    public async Task<HttpResponseData> UpdateSchema(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("UpdateSchema function triggered");

        try
        {
            if (!_configurationService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Configuration validation failed. Cannot update schema.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            var success = await _graphService.UpdateSchemaAsync();

            var response = req.CreateResponse(success ? HttpStatusCode.OK : HttpStatusCode.InternalServerError);
            await response.WriteAsJsonAsync(new
            {
                success,
                message = success ? "Schema update triggered successfully" : "Schema update failed. Check logs for details.",
                timestamp = DateTime.UtcNow
            });

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateSchema function");

            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                success = false,
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("GetConnectorItems")]
    public async Task<HttpResponseData> GetConnectorItems(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("GetConnectorItems function triggered");

        try
        {
            if (!_configurationService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Configuration validation failed. Cannot get connector items.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            var top = ParseTop(req.Url);
            var itemsJson = await _graphService.GetItemsAsync(top);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            await response.WriteStringAsync(itemsJson);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetConnectorItems function");

            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                success = false,
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    [Function("SetupAndUploadAzureSearch")]
    public async Task<HttpResponseData> SetupAndUploadAzureSearch(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("SetupAndUploadAzureSearch function triggered");

        try
        {
            if (!_azureSearchService.ValidateConfiguration())
            {
                var validationResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await validationResponse.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Azure AI Search configuration validation failed. Cannot create schema or upload data.",
                    timestamp = DateTime.UtcNow
                });
                return validationResponse;
            }

            var success = await _azureSearchService.SetupSchemaAndUploadDataAsync();

            var response = req.CreateResponse(success ? HttpStatusCode.OK : HttpStatusCode.InternalServerError);
            await response.WriteAsJsonAsync(new
            {
                success,
                message = success
                    ? "Azure AI Search schema created/updated and data upload completed successfully"
                    : "Azure AI Search schema/data operation failed. Check logs for details.",
                timestamp = DateTime.UtcNow
            });

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SetupAndUploadAzureSearch function");

            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteAsJsonAsync(new
            {
                success = false,
                error = "Internal server error",
                message = ex.Message,
                timestamp = DateTime.UtcNow
            });

            return errorResponse;
        }
    }

    private static int ParseTop(Uri url)
    {
        const int defaultTop = 10;
        const int maxTop = 100;

        var query = url.Query;
        if (string.IsNullOrWhiteSpace(query))
        {
            return defaultTop;
        }

        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kvp = part.Split('=', 2);
            if (kvp.Length == 2 && kvp[0].Equals("top", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(Uri.UnescapeDataString(kvp[1]), out var parsed))
                {
                    return Math.Clamp(parsed, 1, maxTop);
                }
            }
        }

        return defaultTop;
    }
}
