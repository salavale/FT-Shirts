using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FTShirts.Tests.Integration
{
    public class MonitoringApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public MonitoringApiTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Health_DatabaseReachable_ReturnsHealthyAsJson()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/health", Cancellation);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            Assert.Equal("Healthy", body.GetProperty("status").GetString());

            var databaseCheck = Assert.Single(
                body.GetProperty("checks").EnumerateArray(),
                check => check.GetProperty("name").GetString() == "database");
            Assert.Equal("Healthy", databaseCheck.GetProperty("status").GetString());
        }

        [Fact]
        public async Task HealthLive_ReturnsHealthyWithoutRunningChecks()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/health/live", Cancellation);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            Assert.Equal("Healthy", body.GetProperty("status").GetString());
            Assert.Empty(body.GetProperty("checks").EnumerateArray());
        }

        [Fact]
        public async Task Metrics_ExposesHttpAndBusinessMetricsInPrometheusFormat()
        {
            using var client = _factory.CreateClient();

            // A failed login: records the business metric (and an HTTP request).
            var login = await client.PostAsJsonAsync(
                "/api/user/login",
                new { username = $"nobody_{Guid.NewGuid():N}", password = "wrong" },
                Cancellation);
            Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

            var response = await client.GetAsync("/metrics", Cancellation);
            // Prometheus names use "_" instead of "." (ftshirts.user.logins -> ftshirts_user_logins_total).
            string metrics = (await response.Content.ReadAsStringAsync(Cancellation)).Replace('.', '_');

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("ftshirts_user_logins", metrics);
            Assert.Contains("ftshirts_users_active", metrics);
            Assert.Contains("http_server_", metrics);
        }
    }
}
