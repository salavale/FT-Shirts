using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FTShirts.Web.Monitoring
{
    // Writes the result of the health checks as JSON instead of the default plain "Healthy" text, e.g.
    // { "status": "Healthy", "totalDurationMs": 12.3, "checks": [ { "name": "database", "status": "Healthy", ... } ] }
    public static class HealthResponseWriter
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        public static Task WriteJsonAsync(HttpContext httpContext, HealthReport report)
        {
            var response = new
            {
                status = report.Status.ToString(),
                totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                checks = report.Entries.Select(entry => new
                {
                    name = entry.Key,
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                    error = entry.Value.Exception?.Message
                })
            };

            httpContext.Response.ContentType = "application/json; charset=utf-8";
            return httpContext.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
        }
    }
}
