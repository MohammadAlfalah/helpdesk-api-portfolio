# Portfolio reliability investigation — 8 December 2026

## TenantCore
- Reported identifier 8295940 is the prefix of failed commit 82959405535265ef15311a8f91feba0635d6d5cb, not an Actions run ID.
- Failed run: https://github.com/MohammadAlfalah/tenantcore-portfolio/actions/runs/47633217107
- Build succeeded; tests failed (9 passed, 8 failed) because Program.cs validated Jwt:Secret before the WebApplicationFactory configuration callback applied.
- Existing corrective commit dcdb352 supplies a randomly generated signing secret and dummy connection string before startup; tests retain real authentication/startup validation.
- Confirmed successful run: https://github.com/MohammadAlfalah/tenantcore-portfolio/actions/runs/47633334882
- All 17 tests passed; frontend lint/build and both Docker builds passed. No TenantCore source changes were necessary during this investigation. This does not establish a deployed TenantCore service.

## Helpdesk deployment
- Render service: helpdesk-api (free Docker web service).
- Render currently tracks the private original MohammadAlfalah/helpdesk-api, not this public portfolio repository.
- Last successful deployed commit shown by Render: 9807300. A later documentation-only deployment failed.
- December 6 runtime logs show Npgsql/SocketException "Name or service not known" for the configured PostgreSQL host during startup Database.Migrate(), Program.cs line 103.
- The old PostgreSQL resource is absent from both the workspace's service list and the Blueprint's resources. The repository originally provisioned an expiring free Render PostgreSQL database. These observations support database deletion/expiry as the infrastructure cause; exact deletion history was not available.
- The reported exit status 139 does not, by itself, prove this was an out-of-memory event or establish the native cause of a SIGSEGV. The application exception above is confirmed; no core dump was available.
- A live /health request initiated a Render cold start; successful readiness has not yet been established.

## Changes and justification
1. Program.cs and Health/PostgresHealthCheck.cs: /health now performs a scoped PostgreSQL connectivity check with a five-second health-check timeout. Failures produce 503 and a generic public response, preventing false readiness after a dependency outage. /health/live remains process-only.
2. Data/DatabaseUrl.cs: use NpgsqlConnectionStringBuilder rather than interpolating decoded credentials, so semicolons/quotes in passwords cannot change connection options. Validate URL shape with generic errors and preserve explicit sslmode, including verify-full; remove unconditional certificate-trust bypass.
3. Unit/DatabaseUrlTests.cs: regression cases for escaped credentials, ports, TLS modes, invalid configuration and missing URL.
4. Integration/HelpDeskApiFactory.cs and Integration/TicketsApiTests.cs: stop/restart the real test PostgreSQL container to verify healthy -> 503 -> healthy readiness, while liveness remains available. All original API authorization and business tests remain enabled.
5. render.yaml: provision only the free web service, accepting DATABASE_URL as a secret rather than automatically creating another expiring database. Do not apply a Blueprint resource-removal diff to an existing database without reviewing backup/migration status.
6. README.md: document the durable-database requirement, readiness/liveness behavior and cold-start limitation.

## Validation and release gate
- Baseline public Helpdesk CI passed before these changes: run 47632396873, including unit/integration tests and Docker image build.
- Local source was retrieved via the connected repository interface. Shell DNS cannot resolve GitHub/NuGet and Docker Desktop's engine is not running. Local execution cannot replace CI in this environment.
- A new pull-request CI run must pass all tests and the Docker build before merging.
- Deployment remains blocked pending an authorized durable PostgreSQL destination and connection secret. Do not create another expiring database, enable a paid plan, silently switch database engines, discard existing data, or claim a deployment repair based only on source checks.

## Recovery and verification
1. Choose an existing authorized PostgreSQL service or a no-cost service with a suitable ongoing plan. Keep credentials out of commits, logs and this report.
2. Restore any available backup before connecting the app if old data must be retained. Do not claim recovery of the missing database without evidence.
3. Point Render at this public portfolio repository after CI passes, or explicitly port reviewed changes into the private original; avoid deploying stale source.
4. Set DATABASE_URL securely using an external direct endpoint with verified TLS, retain Jwt__Key, and configure optional demo seed passwords only if sample accounts are wanted.
5. Deploy at the existing free compute plan; verify startup migrations, /health, Swagger, UI, customer registration/login, ticket creation/readback and cross-customer isolation. Confirm data survives a service restart and inspect logs for recurrence.
6. Record the deployed SHA, test totals and final outcome below before marking the incident resolved.

## Current outcome
TenantCore: previously fixed and CI verified.
Helpdesk: infrastructure cause diagnosed; source hardening prepared; durable database and deployed end-to-end validation outstanding.
