# Contributing

## Local setup

Follow the [README](README.md#run-locally) to run the application with .NET SDK 10 and MySQL. Keep credentials in user secrets or environment variables. UI copy, API messages, comments, and documentation should be in English.

## Making a change

1. Create a branch with a focused change.
2. Follow the surrounding C# and JavaScript conventions and `.editorconfig`.
3. Add or update tests when behavior changes, and update relevant documentation.
4. Run the checks below and describe their results in your pull request.

```sh
dotnet restore UptimeMonitor.Api.slnx
dotnet build UptimeMonitor.Api.slnx -c Release --no-restore -warnaserror
dotnet test UptimeMonitor.Api.slnx -c Release --no-build
node --check UptimeMonitor.Api/wwwroot/app.js
```

For dashboard changes, also inspect desktop and mobile layouts, empty and error states, forms, and keyboard navigation. There is no frontend build pipeline.

## Database tests

The default test suite uses SQLite in memory and stub HTTP responses, so it needs no running MySQL server or external websites. It covers API access, CRUD, validation, incident transitions, cancellation, timeouts, retention, concurrency, and public-address rules.

To exercise the MySQL provider and migrations, use a **dedicated test server** with an account that can create and drop databases. Each test creates a uniquely named `uptime_tests_<guid>` database and removes only that database afterward. Do not point tests at a production server.

```powershell
$env:UPTIME_TEST_MYSQL = 'Server=127.0.0.1;User=test_admin;Password=TEST_PASSWORD'
try {
    dotnet test UptimeMonitor.Api.slnx -c Release
} finally {
    Remove-Item Env:UPTIME_TEST_MYSQL
}
```

For schema changes, add a new migration rather than editing applied migrations, and verify it against MySQL. Keep EF Core and Pomelo package versions compatible.

## Pull requests and issues

Explain the problem, resulting behavior, and relevant verification. Include screenshots for visible changes. Keep unrelated refactors separate and never commit real API keys, database passwords, `.env`, database dumps, or generated build artifacts. Use the [security policy](SECURITY.md) for vulnerabilities rather than a public issue.
