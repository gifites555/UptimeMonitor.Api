# Operations guide

[Back to the README](../README.md)

## Configuration

Store secrets in .NET user secrets or environment variables. Environment variables use `__` in place of `:`. Restart the application after changing configuration.

| Environment variable | Default | Purpose |
| --- | --- | --- |
| `ConnectionStrings__DefaultConnection` | Required | MySQL connection string |
| `Security__ApiKey` | Required outside Development | 32–512 character key protecting every `/api/*` route |
| `Database__MigrateOnStartup` | `false` | Apply migrations at startup; enabled in Compose |
| `Monitoring__Enabled` | `true` | Run background checks and history cleanup |
| `Monitoring__PollIntervalSeconds` | `5` | Pause between worker passes |
| `Monitoring__TimeoutSeconds` | `10` | Overall check timeout, including DNS and redirects |
| `Monitoring__MaxConcurrentChecks` | `4` | Shared limit for concurrent HTTP checks |
| `Monitoring__RetentionDays` | `30` | Retention for check results and resolved incidents |
| `Monitoring__MaxMonitors` | `1000` | Maximum number of monitors |

Compose also reads `APP_PORT` (default `8080`) and `RETENTION_DAYS` (default `30`) from `.env`. The `.env` file is consumed by Compose, not by `dotnet run`.

The check interval is a minimum delay between checks. Under load, checks may run later. Cleanup runs approximately hourly after a worker pass. Open incidents are retained even when old checks expire. Disabling the worker also disables automatic history cleanup; manual API checks remain available.

## Deployment

Run **one application instance per database**. Locks, scheduling, and concurrency control live in the application process. Distributed monitoring would need coordinated scheduling, distributed locks, and observation-point identifiers.

Compose binds the web port to `127.0.0.1:8080` by default. Put an HTTPS reverse proxy in front of it for remote access. The application requires a valid API key outside Development. The dashboard shell and health endpoints are public; monitoring data requires the key. Keys stay in browser tab memory, not local storage.

Rate limits use the direct peer IP address. Behind a reverse proxy, requests share the proxy's limit because the application does not trust arbitrary `X-Forwarded-For` headers. Configure any additional client-level limits at the proxy.

Outbound checks allow public HTTP/HTTPS destinations on their default ports only. The policy rejects credentials, URL fragments, local hostnames, and non-public IP ranges. DNS answers are validated at socket connection time, and each redirect is validated again. System proxies and cookies are disabled.

For remote MySQL connections, use certificate verification in the connection string, for example `SslMode=VerifyFull;SslCa=/path/to/ca.pem`.

## Data and migrations

The `mysql_data` Docker volume persists the database:

```sh
docker compose down
```

This stops services without removing data. **`docker compose down -v` deletes the database volume.** Changing passwords in `.env` does not update MySQL accounts in an existing volume; change those passwords in MySQL as well.

Back up MySQL before upgrades. Compose applies migrations automatically for a convenient first run. For an existing deployment, review an idempotent migration script and apply it separately with `Database__MigrateOnStartup=false`:

```sh
dotnet tool restore
dotnet ef migrations script --idempotent --project UptimeMonitor.Api
```

Use a dedicated database account. Migration execution needs schema modification privileges; routine application operation needs data read/write/delete privileges.

English UI and API messages do not rewrite previously stored data. Existing monitor names and historical incident/error messages retain their original text.

## Health and troubleshooting

| Symptom | Check |
| --- | --- |
| Startup rejects the configuration | Set the connection string and a 32–512 character API key outside Development. |
| Dashboard asks for a key after reload | Expected: the key is held only in tab memory. Enter it again. |
| `/health/live` succeeds but `/health/ready` fails | Check MySQL connectivity, credentials, and pending migrations. |
| A result is stale | Check worker logs, `Monitoring__Enabled`, intervals, and concurrency limits. |
| A public website returns 403/429 | It may reject automated requests. Compare with a request from the monitoring server. |
| API returns 429 | Wait for `Retry-After`; the general limit is 120 requests/minute/IP and manual checks allow 20/minute/IP. |

Inspect container logs with `docker compose logs -f api db`. Avoid sharing logs containing secrets or connection strings.
