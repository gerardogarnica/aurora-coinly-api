---
paths:
  - "src/Aurora.Coinly.Api/Extensions/HealthCheckExtensions.cs"
  - "src/Aurora.Coinly.Api/DependencyInjection.cs"
  - "src/Aurora.Coinly.Api/Program.cs"
  - "src/Aurora.Coinly.Api/Middlewares/**/*.cs"
  - "src/Aurora.Coinly.Api/Dockerfile"
  - "docker-compose*.yml"
---

# Health checks, errors and observability

## Health

Both endpoints are mapped by `MapHealthCheckEndpoints` (`Api/Extensions/HealthCheckExtensions.cs`) outside the `/api/v1/coinly` route group, and are anonymous:

| Endpoint | Answers | Runs | Use it for |
|---|---|---|---|
| `/alive` | Does the process respond? | Checks tagged `live` (`self`) | The container or orchestrator, which restarts what fails |
| `/health` | Can it do its work? | Every check, `DatabaseHealthCheck` included | Monitoring and alerts |

- **Never point something that restarts the container at `/health`**: a database outage would restart a healthy API in a loop. For the same reason, a check of an external dependency is never tagged `live`.
- `/health` answers a JSON with each check, and 503 when one fails. `DatabaseHealthCheck` (`Infrastructure/Database/`) opens a connection with a 5 second timeout, so the endpoint is limited to 30 requests per minute and IP. `/alive` has no limit: a 429 would look like a dead process.
- A failing check must return a fixed description, never the host, the port or the exception message, because both endpoints are anonymous. Log the exception instead.
- Neither answers until the migrations end (`startup-and-migrations.md`), so give the probe a start period.
- The runtime image (`aspnet:10.0`) has no `curl`, `wget` or `bash`: a Docker `HEALTHCHECK` that runs one of them inside the container always fails. Probe from outside (the proxy or a monitor), or add the tool to the `Dockerfile` first.

## Errors

- Expected failures are `Result`s mapped by `ApiResponses.Problem` to ProblemDetails (`type`, `title`, `status`, `detail`, plus `errors` for validation).
- `LoggingBehavior` (Application) logs each command and query: `Information` on start and success; on failure, the error code and message at `Warning` for expected outcomes (validation, not found, conflict, unauthorized) and at `Error` only for `BaseErrorType.Failure`. It logs only the request's type name (`RequestName`), never its contents, so commands carrying passwords or tokens need no redacted `ToString()`. Keep it that way: logging the request object would put those secrets in Seq.
- `PerformanceBehavior` (Application) logs a `Warning` "Long-running request {RequestName} ({ElapsedMilliseconds} milliseconds)" for any command or query over 500 ms, including one that ends in an exception. Search Seq by `RequestName`, the same property `LoggingBehavior` uses.
- Unexpected exceptions go through `ValidationExceptionHandler` and `GlobalExceptionHandler` (`Api/Middlewares/`), registered with `AddExceptionHandler`; `AddProblemDetails` adds a `requestId` (the trace identifier) to every ProblemDetails. A 500 never carries the exception message.
- A body or parameter that can't be read (malformed JSON, an enum value that doesn't exist) is a 400 in every environment: `AddErrorHandling` sets `RouteHandlerOptions.ThrowOnBadRequest = false`. With the default, Development throws and the answer is a 500.

## Swagger

`UseSwagger`/`UseSwaggerUI` run only in Development and Staging; in Production `/swagger` is a 404. The document declares the `Bearer` scheme (`AddApiServices`), so **Authorize** in the UI takes the access token from `auth/login`. The requirement is global: `auth/login` and `auth/refresh` also show the lock, but don't need the token.

## OpenTelemetry

- `AddObservability` (`Api/DependencyInjection.cs`) configures tracing (ASP.NET Core, HttpClient, Npgsql), metrics (ASP.NET Core, HttpClient, runtime) and logs with scopes and formatted messages, exported over OTLP (`UseOtlpExporter`). The service name is the application name.
- Locally, Docker Compose sends OTLP to Seq (`OTEL_EXPORTER_OTLP_ENDPOINT=http://aurora.coinly.seq:5341/ingest/otlp`, UI on http://localhost:8080). Without that variable the exporter targets the OTLP default endpoint.
- There is no Serilog; log through `ILogger<T>` with message templates (`"... {OutboxId}"`), never string interpolation — Sonar flags it and it defeats structured logging.
- `/health` and `/alive` are not excluded from tracing, so health probes show up as spans.
