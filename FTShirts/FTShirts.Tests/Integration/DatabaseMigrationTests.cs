using FTShirts.Web.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FTShirts.Tests.Integration
{
    public class DatabaseMigrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public DatabaseMigrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Startup_AppliesAllMigrationsAutomatically()
        {
            // Creating the client starts the application, which runs ApplyMigrationsAsync().
            using var client = _factory.CreateClient();

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FTShirtsContext>();

            var pending = await db.Database.GetPendingMigrationsAsync(Cancellation);
            var applied = await db.Database.GetAppliedMigrationsAsync(Cancellation);

            Assert.Empty(pending);
            Assert.Contains(applied, migration => migration.EndsWith("_InitialCreate"));
            Assert.Contains(applied, migration => migration.EndsWith("_AddPasswordToUser"));
        }

        [Fact]
        public async Task Startup_AfterMigrations_TablesCanBeQueried()
        {
            using var client = _factory.CreateClient();

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FTShirtsContext>();

            // If any table were missing these queries would throw.
            int shirts = await db.Shirts.CountAsync(Cancellation);
            int items = await db.CatalogueItems.CountAsync(Cancellation);
            int users = await db.Users.CountAsync(Cancellation);

            Assert.True(shirts >= 0);
            Assert.True(items >= 0);
            Assert.True(users >= 0);
        }
    }
}
