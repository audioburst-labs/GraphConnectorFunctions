# Graph Connector

A complete Microsoft Graph Connector solution that indexes data from a PostgreSQL database containing volunteer opportunities, organizations, volunteers, and registrations into Microsoft Search.

## Overview

This connector enables users to search and discover:
- **Opportunities**: Volunteer opportunities with location, ratings, and contact information
- **Organizations**: Organizations that create volunteer opportunities
- **Volunteers**: Volunteer profiles with contact and preference information
- **Registrations**: Volunteer registrations for opportunities with status tracking

## Features

- ✅ Full crawl support for all database tables
- ✅ Comprehensive schema mapping for searchable and filterable properties
- ✅ Robust error handling and logging
- ✅ Connection management (create, update, delete)
- ✅ Status monitoring and database statistics
- ✅ Azure AD authentication with client credentials
- ✅ Support for complex data types (arrays, geolocation, ratings)

## Prerequisites

1. **Microsoft 365 Account** with:
   - Global Administrator or Search Administrator role
   - Microsoft 365 E3/E5 or equivalent license

2. **Azure AD App Registration**:
   - Application (client) ID
   - Directory (tenant) ID
   - Client secret
   - API permissions: `ExternalConnection.ReadWrite.OwnedBy` and `ExternalItem.ReadWrite.OwnedBy`

3. **.NET 8.0 SDK** or higher

## Database Schema

The connector supports the following API tables:

### opportunities
- Volunteer opportunities with location, contact info, ratings, and accessibility settings
- Includes tags, age restrictions, and guest access controls

### organizations
- Organizations that create opportunities

### volunteers
- Volunteer profiles with personal information, preferences, and emergency contacts

### registrations
- Links volunteers to opportunities with status tracking and attendance records

### registration_answers
- Answers to custom registration questions

## Setup Instructions

### 1. Azure AD App Registration

1. Go to [Azure Portal](https://portal.azure.com) → Azure Active Directory → App registrations
2. Click "New registration"
3. Name: "Golden Volunteers"
4. Click "Register"
5. Note the **Application (client) ID** and **Directory (tenant) ID**

6. Add API Permissions:
   - Click "API permissions" → "Add a permission"
   - Select "Microsoft Graph" → "Application permissions"
   - Add:
     - `ExternalConnection.ReadWrite.OwnedBy`
     - `ExternalItem.ReadWrite.OwnedBy`
   - Click "Grant admin consent"

7. Create Client Secret:
   - Click "Certificates & secrets" → "New client secret"
   - Description: "PostgreSQL Connector Secret"
   - Expires: Choose appropriate duration
   - Click "Add" and **copy the secret value immediately**

### 2. Configure the Application

1. Clone or download this solution
2. Open `appsettings.json`
3. Update the configuration:

```json
{
  "AzureAd": {
    "TenantId": "your-tenant-id",
    "ClientId": "your-client-id",
    "ClientSecret": "your-client-secret"
  },
  "PostgreSQL": {
    "ConnectionString": "Host=your-host;Database=your-database;Username=your-username;Password=your-password;SSL Mode=Require"
  },
  "GraphConnector": {
    "ConnectorId": "postgresvolunteerconnector",
    "ConnectorName": "PostgreSQL Volunteer Connector",
    "ConnectorDescription": "Connects volunteer opportunities and registrations from PostgreSQL database"
  }
}
```

**Environment Variables (Recommended for Production)**:
```bash
export AzureAd__TenantId="your-tenant-id"
export AzureAd__ClientId="your-client-id"
export AzureAd__ClientSecret="your-client-secret"
export PostgreSQL__ConnectionString="Host=..."
```

### 3. Build the Application

```bash
cd PostgresGraphConnector
dotnet restore
dotnet build
```

## Usage

### Available Commands

The connector provides several commands:

```bash
# Create external connection and schema
dotnet run setup

# Run full crawl and ingest all data
dotnet run crawl

# Check connection status and database statistics
dotnet run status

# Delete the external connection and all data
dotnet run delete

# Show help
dotnet run help
```

### Typical Workflow

#### First Time Setup

1. **Setup the connection**:
   ```bash
   dotnet run setup
   ```
   This creates the external connection in Microsoft Graph and defines the schema. Wait for schema provisioning to complete (usually 1-2 minutes).

2. **Run the initial crawl**:
   ```bash
   dotnet run crawl
   ```
   This ingests all data from your PostgreSQL database into Microsoft Search.

3. **Verify the setup**:
   ```bash
   dotnet run status
   ```
   Check that the connection is active and see database statistics.

#### Ongoing Operations

- **Update data**: Run `dotnet run crawl` periodically to refresh the index
- **Monitor status**: Use `dotnet run status` to check connection health
- **Reset connector**: Use `dotnet run delete` followed by `dotnet run setup` and `dotnet run crawl`

### Scheduling Crawls

For production use, schedule regular crawls using:

**Windows Task Scheduler**:
```cmd
schtasks /create /tn "PostgreSQL Graph Connector" /tr "dotnet run crawl" /sc daily /st 02:00
```

**Linux Cron**:
```bash
0 2 * * * cd /path/to/PostgresGraphConnector && dotnet run crawl >> /var/log/graph-connector.log 2>&1
```

**Docker** (see Docker section below)

## Searching Your Data

Once data is ingested, users can search for it in:

### Microsoft Search (Office.com)
1. Go to [Office.com](https://office.com)
2. Use the search box to find opportunities, volunteers, or organizations
3. Results will show with a custom icon and metadata

### SharePoint Search
Search results will appear inline with other content

### Microsoft Teams
Use the search bar to find volunteer opportunities

### Example Queries
- "volunteer opportunities in Seattle"
- "organizations accepting volunteers"
- "opportunities with rating > 4"
- "volunteers in New York"

## Customization

### Modify the Schema

Edit `GraphService.cs` → `CreateSchemaAsync()` method to add or modify properties:

```csharp
new Property 
{ 
    Name = "customField", 
    Type = PropertyType.String, 
    IsQueryable = true, 
    IsSearchable = true, 
    IsRetrievable = true 
}
```

### Add Custom Properties

Update the respective `Create*ExternalItem` methods in `ConnectorService.cs` to include custom properties:

```csharp
properties.AdditionalData["customField"] = entity.CustomField;
```

### Modify Access Control

By default, all items are accessible to everyone. To restrict access, modify the ACL in the `Create*ExternalItem` methods:

```csharp
Acl = new List<Acl>
{
    new Acl
    {
        Type = AclType.User,
        Value = "user@domain.com",
        AccessType = AccessType.Grant
    }
}
```

### Filter Data

Add WHERE clauses to queries in `PostgresDataService.cs`:

```csharp
var sql = "SELECT * FROM opportunities WHERE status = 'Active' ORDER BY id";
```

## Performance Considerations

- **Batch Size**: The connector processes items one at a time. For large datasets (>10,000 items), consider implementing batching
- **Rate Limiting**: Microsoft Graph has throttling limits. The current implementation handles this with retry logic
- **Network Latency**: Use a hosted environment close to your PostgreSQL database
- **Schema Changes**: Deleting and recreating the connection is required for schema changes

## Monitoring and Logging

The application logs to console with different levels:
- **Information**: Normal operations, progress updates
- **Warning**: Non-critical issues
- **Error**: Failures that prevent data ingestion

Logs include:
- Connection creation/deletion events
- Schema provisioning status
- Item ingestion progress (every 10 items)
- Error details with item IDs
- Crawl statistics and duration

## Troubleshooting

### "Schema provisioning timed out"
- **Cause**: Schema takes longer than 5 minutes to provision
- **Solution**: Increase timeout in `GraphService.cs` or wait and retry

### "Connection does not exist"
- **Cause**: Running `crawl` before `setup`
- **Solution**: Run `dotnet run setup` first

### Authentication errors
- **Cause**: Invalid credentials or missing permissions
- **Solution**: Verify Azure AD app registration and API permissions

### Database connection errors
- **Cause**: Invalid connection string or network issues
- **Solution**: Test connection string with `psql` or pgAdmin

### Items not appearing in search
- **Cause**: Index propagation delay or ACL restrictions
- **Solution**: Wait 5-10 minutes for indexing; verify ACLs

## Docker Deployment

Create a `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app
COPY . .
RUN dotnet restore
RUN dotnet publish -c Release -o out

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app/out .
ENTRYPOINT ["dotnet", "PostgresGraphConnector.dll"]
```

Build and run:
```bash
docker build -t postgres-graph-connector .
docker run -e AzureAd__TenantId="..." postgres-graph-connector setup
docker run -e AzureAd__TenantId="..." postgres-graph-connector crawl
```

## Security Best Practices

1. **Never commit secrets**: Use environment variables or Azure Key Vault
2. **Use SSL for PostgreSQL**: Set `SSL Mode=Require` in connection string
3. **Limit API permissions**: Only grant required Graph permissions
4. **Rotate secrets**: Regularly update client secrets
5. **Monitor access**: Review Azure AD sign-in logs
6. **Implement ACLs**: Restrict item access based on user roles

## Architecture

```
┌─────────────────┐
│   PostgreSQL    │
│    Database     │
└────────┬────────┘
         │
         │ Npgsql + Dapper
         ▼
┌─────────────────┐
│ PostgresData    │
│    Service      │
└────────┬────────┘
         │
         │ Models
         ▼
┌─────────────────┐
│   Connector     │
│    Service      │
└────────┬────────┘
         │
         │ External Items
         ▼
┌─────────────────┐
│  Graph Service  │
│ (Graph SDK)     │
└────────┬────────┘
         │
         │ HTTPS/OAuth
         ▼
┌─────────────────┐
│ Microsoft Graph │
│   Search API    │
└─────────────────┘
```

## License

This is a sample solution provided as-is for demonstration purposes.

## Support

For issues related to:
- **Microsoft Graph Connectors**: See [official documentation](https://docs.microsoft.com/graph/connecting-external-content-connectors-overview)
- **PostgreSQL connectivity**: Check Npgsql documentation
- **This solution**: File an issue in the repository

## References

- [Microsoft Graph Connectors Overview](https://docs.microsoft.com/graph/connecting-external-content-connectors-overview)
- [Graph SDK for .NET](https://github.com/microsoftgraph/msgraph-sdk-dotnet)
- [Npgsql Documentation](https://www.npgsql.org/doc/)
- [External Connection Schema](https://docs.microsoft.com/graph/api/resources/externalconnectors-schema)
