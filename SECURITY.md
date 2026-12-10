# Security policy

## Reporting a vulnerability

Please avoid posting exploit details, credentials, or private network information in a public issue. If available, use this repository's **Security → Report a vulnerability** option on GitHub. Otherwise, contact the repository owner privately through a contact method listed on their profile before sharing sensitive details.

Include the affected commit, reproduction steps using test data, expected and actual behavior, and potential impact. This is a portfolio project without a guaranteed response time or long-term support schedule.

## Deployment boundaries

- Use HTTPS for remote dashboard/API access and a randomly generated API key.
- Run one application instance per database; current locks are process-local.
- Use a dedicated database account and keep secrets outside source control.
- The dashboard shell and health endpoints are public; `/api/*` routes require a key outside keyless loopback Development access.
- Monitoring is intended for public HTTP/HTTPS URLs. Do not remove address or redirect validation to monitor private services without a separate threat review.

See the [operations guide](docs/operations.md) for configuration, reverse-proxy behavior, and database maintenance.
