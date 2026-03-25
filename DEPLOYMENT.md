# Deployment Guide

This guide provides step-by-step instructions for deploying the Graph Connector Azure Functions to Azure.

## Prerequisites

- Azure CLI installed and configured
- Azure subscription with appropriate permissions
- Azure AD App Registration completed (see README.md)
- .NET 8.0 SDK installed
- Azure Functions Core Tools v4 installed

## Quick Deploy Script (PowerShell)

```powershell
# Variables - Update these values
$resourceGroup = "rg-graphconnector"
$location = "eastus"
$storageAccount = "stgraphconnector" + (Get-Random -Maximum 9999)
$functionApp = "func-graphconnector-" + (Get-Random -Maximum 9999)
$tenantId = "YOUR_TENANT_ID"
$clientId = "YOUR_CLIENT_ID"
$clientSecret = "YOUR_CLIENT_SECRET"

# Login to Azure
az login

# Create resource group
az group create --name $resourceGroup --location $location

# Create storage account
az storage account create `
  --name $storageAccount `
  --resource-group $resourceGroup `
  --location $location `
  --sku Standard_LRS

# Create function app
az functionapp create `
  --resource-group $resourceGroup `
  --consumption-plan-location $location `
  --runtime dotnet-isolated `
  --runtime-version 8 `
  --functions-version 4 `
  --name $functionApp `
  --storage-account $storageAccount

# Configure application settings
az functionapp config appsettings set `
  --name $functionApp `
  --resource-group $resourceGroup `
  --settings `
    "AzureAd:TenantId=$tenantId" `
    "AzureAd:ClientId=$clientId" `
    "AzureAd:ClientSecret=$clientSecret" `
    "GraphConnector:ConnectorId=postgresvolunteerconnector" `
    "GraphConnector:ConnectorName=PostgreSQL Volunteer Connector" `
    "GraphConnector:ConnectorDescription=Connects volunteer opportunities and registrations from PostgreSQL database" `
    "Logging:LogLevel:Default=Information" `
    "Logging:LogLevel:Microsoft=Warning" `
    "Logging:LogLevel:Microsoft.Graph=Information"

# Build and publish
dotnet publish --configuration Release --output ./publish

# Deploy to Azure
func azure functionapp publish $functionApp --csharp

Write-Host "Deployment complete!"
Write-Host "Function App URL: https://$functionApp.azurewebsites.net"
```

## Quick Deploy Script (Bash)

```bash
#!/bin/bash

# Variables - Update these values
RESOURCE_GROUP="rg-graphconnector"
LOCATION="eastus"
STORAGE_ACCOUNT="stgraphconnector$RANDOM"
FUNCTION_APP="func-graphconnector-$RANDOM"
TENANT_ID="YOUR_TENANT_ID"
CLIENT_ID="YOUR_CLIENT_ID"
CLIENT_SECRET="YOUR_CLIENT_SECRET"

# Login to Azure
az login

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create storage account
az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

# Create function app
az functionapp create \
  --resource-group $RESOURCE_GROUP \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4 \
  --name $FUNCTION_APP \
  --storage-account $STORAGE_ACCOUNT

# Configure application settings
az functionapp config appsettings set \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --settings \
    "AzureAd:TenantId=$TENANT_ID" \
    "AzureAd:ClientId=$CLIENT_ID" \
    "AzureAd:ClientSecret=$CLIENT_SECRET" \
    "GraphConnector:ConnectorId=postgresvolunteerconnector" \
    "GraphConnector:ConnectorName=PostgreSQL Volunteer Connector" \
    "GraphConnector:ConnectorDescription=Connects volunteer opportunities and registrations from PostgreSQL database" \
    "Logging:LogLevel:Default=Information" \
    "Logging:LogLevel:Microsoft=Warning" \
    "Logging:LogLevel:Microsoft.Graph=Information"

# Build and publish
dotnet publish --configuration Release --output ./publish

# Deploy to Azure
func azure functionapp publish $FUNCTION_APP

echo "Deployment complete!"
echo "Function App URL: https://$FUNCTION_APP.azurewebsites.net"
```

## Manual Deployment Steps

### Step 1: Create Azure Resources

```bash
# Set variables
RESOURCE_GROUP="rg-graphconnector"
LOCATION="eastus"
STORAGE_ACCOUNT="stgraphconnector123"
FUNCTION_APP="func-graphconnector"

# Create resource group
az group create \
  --name $RESOURCE_GROUP \
  --location $LOCATION

# Create storage account
az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

# Create Application Insights
az monitor app-insights component create \
  --app $FUNCTION_APP \
  --location $LOCATION \
  --resource-group $RESOURCE_GROUP

# Get instrumentation key
INSTRUMENTATION_KEY=$(az monitor app-insights component show \
  --app $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --query instrumentationKey -o tsv)

# Create function app
az functionapp create \
  --resource-group $RESOURCE_GROUP \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4 \
  --name $FUNCTION_APP \
  --storage-account $STORAGE_ACCOUNT \
  --app-insights-key $INSTRUMENTATION_KEY
```

### Step 2: Configure Application Settings

```bash
az functionapp config appsettings set \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --settings \
    "AzureAd:TenantId=00000000-0000-0000-0000-000000000000" \
    "AzureAd:ClientId=00000000-0000-0000-0000-000000000000" \
    "AzureAd:ClientSecret=your-client-secret-here" \
    "GraphConnector:ConnectorId=postgresvolunteerconnector" \
    "GraphConnector:ConnectorName=PostgreSQL Volunteer Connector" \
    "GraphConnector:ConnectorDescription=Connects volunteer opportunities and registrations from PostgreSQL database"
```

### Step 3: Build and Deploy

```bash
# Build the project
dotnet build --configuration Release

# Publish the project
dotnet publish --configuration Release --output ./publish

# Deploy using Azure Functions Core Tools
cd publish
func azure functionapp publish $FUNCTION_APP
```

## Using Azure Key Vault (Recommended for Production)

### Step 1: Create Key Vault

```bash
KEY_VAULT_NAME="kv-graphconnector"

az keyvault create \
  --name $KEY_VAULT_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION
```

### Step 2: Store Secrets

```bash
# Add secrets to Key Vault
az keyvault secret set \
  --vault-name $KEY_VAULT_NAME \
  --name "AzureAd--ClientSecret" \
  --value "your-client-secret-here"
```

### Step 3: Enable Managed Identity

```bash
# Enable system-assigned managed identity
az functionapp identity assign \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP

# Get the identity's principal ID
PRINCIPAL_ID=$(az functionapp identity show \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --query principalId -o tsv)

# Grant access to Key Vault
az keyvault set-policy \
  --name $KEY_VAULT_NAME \
  --object-id $PRINCIPAL_ID \
  --secret-permissions get list
```

### Step 4: Reference Key Vault in App Settings

```bash
# Get Key Vault URI
VAULT_URI=$(az keyvault show \
  --name $KEY_VAULT_NAME \
  --resource-group $RESOURCE_GROUP \
  --query properties.vaultUri -o tsv)

# Update app settings to reference Key Vault
az functionapp config appsettings set \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --settings \
    "AzureAd:ClientSecret=@Microsoft.KeyVault(SecretUri=${VAULT_URI}secrets/AzureAd--ClientSecret/)"
```

## Post-Deployment Testing

### Get Function URLs

```bash
# List all functions
az functionapp function list \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP

# Get function key
FUNCTION_KEY=$(az functionapp function keys list \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --function-name ValidateConfiguration \
  --query default -o tsv)

# Test ValidateConfiguration
curl "https://$FUNCTION_APP.azurewebsites.net/api/ValidateConfiguration?code=$FUNCTION_KEY"
```

### Test All Functions

```bash
# Validate Configuration
curl "https://$FUNCTION_APP.azurewebsites.net/api/ValidateConfiguration?code=$FUNCTION_KEY"

# Setup Connection
curl -X POST "https://$FUNCTION_APP.azurewebsites.net/api/SetupConnection?code=$FUNCTION_KEY"

# Check Status
curl "https://$FUNCTION_APP.azurewebsites.net/api/CheckStatus?code=$FUNCTION_KEY"

# Manual Crawl Trigger
curl -X POST "https://$FUNCTION_APP.azurewebsites.net/api/RunCrawlManual?code=$FUNCTION_KEY"
```

## Monitoring

### View Logs

```bash
# Stream logs
az webapp log tail \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP
```

### Application Insights Queries

Access Application Insights in Azure Portal and run queries:

```kusto
// Function execution statistics
requests
| where timestamp > ago(1d)
| summarize count() by name, resultCode
| order by count_ desc

// Error analysis
exceptions
| where timestamp > ago(1d)
| project timestamp, operation_Name, message, outerMessage
| order by timestamp desc

// Timer function executions
traces
| where message contains "RunCrawl"
| order by timestamp desc
```

## Troubleshooting

### Common Issues

**Deployment Fails:**
```bash
# Check deployment logs
az functionapp deployment list \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP

# View specific deployment
az functionapp deployment show \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --deployment-id <deployment-id>
```

**Functions Not Triggering:**
```bash
# Restart function app
az functionapp restart \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP

# Check function app status
az functionapp show \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --query state
```

## Cleanup

To remove all resources:

```bash
# Delete resource group (this removes everything)
az group delete \
  --name $RESOURCE_GROUP \
  --yes \
  --no-wait
```

## Additional Resources

- [Azure Functions Deployment Documentation](https://docs.microsoft.com/azure/azure-functions/functions-deployment-technologies)
- [Azure CLI Reference](https://docs.microsoft.com/cli/azure/)
- [Azure Key Vault Integration](https://docs.microsoft.com/azure/app-service/app-service-key-vault-references)
