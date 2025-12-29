# Quick Verification Checklist

## What Was Wrong

❌ **Before:**
- `new AlwaysOnSampler()` - This class doesn't exist in OpenTelemetry!
- No EntityFrameworkCore instrumentation - Database operations not traced
- No SqlClient instrumentation - SQL queries not captured
- Tempo endpoint hardcoded - Not configurable
- No exception recording - Errors lost
- Health checks generating noise - Cluttering traces

## What's Fixed

✅ **After:**
- `new ProbabilitySampler(1.0)` - Correct sampler that captures 100% of traces
- **EntityFrameworkCore instrumentation added** - All database operations traced
- **SqlClient instrumentation added** - All SQL queries captured
- Environment-configurable Tempo endpoint - Better for different environments
- Exception recording enabled - Errors now visible in traces
- Health check filtering - Only relevant API calls traced

## Files Changed

1. ✅ [src/Acme.BookStore.HttpApi.Host/Program.cs](src/Acme.BookStore.HttpApi.Host/Program.cs)
   - Added OpenTelemetry imports
   - Fixed sampler from `AlwaysOnSampler()` to `ProbabilitySampler(1.0)`
   - Added EntityFrameworkCore instrumentation
   - Added SqlClient instrumentation
   - Made Tempo endpoint configurable via environment variable
   - Added exception recording and filtering

2. ✅ [src/Acme.BookStore.HttpApi.Host/Acme.BookStore.HttpApi.Host.csproj](src/Acme.BookStore.HttpApi.Host/Acme.BookStore.HttpApi.Host.csproj)
   - Added `OpenTelemetry.Instrumentation.EntityFrameworkCore`
   - Added `OpenTelemetry.Instrumentation.SqlClient`

3. ✅ [docker-compose.yaml](docker-compose.yaml)
   - Added `TEMPO_ENDPOINT` environment variable
   - Added `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable
   - Added explicit dependency on Tempo service
   - Set `ASPNETCORE_ENVIRONMENT: Production`

## Quick Start

### 1. Rebuild & Restart
```bash
cd g:\SR\abp-master\abp-master
docker-compose down
docker-compose up -d --build
```

### 2. Wait for Services (2-3 minutes)
```bash
docker-compose logs -f backend
# Wait for: "OpenTelemetry Tracing configured with Tempo endpoint"
```

### 3. Create a Book (Generate Traces)
```bash
# Via Swagger: http://localhost:8080/swagger
# Or via curl: See test-tracing.sh for examples
```

### 4. View Traces
- **Option A - Tempo UI:** http://localhost:3200/search
- **Option B - Grafana:** http://localhost:3000 → Explore → Tempo

## Expected Trace Structure

When you create a book, you should see traces like:

```
Trace: "POST /api/app/books" (root span)
├── HTTP Request Handler (AspNetCore instrumentation)
│   ├── Database Connection (SqlClient instrumentation)
│   ├── INSERT INTO Books (EF Core instrumentation)
│   │   └── SQL Query: "INSERT INTO \"Books\" ..."
│   └── HTTP Response
```

## Verification Commands

```bash
# Check if backend is running
curl http://localhost:8080/health-status

# Check if Tempo is running
curl http://localhost:3200/api/search

# Get all traces (should have content now)
curl http://localhost:3200/api/search | jq '.'

# Search for specific service
curl "http://localhost:3200/api/search?service=Acme.BookStore" | jq '.'

# View a specific trace (replace TRACE_ID)
curl "http://localhost:3200/api/traces/TRACE_ID" | jq '.'
```

## Sampling Configuration

### Development (Current)
```csharp
.SetSampler(new ProbabilitySampler(1.0)) // 100% - capture all traces
```

### Production (Recommended)
```csharp
.SetSampler(new ProbabilitySampler(0.1)) // 10% - sample 10% of traces
.SetSampler(new ProbabilitySampler(0.01)) // 1% - for very high traffic
```

## Troubleshooting

| Problem | Solution |
|---------|----------|
| No traces in Tempo | Check Docker logs: `docker-compose logs backend` |
| Compilation error: `AlwaysOnSampler not found` | Class doesn't exist - use `ProbabilitySampler` |
| Tempo connection refused | Ensure `TEMPO_ENDPOINT` is correct: `http://tempo:4317` |
| Only HTTP spans, no DB spans | Ensure EntityFrameworkCore package is installed |
| High memory usage | Reduce sampler percentage (e.g., 0.1 for 10%) |
| Tempo shows no data after 5 minutes | Check: Backend logs, Tempo volume mount, Database connectivity |

## What Each Instrumentation Captures

### AspNetCore (Already working)
- HTTP requests and responses
- Request path, method, status code
- Request duration

### EntityFrameworkCore (NEW - Fixed)
- EF Core DbContext operations
- Query execution time
- Database changes (inserts, updates, deletes)

### SqlClient (NEW - Fixed)
- Raw SQL queries
- SQL execution time
- Parameters (if enabled)
- Connection pooling details

## Success Indicator

When working correctly, Tempo API returns:
```json
{
  "traces": [
    {
      "traceID": "abc123...",
      "rootServiceName": "Acme.BookStore",
      "rootTraceName": "POST /api/app/books",
      "startTime": "1609459200123456789",
      "durationMs": 150
    }
  ],
  "metrics": {
    "completedJobs": 3,
    "totalJobs": 3
  }
}
```

NOT (the empty response you were getting before):
```json
{
  "traces": [],  // ❌ Empty before fix
  "metrics": { ... }
}
```

---

**Status:** ✅ All fixes applied and ready for testing!
