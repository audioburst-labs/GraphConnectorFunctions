using GraphConnectorFunctions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddEnvironmentVariables();
        
        if (context.HostingEnvironment.IsDevelopment())
        {
            config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true);
        }
    })
    .ConfigureFunctionsWorkerDefaults()  // Add this - important for isolated worker
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Use Scoped instead of Singleton to avoid startup blocking
        services.AddScoped<IConfigurationService, ConfigurationService>();
        services.AddScoped<IGraphService, GraphService>();
        services.AddScoped<IAzureSearchService, AzureSearchService>();

        services.AddLogging();
    })
    .Build();

host.Run();
