# API reference

[Back to the README](../README.md) · [Runnable HTTP requests](../UptimeMonitor.Api/UptimeMonitor.Api.http)

## Authentication and formats

Pass `X-Api-Key: <your key>` on all `/api/*` requests. Keyless access is limited to loopback requests in Development. `GET /api/session` returns `{"authenticated":true}` when access is allowed. Health endpoints do not require authentication.

Requests and responses use JSON with camelCase property names. API timestamps use UTC with a `Z` suffix. Errors use Problem Details; request-validation errors include an `errors` object. OpenAPI is available at `/openapi/v1.json` in Development.

## Monitors

| Method | Endpoint | Behavior |
| --- | --- | --- |
| GET | `/api/monitors?name=Example&limit=100&offset=0` | List monitors; optional name search |
| POST | `/api/monitors` | Create a monitor; returns 201 and a Location header |
| GET | `/api/monitors/{id}` | Read a monitor |
| PUT | `/api/monitors/{id}` | Update name, URL, and interval; returns 204 |
| DELETE | `/api/monitors/{id}` | Delete the monitor and its history; returns 204 |

POST and PUT use the same body:

```json
{
  "name": "Example website",
  "url": "https://example.com",
  "checkIntervalSeconds": 60
}
```

Names are required and limited to 200 characters. URLs are required, limited to 2,048 characters, and must be public HTTP/HTTPS addresses on the default port without credentials or fragments. Check intervals range from 10 to 86,400 seconds; the default is 60.

Once a monitor has retained checks or incidents, its URL cannot change. Create a separate monitor for a new URL to keep histories distinct. Name and interval remain editable. Deletion cascades to check results and incidents.

## Checks, incidents, and overview

| Method | Endpoint | Behavior |
| --- | --- | --- |
| POST | `/api/monitors/{id}/checks` | Run and await a check; returns its result |
| GET | `/api/monitors/{id}/checks?limit=50&offset=0` | Check history, newest first |
| GET | `/api/monitors/{id}/incidents?limit=50&offset=0` | Incident history, newest first |
| GET | `/api/monitors/{id}/status` | Monitor details, latest check, and current status |
| GET | `/api/monitors/overview` | Generation time, observation point, retention, and monitor summaries |

A failed website check still returns HTTP 200 from the check endpoint when the check itself completed and was stored. Inspect `isSuccessful`, `statusCode`, and `errorMessage` for the monitored site's result.

The overview includes `checksLast24Hours`, `uptimePercent24Hours`, and `averageResponseTimeMs24Hours` for each monitor. The response-time average uses successful checks only. Metrics with no applicable samples are `null`; check counts are zero.

| Status | Meaning |
| --- | --- |
| `unknown` | No retained checks |
| `up` | Latest fresh check succeeded |
| `down` | Latest fresh check failed |
| `stale` | Latest result is older than `2 × interval + timeout + poll interval` |

The first failure opens an incident. Further failures continue it, and the next success resolves it. Incident responses include `isOpen` and a nullable `resolvedAtUtc`.

## Pagination, errors, and limits

Monitor lists accept `limit` from 1–500 (default 100). Check and incident history accept 1–200 (default 50). `offset` must be nonnegative and defaults to zero. Lists return JSON arrays; the overview returns all monitors up to the configured monitor cap.

| HTTP status | Meaning |
| --- | --- |
| 400 | Invalid input or pagination |
| 401 | Missing or invalid API key |
| 404 | Monitor not found |
| 409 | Monitor cap reached, or URL change conflicts with retained history |
| 429 | Rate limit reached; wait for `Retry-After` |

The global API limit is 120 requests per minute per IP. Manual checks additionally allow 20 per minute per IP. Requests are not queued when a limit is exceeded.

## Health endpoints

- `GET /health/live`: process liveness, returns `{"status":"alive"}`.
- `GET /health/ready`: checks database connectivity and whether all migrations are applied; returns 503 when unhealthy.
