# F-Shirts
Repo for Software Engineering I seminars at Vilnius University.
Project done by
1. Juan Salamanca 
2. Alberto Lopez 
3. Rodrigo Iniesta

## Demo
Demo of the web can be seen in the following video: https://youtu.be/MPDzRJ29t0s

## Database migrations
The API applies any pending Entity Framework Core migrations automatically when it starts
(`ApplyMigrationsAsync` in `Program.cs`), so a new or empty PostgreSQL database gets the full schema
without running `dotnet ef database update`. It can be disabled with `"Database": { "MigrateOnStartup": false }`.

To create a new migration after changing the model:
```
dotnet ef migrations add <Name> --project FTShirts/FTShirts.Web
```

## Continuous integration
`.github/workflows/ci.yml` runs on every pull request to `main`:
- **Code style**: `dotnet format` checks the code against `.editorconfig`.
- **Build and tests**: builds the solution and runs all unit and integration tests against a PostgreSQL
  service container, then publishes the code coverage in the run summary and fails if it is below `MIN_LINE_COVERAGE`.

Both checks are required to merge a pull request into `main`.

## Monitoring
Metrics are collected with OpenTelemetry and health checks with ASP.NET Core:

| Endpoint | What it shows |
|---|---|
| `/metrics` | Live metrics in Prometheus format: HTTP requests (count, duration, errors), .NET runtime (GC, memory, thread pool), EF Core / Npgsql and the shop's own metrics (`ftshirts_*`). |
| `/health` | JSON with the overall status and every health check (e.g. database connectivity). |
| `/health/live` | Liveness probe: returns `Healthy` while the process is running. |

Shop metrics (`FTShirts.Web/Monitoring/FTShirtsMetrics.cs`): logins and registrations by result,
shirts added to carts, second-hand shirts listed for sale and currently active users.

