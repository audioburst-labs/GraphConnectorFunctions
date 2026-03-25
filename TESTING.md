# API Testing Guide

This guide provides examples for testing all Azure Functions endpoints.

## Prerequisites

- Function app deployed and running
- Function keys obtained from Azure Portal or CLI
- Tool for making HTTP requests (curl, Postman, or similar)

## Getting Function Keys

### Azure Portal
1. Navigate to your Function App
2. Select "Functions" → Select a function
3. Click "Function Keys"
4. Copy the "default" key

### Azure CLI
```bash
az functionapp function keys list \
  --name YOUR_FUNCTION_APP_NAME \
  --resource-group YOUR_RESOURCE_GROUP \
  --function-name ValidateConfiguration \
  --query default -o tsv
```

## Base URL Structure

**Local Development:**
```
http://localhost:7071/api/{function-name}
```

**Azure Deployment:**
```
https://{function-app-name}.azurewebsites.net/api/{function-name}?code={function-key}
```

## Function Endpoints

### 1. ValidateConfiguration

**Purpose:** Validates all environment configuration settings

**Method:** GET or POST

**Local Request:**
```bash
curl -X GET http://localhost:7071/api/ValidateConfiguration
```

**Azure Request:**
```bash
curl -X GET "https://your-function-app.azurewebsites.net/api/ValidateConfiguration?code=YOUR_FUNCTION_KEY"
```

**PowerShell:**
```powershell
Invoke-RestMethod -Uri "http://localhost:7071/api/ValidateConfiguration" -Method Get
```

**Expected Response (Success):**
```json
{
  "isValid": true,
  "message": "Configuration is valid",
  "timestamp": "2024-01-27T10:30:00.000Z"
}
```

**Expected Response (Failure):**
```json
{
  "isValid": false,
  "message": "Configuration validation failed. Check logs for details.",
  "timestamp": "2024-01-27T10:30:00.000Z"
}
```

### 2. SetupConnection

**Purpose:** Creates the Microsoft Graph external connection and defines schema

**Method:** POST

**Local Request:**
```bash
curl -X POST http://localhost:7071/api/SetupConnection
```

**Azure Request:**
```bash
curl -X POST "https://your-function-app.azurewebsites.net/api/SetupConnection?code=YOUR_FUNCTION_KEY"
```

**PowerShell:**
```powershell
Invoke-RestMethod -Uri "http://localhost:7071/api/SetupConnection" -Method Post
```

**Expected Response (Success):**
```json
{
  "success": true,
  "message": "Connection setup completed successfully",
  "timestamp": "2024-01-27T10:30:00.000Z"
}
```

**Expected Response (Failure):**
```json
{
  "success": false,
  "message": "Connection setup failed. Check logs for details.",
  "timestamp": "2024-01-27T10:30:00.000Z"
}
```

### 3. CheckStatus

**Purpose:** Retrieves the current status of the Graph connector

**Method:** GET

**Local Request:**
```bash
curl -X GET http://localhost:7071/api/CheckStatus
```

**Azure Request:**
```bash
curl -X GET "https://your-function-app.azurewebsites.net/api/CheckStatus?code=YOUR_FUNCTION_KEY"
```

**PowerShell:**
```powershell
Invoke-RestMethod -Uri "http://localhost:7071/api/CheckStatus" -Method Get
```

**Expected Response:**
```json
{
  "Id": "postgresvolunteerconnector",
  "Name": "PostgreSQL Volunteer Connector",
  "State": "Ready",
  "Description": "Connects volunteer opportunities and registrations from PostgreSQL database"
}
```

### 4. RunCrawlManual

**Purpose:** Manually triggers the crawl process (alternative to timer trigger)

**Method:** POST

**Local Request:**
```bash
curl -X POST http://localhost:7071/api/RunCrawlManual
```

**Azure Request:**
```bash
curl -X POST "https://your-function-app.azurewebsites.net/api/RunCrawlManual?code=YOUR_FUNCTION_KEY"
```

**PowerShell:**
```powershell
Invoke-RestMethod -Uri "http://localhost:7071/api/RunCrawlManual" -Method Post
```

**Expected Response (Success):**
```json
{
  "success": true,
  "message": "Crawl completed successfully",
  "timestamp": "2024-01-27T10:30:00.000Z"
}
```

### 5. RunCrawl (Timer Trigger)

**Note:** This function is automatically triggered by timer. It cannot be called via HTTP.

**Schedule:** Every hour at minute 0 (configurable in code)

**To view execution history:**
- Azure Portal → Function App → Functions → RunCrawl → Monitor
- Application Insights → Logs

## Complete Testing Workflow

### Step 1: Validate Configuration
```bash
# Test configuration is correct
curl http://localhost:7071/api/ValidateConfiguration

# Expected: isValid = true
```

### Step 2: Setup Connection
```bash
# Create the Graph connector
curl -X POST http://localhost:7071/api/SetupConnection

# Expected: success = true
```

### Step 3: Check Status
```bash
# Verify connection was created
curl http://localhost:7071/api/CheckStatus

# Expected: State should be "Draft" or "Ready"
```

### Step 4: Run Manual Crawl
```bash
# Test the crawl process
curl -X POST http://localhost:7071/api/RunCrawlManual

# Expected: success = true
```

### Step 5: Verify in Microsoft 365

1. Go to Microsoft 365 Admin Center
2. Navigate to Settings → Search & Intelligence → Data Sources
3. Verify your connector appears in the list
4. Check for ingested items

## Postman Collection

### Import this JSON into Postman:

```json
{
  "info": {
    "name": "Graph Connector Functions",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "variable": [
    {
      "key": "baseUrl",
      "value": "http://localhost:7071/api",
      "type": "string"
    },
    {
      "key": "functionKey",
      "value": "",
      "type": "string"
    }
  ],
  "item": [
    {
      "name": "ValidateConfiguration",
      "request": {
        "method": "GET",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/ValidateConfiguration",
          "host": ["{{baseUrl}}"],
          "path": ["ValidateConfiguration"]
        }
      }
    },
    {
      "name": "SetupConnection",
      "request": {
        "method": "POST",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/SetupConnection",
          "host": ["{{baseUrl}}"],
          "path": ["SetupConnection"]
        }
      }
    },
    {
      "name": "CheckStatus",
      "request": {
        "method": "GET",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/CheckStatus",
          "host": ["{{baseUrl}}"],
          "path": ["CheckStatus"]
        }
      }
    },
    {
      "name": "RunCrawlManual",
      "request": {
        "method": "POST",
        "header": [],
        "url": {
          "raw": "{{baseUrl}}/RunCrawlManual",
          "host": ["{{baseUrl}}"],
          "path": ["RunCrawlManual"]
        }
      }
    }
  ]
}
```

## Testing with PowerShell Script

Save this as `Test-Functions.ps1`:

```powershell
# Configuration
$baseUrl = "http://localhost:7071/api"
# For Azure: $baseUrl = "https://your-function-app.azurewebsites.net/api"
# $functionKey = "YOUR_FUNCTION_KEY"

Write-Host "Testing Graph Connector Functions" -ForegroundColor Green

# Test 1: Validate Configuration
Write-Host "`n1. Testing ValidateConfiguration..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$baseUrl/ValidateConfiguration" -Method Get
    Write-Host "Response: $($response | ConvertTo-Json)" -ForegroundColor Cyan
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
}

# Test 2: Setup Connection
Write-Host "`n2. Testing SetupConnection..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$baseUrl/SetupConnection" -Method Post
    Write-Host "Response: $($response | ConvertTo-Json)" -ForegroundColor Cyan
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
}

# Test 3: Check Status
Write-Host "`n3. Testing CheckStatus..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$baseUrl/CheckStatus" -Method Get
    Write-Host "Response: $($response | ConvertTo-Json)" -ForegroundColor Cyan
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
}

# Test 4: Run Manual Crawl
Write-Host "`n4. Testing RunCrawlManual..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod -Uri "$baseUrl/RunCrawlManual" -Method Post
    Write-Host "Response: $($response | ConvertTo-Json)" -ForegroundColor Cyan
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
}

Write-Host "`nAll tests completed!" -ForegroundColor Green
```

## Testing with Bash Script

Save this as `test-functions.sh`:

```bash
#!/bin/bash

# Configuration
BASE_URL="http://localhost:7071/api"
# For Azure: BASE_URL="https://your-function-app.azurewebsites.net/api"
# FUNCTION_KEY="YOUR_FUNCTION_KEY"

echo "Testing Graph Connector Functions"

# Test 1: Validate Configuration
echo -e "\n1. Testing ValidateConfiguration..."
curl -s -X GET "$BASE_URL/ValidateConfiguration" | jq '.'

# Test 2: Setup Connection
echo -e "\n2. Testing SetupConnection..."
curl -s -X POST "$BASE_URL/SetupConnection" | jq '.'

# Test 3: Check Status
echo -e "\n3. Testing CheckStatus..."
curl -s -X GET "$BASE_URL/CheckStatus" | jq '.'

# Test 4: Run Manual Crawl
echo -e "\n4. Testing RunCrawlManual..."
curl -s -X POST "$BASE_URL/RunCrawlManual" | jq '.'

echo -e "\nAll tests completed!"
```

Make it executable:
```bash
chmod +x test-functions.sh
./test-functions.sh
```

## Monitoring Test Results

### View Logs in Real-Time

**Local:**
```bash
func start --verbose
```

**Azure:**
```bash
az webapp log tail \
  --name YOUR_FUNCTION_APP_NAME \
  --resource-group YOUR_RESOURCE_GROUP
```

### Application Insights Queries

```kusto
// View recent function executions
requests
| where timestamp > ago(1h)
| project timestamp, name, resultCode, duration
| order by timestamp desc

// View errors
exceptions
| where timestamp > ago(1h)
| project timestamp, operation_Name, message
| order by timestamp desc
```

## Troubleshooting

### Common Issues

**401 Unauthorized:**
- Check function key is correct
- Verify authorization level in function code

**500 Internal Server Error:**
- Check configuration values in Application Settings
- Review Application Insights for detailed error messages
- Verify Azure AD permissions

**Connection Already Exists:**
- This is normal if SetupConnection was already called
- Use CheckStatus to verify the connection

**Graph API Errors:**
- Verify Azure AD app has correct permissions
- Ensure admin consent was granted
- Check token expiration

## Additional Resources

- [Azure Functions HTTP Trigger Documentation](https://docs.microsoft.com/azure/azure-functions/functions-bindings-http-webhook-trigger)
- [Microsoft Graph API Explorer](https://developer.microsoft.com/graph/graph-explorer)
- [Postman Documentation](https://learning.postman.com/docs/getting-started/introduction/)
