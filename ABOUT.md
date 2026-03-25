# Graph Connector Azure Functions

This Azure Functions solution provides HTTP-triggered and timer-triggered functions for managing a Microsoft Graph connector that integrates volunteer opportunities from a PostgreSQL database.

## Functions Overview

### HTTP-Triggered Functions

1. **ValidateConfiguration** (`GET/POST api/ValidateConfiguration`)
   - Validates all required environment variables
   - Checks Azure AD configuration (TenantId, ClientId, ClientSecret)
   - Validates Graph Connector settings (ConnectorId, ConnectorName, ConnectorDescription)
   - Returns JSON response with validation status

2. **SetupConnection** (`POST api/SetupConnection`)
   - Creates the Microsoft Graph external connection
   - Defines the schema for volunteer opportunity items
   - Validates configuration before setup
   - Returns JSON response with setup status

3. **CheckStatus** (`GET api/CheckStatus`)
   - Retrieves current status of the Graph connector
   - Returns connection details (Id, Name, State, Description)
   - Validates configuration before checking status

3. **CheckStatus** (`GET api/RunCrawlManual`)
   - Crawls volunteer data and pushes to Microsoft Graph
   - Validates configuration before execution
   - Can be customized with different schedules using NCRONTAB format
   - HTTP version of the timer-triggered crawl function for manual execution

### Timer-Triggered Functions

4. **RunCrawl** (Timer: Every hour)
   - Automatically runs on a schedule (default: every hour)
   - Crawls volunteer data and pushes to Microsoft Graph
   - Validates configuration before execution
   - Can be customized with different schedules using NCRONTAB format

## Project Structure

```
GraphConnectorFunctions/
├── Functions/
│   ├── HttpFunctions.cs         # HTTP-triggered functions
│   └── TimerFunctions.cs        # Timer-triggered functions
├── Models/
│   └── AppSettings.cs           # Configuration models
├── Services/
│   ├── ConfigurationService.cs  # Configuration validation
│   └── GraphService.cs          # Microsoft Graph operations
├── Program.cs                   # Application startup
├── host.json                    # Function runtime configuration
├── local.settings.json          # Local development settings
└── GraphConnectorFunctions.csproj
```

## Environment Variables Configuration

### For Local Development (local.settings.json)

```json
{
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AzureAd:TenantId": "your-tenant-id",
    "AzureAd:ClientId": "your-client-id",
    "AzureAd:ClientSecret": "your-client-secret",
    "Api:BaseUrl": "Golden API End Point",
    "Api:APIKeyName": "X-Golden-API-Key",
    "Api:APIKeyValue": "Golden API Key Value",
    "Api:BearerToken": "Golden API Access Key",
    "Api:UserAgent": "insomnia/12.1.0",
    "GraphConnector:ConnectorId": "postgresvolunteerconnector",
    "GraphConnector:ConnectorName": "PostgreSQL Volunteer Connector",
    "GraphConnector:ConnectorDescription": "Connects volunteer opportunities"
  }
}
```

### For Azure App Service

Set the following Application Settings in the Azure Portal:

| Setting Name | Example Value | Description |
|-------------|---------------|-------------|
| `AzureAd:TenantId` | `00000000-0000-0000-0000-000000000000` | Azure AD Tenant ID |
| `AzureAd:ClientId` | `00000000-0000-0000-0000-000000000000` | App Registration Client ID |
| `AzureAd:ClientSecret` | `your-secret-value` | App Registration Client Secret |
| `Api:BaseUrl` | `HTTP URL` | Golden API End Point |
| `Api:APIKeyName` | `X-Golden-API-Key` | API Key Name |
| `Api:APIKeyValue` | `your-secret-value` | API Access Key |
| `Api:BearerToken` | `00000000-0000-0000-0000-000000000000` | API Access Key |
| `Api:UserAgent` | `insomnia/12.1.0` | User Agent Value |
| `GraphConnector:ConnectorId` | `postgresvolunteerconnector` | Unique connector identifier |
| `GraphConnector:ConnectorName` | `PostgreSQL Volunteer Connector` | Display name |
| `GraphConnector:ConnectorDescription` | `Connects volunteer opportunities` | Description |
| `Logging:LogLevel:Default` | `Information` | Default log level |
| `Logging:LogLevel:Microsoft` | `Warning` | Microsoft libraries log level |
| `Logging:LogLevel:Microsoft.Graph` | `Information` | Graph SDK log level |

## Prerequisites

1. **.NET 8.0 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
2. **Azure Functions Core Tools** - [Install](https://docs.microsoft.com/azure/azure-functions/functions-run-local)
3. **Visual Studio 2022** or **VS Code** with Azure Functions extension
4. **Azure Subscription** with appropriate permissions
5. **Azure AD App Registration** with Microsoft Graph permissions:
   - `ExternalConnection.ReadWrite.OwnedBy`
   - `ExternalItem.ReadWrite.OwnedBy`

## Azure AD App Registration Setup

1. Navigate to Azure Portal → Azure Active Directory → App Registrations
2. Click "New registration"
3. Enter a name (e.g., "Golden Volunteer")
4. Select supported account types
5. Click "Register"
6. Note the **Application (client) ID** and **Directory (tenant) ID**
7. Go to "Certificates & secrets" → "New client secret"
8. Create a secret and **copy the value immediately**
9. Go to "API permissions" → "Add a permission" → "Microsoft Graph" → "Application permissions"
10. Add:
    - `ExternalConnection.ReadWrite.OwnedBy`
    - `ExternalItem.ReadWrite.OwnedBy`
11. Click "Grant admin consent"

## Local Development Setup

1. **Clone/Download the project**

2. **Install dependencies**
   ```bash
   cd GraphConnectorFunctions
   dotnet restore
   ```

3. **Configure local settings**
   - Update `local.settings.json` with your Azure AD credentials
   - Replace the GUID placeholders with actual values

4. **Run locally**
   ```bash
   func start
   ```

5. **Test the functions**
   ```bash
   # Validate configuration
   curl http://localhost:7071/api/ValidateConfiguration
   
   # Setup connection
   curl -X POST http://localhost:7071/api/SetupConnection
   
   # Check status
   curl http://localhost:7071/api/CheckStatus
   
   # Manual crawl trigger
   curl -X POST http://localhost:7071/api/RunCrawlManual
   ```

## Deployment to Azure

### Option 1: Visual Studio

1. Right-click the project → Publish
2. Select "Azure" → "Azure Function App (Windows)"
3. Select your subscription and create/select a Function App
4. Click "Publish"
5. Configure Application Settings in Azure Portal

### Option 2: Azure CLI

```bash
# Login to Azure
az login

# Create resource group
az group create --name rg-graphconnector --location eastus

# Create storage account
az storage account create \
  --name stgraphconnector \
  --resource-group rg-graphconnector \
  --location eastus \
  --sku Standard_LRS

# Create function app
az functionapp create \
  --resource-group rg-graphconnector \
  --consumption-plan-location eastus \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4 \
  --name func-graphconnector \
  --storage-account stgraphconnector

# Deploy the function
func azure functionapp publish func-graphconnector

# Configure app settings
az functionapp config appsettings set \
  --name func-graphconnector \
  --resource-group rg-graphconnector \
  --settings \
    "AzureAd:TenantId=your-tenant-id" \
    "AzureAd:ClientId=your-client-id" \
    "AzureAd:ClientSecret=your-client-secret" \
    "GraphConnector:ConnectorId=postgresvolunteerconnector" \
    "GraphConnector:ConnectorName=PostgreSQL Volunteer Connector" \
    "GraphConnector:ConnectorDescription=Connects volunteer opportunities"
```

### Option 3: VS Code

1. Install the Azure Functions extension
2. Click Azure icon in sidebar
3. Sign in to Azure
4. Click "Deploy to Function App"
5. Follow the prompts
6. Configure Application Settings in Azure Portal

## Configuring the Timer Schedule

The `RunCrawl` function uses NCRONTAB format for scheduling:

```csharp
[TimerTrigger("0 0 * * * *")] // Every hour
```

Common schedule patterns:
- `"0 */30 * * * *"` - Every 30 minutes
- `"0 0 */6 * * *"` - Every 6 hours
- `"0 0 2 * * *"` - Daily at 2:00 AM
- `"0 0 9 * * MON-FRI"` - Weekdays at 9:00 AM

Format: `{second} {minute} {hour} {day} {month} {day-of-week}`

## Monitoring and Troubleshooting

### Application Insights

The solution includes Application Insights integration for monitoring:
- Function execution times
- Success/failure rates
- Exceptions and errors
- Custom logging

### Viewing Logs

**Local Development:**
```bash
func start --verbose
```

**Azure Portal:**
1. Navigate to Function App → Monitor
2. Select a function to view invocation logs
3. Use Application Insights for detailed analytics

### Common Issues

**Configuration Validation Fails:**
- Verify all environment variables are set correctly
- Check Azure AD app registration has required permissions
- Ensure client secret hasn't expired

**Connection Setup Fails:**
- Verify Microsoft Graph permissions are granted
- Check that the connector ID is unique
- Review Application Insights logs for detailed errors

**Timer Function Not Running:**
- Check the schedule expression is valid
- Verify the Function App is running (not stopped)
- Review the timer trigger history in Azure Portal

## Security Best Practices

1. **Never commit secrets** to source control
2. **Use Azure Key Vault** for production secrets
3. **Enable Managed Identity** where possible
4. **Rotate client secrets** regularly
5. **Monitor access logs** through Application Insights
6. **Use function-level authorization** (AuthorizationLevel.Function)
7. **Store function keys** securely

## Extending the Solution

### Adding Database Integration

To connect to PostgreSQL and crawl actual data:

1. Add NuGet package:
   ```bash
   dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
   ```

2. Create database models and DbContext
3. Update `GraphService.RunCrawlAsync()` to query database
4. Transform database entities to `ExternalItem` objects

### Adding More Functions

Follow the existing pattern:
1. Create function method with appropriate trigger attribute
2. Inject required services via constructor
3. Implement error handling and logging
4. Return appropriate response types

## Support and Resources

- [Azure Functions Documentation](https://docs.microsoft.com/azure/azure-functions/)
- [Microsoft Graph Connectors Documentation](https://docs.microsoft.com/graph/connecting-external-content-connectors-overview)
- [Microsoft Graph SDK Documentation](https://docs.microsoft.com/graph/sdks/sdks-overview)
- [Azure Functions Best Practices](https://docs.microsoft.com/azure/azure-functions/functions-best-practices)

## License

This solution is provided as-is for educational and development purposes.
