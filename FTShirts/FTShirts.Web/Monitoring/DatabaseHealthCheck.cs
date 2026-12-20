using FTShirts.Web.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FTShirts.Web.Monitoring
{
    // Health check that tells whether the PostgreSQL database can be reached.
    // It is shown in /health together with the other checks.
    public sealed class DatabaseHealthCheck : IHealthCheck
    {
        private readonly FTShirtsContext _context;

        public DatabaseHealthCheck(FTShirtsContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                bool canConnect = await _context.Database.CanConnectAsync(cancellationToken);

                return canConnect
                    ? HealthCheckResult.Healthy("The database is reachable.")
                    : HealthCheckResult.Unhealthy("Cannot connect to the database.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("Error while connecting to the database.", ex);
            }
        }
    }
}
