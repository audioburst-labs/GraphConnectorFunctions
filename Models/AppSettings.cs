namespace GraphConnectorFunctions.Models;

public class AzureAdSettings
{
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}

public class GraphConnectorSettings
{
    public string ConnectorId { get; set; } = string.Empty;
    public string ConnectorName { get; set; } = string.Empty;
    public string ConnectorDescription { get; set; } = string.Empty;
}

public class AppSettings
{
    public AzureAdSettings AzureAd { get; set; } = new();
    public GraphConnectorSettings GraphConnector { get; set; } = new();
    public ApiSettings Api { get; set; } = new();
    public AzureSearchSettings AzureSearch { get; set; } = new();
}

public class ApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string APIKeyValue { get; set; } = string.Empty;
    public string APIKeyName { get; set; } = string.Empty;
    public string BearerToken { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
}

public class AzureSearchSettings
{
    public string Endpoint { get; set; } = string.Empty;
    public string AdminKey { get; set; } = string.Empty;
    public string IndexName { get; set; } = string.Empty;
}
