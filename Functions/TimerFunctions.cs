using GraphConnectorFunctions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GraphConnectorFunctions.Functions;

public class TimerFunctions
{
    private readonly ILogger<TimerFunctions> _logger;
    private readonly IConfigurationService _configurationService;
    private readonly IGraphService _graphService;

    public TimerFunctions(
        ILogger<TimerFunctions> logger,
        IConfigurationService configurationService,
        IGraphService graphService)
    {
        _logger = logger;
        _configurationService = configurationService;
        _graphService = graphService;
    }

    /// <summary>
    /// Timer-triggered function that runs crawl process.
    /// Default schedule: Every hour at minute 0
    /// NCRONTAB format: {second} {minute} {hour} {day} {month} {day-of-week}
    /// To change schedule, modify the schedule parameter.
    /// Examples:
    /// - "0 0 * * * *" = Every hour
    /// - "0 */30 * * * *" = Every 30 minutes
    /// - "0 0 */6 * * *" = Every 6 hours
    /// - "0 0 2 * * *" = Daily at 2:00 AM
    /// </summary>
    [Function("RunCrawl")]
    public async Task RunCrawl(
        [TimerTrigger("0 0 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("RunCrawl timer function triggered at: {Time}", DateTime.UtcNow);

        if (timerInfo.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next timer schedule at: {NextRun}", timerInfo.ScheduleStatus.Next);
        }
        return;
        try
        {
            // Validate configuration before running
            if (!_configurationService.ValidateConfiguration())
            {
                _logger.LogError("Configuration validation failed. Skipping crawl.");
                return;
            }

            _logger.LogInformation("Configuration validated successfully. Starting crawl...");

            // Run the crawl process
            await _graphService.RunCrawlAsync();

            _logger.LogInformation("RunCrawl completed successfully at: {Time}", DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RunCrawl timer function");
            // In production, you might want to:
            // - Send alerts
            // - Update monitoring dashboards
            // - Retry with exponential backoff
            throw;
        }
    }

    /*
    /// <summary>
    /// Optional: Manual trigger for testing crawl functionality
    /// Can be called via HTTP to trigger crawl on-demand
    /// </summary>
    [Function("RunCrawlManual")]
    public async Task<Microsoft.Azure.Functions.Worker.Http.HttpResponseData> RunCrawlManual(
        [Microsoft.Azure.Functions.Worker.Http.HttpTrigger(
            Microsoft.Azure.Functions.Worker.AuthorizationLevel.Function, 
            "post")] Microsoft.Azure.Functions.Worker.Http.HttpRequestData req)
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
    */
}
