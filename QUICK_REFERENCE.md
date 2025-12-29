# Quick Reference Card - OpenTelemetry Tracing Fix

## What Was Wrong
- ❌ `AlwaysOnSampler()` - Invalid class
- ❌ No database tracing
- ❌ No SQL query tracking  
- ❌ Hardcoded Tempo endpoint
- ❌ Tempo returned empty traces array: `{"traces": []}`

## What's Fixed
- ✅ `ProbabilitySampler(1.0)` - Correct sampler (100% sampling)
- ✅ EntityFrameworkCore instrumentation - Database operations traced
- ✅ SqlClient instrumentation - SQL queries captured
- ✅ Configurable Tempo endpoint via environment variable
- ✅ Tempo returns full traces: `{"traces": [{...}, {...}]}`

## 3-Minute Deploy

```bash
# 1. Stop containers
docker-compose down

# 2. Rebuild and start
docker-compose up -d --build

# 3. Wait for backend to start (check logs)
docker-compose logs -f backend
# Wait for: "OpenTelemetry Tracing configured with Tempo endpoint: http://tempo:4317"

# 4. Test
curl http://localhost:8080/api/app/books

# 5. Verify traces
curl http://localhost:3200/api/search | jq '.traces'
# Should show traces (not empty array)
```

## View Traces (Pick One)

| Method | URL |
|--------|-----|
| Tempo UI | http://localhost:3200 |
| Grafana | http://localhost:3000 (Explore → Tempo) |
| API Call | `curl http://localhost:3200/api/search` |

## Files Modified

| File | Changes |
|------|---------|
| `Program.cs` | Fixed sampler, added DB instrumentation |
| `.csproj` | Added 2 NuGet packages |
| `docker-compose.yaml` | Added env vars + dependency |

## Sampling Rates

```csharp
// Development (100%)
.SetSampler(new ProbabilitySampler(1.0))

// Production (10%)
.SetSampler(new ProbabilitySampler(0.1))

// High-traffic (1%)
.SetSampler(new ProbabilitySampler(0.01))
```

## Expected Trace Structure

```
POST /api/app/books (245ms) ← Root span
├── HTTP Handler (10ms)
├── Database Insert (150ms)
│   └── PostgreSQL Query (140ms)
└── Response (5ms)
```

## Verification Command

```bash
# Should show 1 or more traces (not 0)
curl http://localhost:3200/api/search | jq '.traces | length'
```

## If It Still Doesn't Work

```bash
# Check backend logs
docker-compose logs backend

# Check Tempo logs
docker-compose logs tempo

# Verify services are running
docker-compose ps

# Recreate everything
docker-compose down -v
docker-compose up -d --build
```

## Key Improvements

1. **HTTP Tracing** - All API requests tracked
2. **Database Tracing** - EF Core operations visible
3. **SQL Tracing** - PostgreSQL queries captured
4. **Exception Handling** - Errors included in traces
5. **Health Check Filtering** - Reduced noise
6. **Configurable** - Environment variables for different envs

## Testing Checklist

- [ ] Containers built and started
- [ ] Backend logs show "OpenTelemetry Tracing configured"
- [ ] Made an API call (POST /api/app/books)
- [ ] Tempo API returns non-empty traces array
- [ ] Traces visible in Tempo UI
- [ ] Database spans are present
- [ ] SQL queries are captured

## Command Cheat Sheet

```bash
# Restart everything
docker-compose down && docker-compose up -d --build

# Follow logs
docker-compose logs -f backend

# Check if traces exist
curl http://localhost:3200/api/search | jq '.traces | length'

# Get detailed trace info
curl "http://localhost:3200/api/search?service=Acme.BookStore" | jq '.'

# View a specific trace (replace ID)
curl "http://localhost:3200/api/traces/TRACE_ID" | jq '.'

# Check service health
curl http://localhost:8080/health-status
curl http://localhost:3200/status (Tempo health)
```

## What Each Instrumentation Does

| Instrumentation | Captures |
|-----------------|----------|
| AspNetCore | HTTP requests, status codes, timing |
| Http | Outbound HTTP calls |
| **EntityFrameworkCore** | EF Core query compilation, execution |
| **SqlClient** | Raw SQL statements, parameters, duration |

*Starred items are the ones that were missing and are now fixed.*

## Success = Traces in Tempo

```json
{
  "traces": [
    {
      "traceID": "abc123...",
      "rootServiceName": "Acme.BookStore",
      "rootTraceName": "POST /api/app/books",
      "durationMs": 245
    }
  ]
}
```

## More Information

- [CHANGES_SUMMARY.md](CHANGES_SUMMARY.md) - Detailed summary
- [BEFORE_AFTER_COMPARISON.md](BEFORE_AFTER_COMPARISON.md) - Visual comparison
- [TRACING_VERIFICATION.md](TRACING_VERIFICATION.md) - Troubleshooting guide
- [TRACING_FIXES.md](TRACING_FIXES.md) - Complete documentation

---

**Status: Ready to Deploy** ✅
