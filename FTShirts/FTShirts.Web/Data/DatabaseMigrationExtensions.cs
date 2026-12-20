using Microsoft.EntityFrameworkCore;

namespace FTShirts.Web.Data
{
    // Applies the Entity Framework migrations automatically when the application starts,
    // so nobody has to run "dotnet ef database update" by hand (locally, in CI or on a server).
    public static class DatabaseMigrationExtensions
    {
        public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

        public static async Task ApplyMigrationsAsync(this WebApplication app)
        {
            // Can be turned off with "Database:MigrateOnStartup": false in appsettings.json
            // or with the environment variable Database__MigrateOnStartup=false.
            if (!app.Configuration.GetValue(MigrateOnStartupKey, defaultValue: true))
            {
                return;
            }

            await using var scope = app.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<FTShirtsContext>();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(DatabaseMigrationExtensions));

            // Migrations only exist for relational databases (not for the EF in-memory provider used in unit tests).
            if (!context.Database.IsRelational())
            {
                return;
            }

            var pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();

            if (pendingMigrations.Count == 0)
            {
                logger.LogInformation("Database schema is up to date, no migrations to apply.");
                return;
            }

            logger.LogInformation(
                "Applying {Count} pending migration(s): {Migrations}",
                pendingMigrations.Count,
                string.Join(", ", pendingMigrations));

            await context.Database.MigrateAsync();

            logger.LogInformation("Database migrations applied successfully.");
        }
    }
}
