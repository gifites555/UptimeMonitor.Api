# Uptime Monitor

[![Build and test](https://github.com/gifites555/UptimeMonitor.Api/actions/workflows/ci.yml/badge.svg)](https://github.com/gifites555/UptimeMonitor.Api/actions/workflows/ci.yml)

A self-hosted website monitor built with **ASP.NET Core 10, Entity Framework Core, and MySQL**. Track HTTP availability, response times, and incidents from a responsive English dashboard, with no frontend build step.

![English dashboard showing example monitors and availability statistics](docs/dashboard.jpg)

*Dashboard preview with illustrative data. These are sample results, not live availability claims.*

## Features

- Create, edit, search, filter, and delete website monitors.
- Schedule checks every 10 seconds to 24 hours, or run a check on demand.
- Inspect HTTP status, response time, recent checks, and incident history.
- Automatically open an incident on failure and close it on recovery.
- See 24-hour success rates and distinguish healthy, down, stale, and unchecked sites.
- Use a responsive dashboard that refreshes every 15 seconds.
- Protect API access with an API key, rate limits, and public-address validation.
- Run with Docker Compose, persistent MySQL storage, and configurable history retention.

## Quick start

Install Docker with Compose v2, then clone the repository:

```sh
git clone https://github.com/gifites555/UptimeMonitor.Api.git
cd UptimeMonitor.Api
cp .env.example .env
```

In PowerShell, use `Copy-Item .env.example .env` for the last command.

Replace **all three** password/key placeholders in `.env` with independent random values. `API_KEY` must contain 32–512 characters. For Compose database passwords, use hex or base64url characters; avoid `;`, `$`, `#`, and quotes. For example, generate each value with `openssl rand -hex 32`, or in PowerShell 7:

```powershell
[Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

Start the application:

```sh
docker compose up -d --build
docker compose logs -f api
```

Open **http://localhost:8080**, enter your `API_KEY`, and add a public website such as `https://example.com`. The database is initialized automatically, and the worker runs the first check. The dashboard keeps the key in tab memory; reload the page to clear it, or use **API key → Forget key**.

`docker compose down` stops the services and preserves the database. Adding `-v` deletes the database volume. The web port binds to localhost by default; MySQL is not exposed on the host.

## Architecture

```mermaid
flowchart LR
    Dashboard["Dashboard · HTML / CSS / JavaScript"] --> API["ASP.NET Core REST API"]
    API --> Checks["MonitorCheckService"]
    Worker["Background worker"] --> Checks
    Checks --> Probe["WebsiteChecker + PublicUrlPolicy"]
    Probe --> Sites["Public HTTP / HTTPS sites"]
    API --> Data["EF Core / MySQL"]
    Checks --> Data
    Worker --> Retention["History retention"]
    Retention --> Data
```

The API and worker share the same check service, concurrency limit, and per-monitor locks. A completed check persists its result and updates the incident lifecycle. The worker skips checks that are not due and periodically removes expired history. Readiness checks verify database connectivity and applied migrations.

| Area | Implementation |
| --- | --- |
| Backend | C# / ASP.NET Core 10, REST controllers, Problem Details, OpenAPI in Development |
| Persistence | EF Core 9, Pomelo MySQL provider 9, MySQL 8.0/8.4, versioned migrations |
| Dashboard | Vanilla JavaScript, semantic HTML, responsive CSS; served by the API |
| Reliability | Bounded concurrency, full-check timeouts, cancellation, stale-result detection |
| Network controls | URL and redirect validation, DNS validation at connection time, no system proxy or cookies |
| Delivery | Multi-stage Docker image running as a non-root user, Compose, GitHub Actions, Dependabot |
| Tests | xUnit, ASP.NET Core test host, SQLite in memory, optional real MySQL |

The application targets .NET 10; EF Core and Pomelo are deliberately kept together on the 9.x package line.

## Run locally

Prerequisites: **.NET SDK 10** and a running **MySQL 8.0 or 8.4** server. Node.js is optional and used only to check JavaScript syntax.

Create an `uptime_monitor` database and a dedicated `uptime` user with access to it. Applying migrations requires schema modification privileges. Store the connection string outside Git:

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=uptime_monitor;User=uptime;Password=YOUR_PASSWORD" --project UptimeMonitor.Api
dotnet restore UptimeMonitor.Api.slnx
dotnet tool restore
dotnet ef database update --project UptimeMonitor.Api
dotnet run --project UptimeMonitor.Api --launch-profile http
```

Open **http://localhost:5134**. In Development, an unconfigured API key allows access only from a loopback address. To require a key locally:

```sh
dotnet user-secrets set "Security:ApiKey" "YOUR_RANDOM_KEY_AT_LEAST_32_CHARACTERS" --project UptimeMonitor.Api
```

Restart the app after changing configuration. See the [operations guide](docs/operations.md) for all settings, deployment, migrations, and retention behavior.

## API at a glance

Send `X-Api-Key: <your key>` with every `/api/*` request, except keyless loopback Development requests.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/api/session` | Validate API access |
| GET / POST | `/api/monitors` | List/search or create monitors |
| GET | `/api/monitors/overview` | Dashboard statuses and 24-hour statistics |
| GET / PUT / DELETE | `/api/monitors/{id}` | Read, edit, or delete a monitor |
| POST | `/api/monitors/{id}/checks` | Run a check |
| GET | `/api/monitors/{id}/checks` | Read check history |
| GET | `/api/monitors/{id}/status` | Read the latest result and freshness |
| GET | `/api/monitors/{id}/incidents` | Read incident history |
| GET | `/health/live` / `/health/ready` | Process liveness / database readiness |

Create or update a monitor with:

```json
{
  "name": "Example website",
  "url": "https://example.com",
  "checkIntervalSeconds": 60
}
```

See [API behavior and pagination](docs/api.md) and the runnable [HTTP request collection](UptimeMonitor.Api/UptimeMonitor.Api.http). The OpenAPI document is available at `/openapi/v1.json` in Development.

## What the results mean

- A check succeeds when the final HTTP response is **200–299**, following up to five redirects.
- Response time measures time to response headers. The monitor does not load page content or execute JavaScript.
- The first failure opens an incident; consecutive failures keep it open; the first success resolves it.
- Uptime is the percentage of successful **samples** in the last 24 hours. It is not a time-weighted availability SLA. With no samples, the API returns `null`.
- `stale` means the last result is older than `2 × check interval + timeout + worker poll interval`.
- API timestamps use UTC (`Z`); the dashboard displays English dates in the browser's local time zone.

Checks reflect connectivity **from the monitoring server**. They do not prove a global outage or full application functionality. HTTP 403/429 can indicate bot protection. Run **one application instance per database**: scheduling and locks are process-local. Notifications, multi-user accounts, and distributed probes are not implemented.

## Development and verification

```sh
dotnet test UptimeMonitor.Api.slnx
dotnet build UptimeMonitor.Api.slnx -c Release -warnaserror
dotnet publish UptimeMonitor.Api/UptimeMonitor.Api.csproj -c Release -o artifacts/app
node --check UptimeMonitor.Api/wwwroot/app.js
```

By default, tests use isolated SQLite databases and stub HTTP responses; they do not probe real websites. Set `UPTIME_TEST_MYSQL` to run against a dedicated MySQL test server instead. Each test creates and removes its own database. See [CONTRIBUTING.md](CONTRIBUTING.md) for setup and test details.

[GitHub Actions](.github/workflows/ci.yml) is configured to run tests against both databases, build Release, audit NuGet dependencies, check browser JavaScript, publish the app, and smoke-test Docker Compose. [Dependabot](.github/dependabot.yml) checks NuGet, Docker, and Actions dependencies.

```text
UptimeMonitor.Api/
  Configuration/   Validated options and UTC serialization
  Controllers/     HTTP API and dashboard queries
  Data/            EF Core database context
  Migrations/      Versioned database schema
  Models/          Entities and request validation
  Security/        API-key middleware
  Services/        Checks, scheduling, incidents, retention, network policy
  wwwroot/         Dashboard with no frontend build step
UptimeMonitor.Api.Tests/  Unit and integration tests
docs/                    API and operations guides, dashboard preview
```

## Contributing and security

Read the [contribution guide](CONTRIBUTING.md) before submitting changes and the [security policy](SECURITY.md) for reporting vulnerabilities. Keep API keys, connection strings, `.env`, and generated artifacts out of commits.

## License

No open-source license has been selected for this repository yet.
