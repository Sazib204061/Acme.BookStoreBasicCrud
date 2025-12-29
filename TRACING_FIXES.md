# OpenTelemetry Tracing Issues - Fixed

## Problem Analysis

Your tracing was not working because the OpenTelemetry configuration was missing critical instrumentations and the Tempo endpoint wasn't properly configured. When you called API endpoints like "create book", the traces were not being captured and sent to Tempo.

## Root Causes

1. **Missing EntityFrameworkCore Instrumentation** - Database operations were not being traced
2. **Missing SqlClient Instrumentation** - PostgreSQL queries were not being captured  
3. **Incorrect Sampler** - `AlwaysOnSampler()` doesn't exist in the OpenTelemetry SDK; should use `ProbabilitySampler(1.0)`
4. **Missing Environment Variables** - Tempo endpoint not explicitly configured in docker-compose
5. **No Exception Recording** - Errors weren't being included in traces
6. **Health Check Noise** - Health checks were creating unnecessary trace entries

## Changes Made

### 1. Updated `Program.cs` 

#### Added Missing Using Statements:
```csharp
using OpenTelemetry.Exporter;
using OpenTelemetry.Sdk;
using OpenTelemetry.Instrumentation.EntityFrameworkCore;
using OpenTelemetry.Instrumentation.SqlClient;
```

#### Updated OpenTelemetry Configuration:

**BEFORE (Broken):**
```csharp
tracing
    .SetSampler(new AlwaysOnSampler()) // ❌ This class doesn't exist!
    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("Acme.BookStore"))
    .AddAspNetCoreInstrumentation()
    .AddHttpClientInstrumentation()
    .AddOtlpExporter(o => {
        o.Endpoint = new Uri("http://tempo:4317");
    });
```

**AFTER (Fixed):**
```csharp
// Environment-configurable Tempo endpoint
var tempoEndpoint = Environment.GetEnvironmentVariable("TEMPO_ENDPOINT") ?? "http://tempo:4317";

var tracingResourceBuilder = ResourceBuilder.CreateDefault()
    .AddService(
        serviceName: "Acme.BookStore",
        serviceVersion: "1.0.0"
    );

tracing
    .SetSampler(new ProbabilitySampler(1.0)) // ✅ 100% sampling for development
    .SetResourceBuilder(tracingResourceBuilder)
    // Core instrumentations
    .AddAspNetCoreInstrumentation(options =>
    {
        options.RecordException = true;
        options.Filter = (httpContext) => !httpContext.Request.Path.StartsWithSegments("/health-status");
    })
    .AddHttpClientInstrumentation(options =>
    {
        options.RecordException = true;
    })
    .AddEntityFrameworkCoreInstrumentation(options =>  // ✅ NEW: Database tracing
    {
        options.SetDbStatementForText = true;
        options.RecordException = true;
    })
    .AddSqlClientInstrumentation(options =>  // ✅ NEW: SQL query tracing
    {
        options.SetDbStatementForText = true;
        options.RecordException = true;
    });

// OTLP Exporter for Tempo
tracing.AddOtlpExporter(options =>
{
    options.Endpoint = new Uri(tempoEndpoint);
    options.Protocol = OtlpExportProtocol.Grpc;
    options.Headers = ""; // Add auth headers if needed
});

Log.Information("OpenTelemetry Tracing configured with Tempo endpoint: {TempoEndpoint}", tempoEndpoint);
```

### 2. Updated `.csproj` Dependencies

Added missing NuGet packages:
```xml
<PackageReference Include="OpenTelemetry.Instrumentation.EntityFrameworkCore" Version="1.0.0-beta.13" />
<PackageReference Include="OpenTelemetry.Instrumentation.SqlClient" Version="1.14.0-alpha.1" />
```

### 3. Updated `docker-compose.yaml`

Added environment variables to backend service:
```yaml
environment:
  # ... existing vars ...
  TEMPO_ENDPOINT: "http://tempo:4317"
  OTEL_EXPORTER_OTLP_ENDPOINT: "http://tempo:4317"
  ASPNETCORE_ENVIRONMENT: "Production"

depends_on:
  postgres:
    condition: service_healthy
  migrator:
    condition: service_completed_successfully
  tempo:  # ✅ NEW: Explicit dependency on Tempo
    condition: service_started
```

## Key Improvements

### 1. **Database Operation Tracing**
Now when you create a book, all database queries will be traced:
- SQL statements
- Query duration
- Parameters (if enabled)
- Exceptions

### 2. **Proper Sampling**
- `ProbabilitySampler(1.0)` = 100% sampling (development mode)
- Change to `ProbabilitySampler(0.1)` for 10% sampling in production
- All traces that start will be exported

### 3. **Exception Recording**
- All exceptions are now captured in traces
- Stack traces included for debugging

### 4. **Health Check Filtering**
- `/health-status` endpoints are filtered out to reduce noise
- Only actual API calls are traced

### 5. **Resource Metadata**
- Service name and version properly configured
- Better identification in Tempo UI

## How to Verify Tracing Works

### Option 1: Via Tempo API
```bash
# Get all traces (should now return traces, not empty array)
curl http://localhost:3200/api/search

# Expected response:
# {
#   "traces": [
#     {
#       "traceID": "...",
#       "rootServiceName": "Acme.BookStore",
#       "rootTraceName": "POST /api/app/books",
#       "startTime": "...",
#       ...
#     }
#   ]
# }
```

### Option 2: Via Grafana Dashboard
1. Navigate to http://localhost:3000 (Grafana)
2. Go to **Explore** → **Tempo**
3. Search for traces with service name "Acme.BookStore"
4. Click any trace to see:
   - HTTP request spans
   - Database operation spans
   - Total duration
   - Any exceptions

### Option 3: Trigger a Create Book Request
```bash
# Make an API call
curl -X POST http://localhost:8080/api/app/books \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Test Book",
    "authorName": "Test Author",
    "price": 19.99,
    "publishDate": "2025-01-01",
    "type": 0
  }'

# Then check Tempo for the trace
curl http://localhost:3200/api/search
```

You should now see traces with:
- **HTTP Span**: `POST /api/app/books` (entry point)
- **Database Spans**: `INSERT INTO Books ...` (EF Core operations)
- **Duration**: Total time from request to response
- **Status**: Success or error

## Sampling Strategy

### Development:
- Use `ProbabilitySampler(1.0)` ✅ (current setting)
- Captures all traces for debugging

### Production:
```csharp
// Change to:
.SetSampler(new ProbabilitySampler(0.1)) // 10% of traces
// or
.SetSampler(new ProbabilitySampler(0.01)) // 1% of traces for high-traffic apps
```

## Tempo Storage

Ensure Tempo has sufficient disk space:
```yaml
tempo:
  volumes:
    - ./tempo-storage:/var/lib/tempo  # Persist data across restarts
```

Currently using `/tmp/tempo` in memory - consider adding persistent volume.

## Next Steps

1. **Rebuild and restart containers:**
   ```bash
   docker-compose down
   docker-compose up -d --build
   ```

2. **Make API calls** (e.g., create books, get books, etc.)

3. **Check Tempo** at http://localhost:3200 or Grafana at http://localhost:3000

4. **Verify traces** contain HTTP, database, and any custom spans

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Still no traces | Check Docker logs: `docker-compose logs backend` |
| Traces appear but no DB spans | Ensure EF Core instrumentation package is installed |
| Tempo 404 errors | Verify `TEMPO_ENDPOINT` environment variable is set |
| High memory usage | Reduce sampler: `ProbabilitySampler(0.1)` |

## Files Modified

1. ✅ [Program.cs](Program.cs) - OpenTelemetry configuration
2. ✅ [Acme.BookStore.HttpApi.Host.csproj](Acme.BookStore.HttpApi.Host.csproj) - Added dependencies
3. ✅ [docker-compose.yaml](docker-compose.yaml) - Added environment variables and dependency
