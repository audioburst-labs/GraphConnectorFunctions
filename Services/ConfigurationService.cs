using GraphConnectorFunctions.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GraphConnectorFunctions.Services;

public interface IConfigurationService
{
    AppSettings GetSettings();
    bool ValidateConfiguration();
}

public class ConfigurationService : IConfigurationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ConfigurationService> _logger;
    private AppSettings? _cachedSettings;

    public ConfigurationService(IConfiguration configuration, ILogger<ConfigurationService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public AppSettings GetSettings()
    {
        if (_cachedSettings != null)
        {
            return _cachedSettings;
        }

        _cachedSettings = new AppSettings
        {
            AzureAd = new AzureAdSettings
            {
                TenantId = _configuration["AzureAd_TenantId"] ?? string.Empty,
                ClientId = _configuration["AzureAd_ClientId"] ?? string.Empty,
                ClientSecret = _configuration["AzureAd_ClientSecret"] ?? string.Empty
            },
            GraphConnector = new GraphConnectorSettings
            {
                ConnectorId = _configuration["GraphConnector_ConnectorId"] ?? string.Empty,
                ConnectorName = _configuration["GraphConnector_ConnectorName"] ?? string.Empty,
                ConnectorDescription = _configuration["GraphConnector_ConnectorDescription"] ?? string.Empty
            },
            Api = new ApiSettings
            {
                BaseUrl = _configuration["Api_BaseUrl"] ?? string.Empty,
                APIKeyValue = _configuration["Api_APIKeyValue"],
                APIKeyName = _configuration["Api_APIKeyName"],
                BearerToken = _configuration["Api_BearerToken"],
                UserAgent = _configuration["Api_UserAgent"]
            },
            AzureSearch = new AzureSearchSettings
            {
                Endpoint = _configuration["AzureSearch_Endpoint"] ?? string.Empty,
                AdminKey = _configuration["AzureSearch_AdminKey"] ?? string.Empty,
                IndexName = _configuration["AzureSearch_IndexName"] ?? string.Empty
            }
        };

        _logger.LogInformation($"Configuration settings loaded successfully: {_cachedSettings.Api.BaseUrl}");
        return _cachedSettings;
    }

    public bool ValidateConfiguration()
    {
        try
        {
            var settings = GetSettings();
            
            _logger.LogInformation("Validating Azure AD configuration...");
            
            // Validate Azure AD settings
            if (string.IsNullOrWhiteSpace(settings.AzureAd.TenantId))
            {
                _logger.LogError("AzureAd_TenantId is missing or empty");
                return false;
            }

            if (!Guid.TryParse(settings.AzureAd.TenantId, out _))
            {
                _logger.LogError("AzureAd_TenantId is not a valid GUID");
                return false;
            }

            if (string.IsNullOrWhiteSpace(settings.AzureAd.ClientId))
            {
                _logger.LogError("AzureAd_ClientId is missing or empty");
                return false;
            }

            if (!Guid.TryParse(settings.AzureAd.ClientId, out _))
            {
                _logger.LogError("AzureAd_ClientId is not a valid GUID");
                return false;
            }

            if (string.IsNullOrWhiteSpace(settings.AzureAd.ClientSecret))
            {
                _logger.LogError("AzureAd_ClientSecret is missing or empty");
                return false;
            }

            _logger.LogInformation("Validating Graph Connector configuration...");
            
            // Validate Graph Connector settings
            if (string.IsNullOrWhiteSpace(settings.GraphConnector.ConnectorId))
            {
                _logger.LogError("GraphConnector_ConnectorId is missing or empty");
                return false;
            }

            if (string.IsNullOrWhiteSpace(settings.GraphConnector.ConnectorName))
            {
                _logger.LogError("GraphConnector_ConnectorName is missing or empty");
                return false;
            }

            if (string.IsNullOrWhiteSpace(settings.GraphConnector.ConnectorDescription))
            {
                _logger.LogError("GraphConnector_ConnectorDescription is missing or empty");
                return false;
            }

            _logger.LogInformation("Configuration validation successful");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating configuration");
            return false;
        }
    }
}
