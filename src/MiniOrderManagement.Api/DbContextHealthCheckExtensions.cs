using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

public static class DbContextHealthCheckExtensions
{
    public static IHealthChecksBuilder AddDbContextCheck<T>(this IHealthChecksBuilder builder)
        where T : DbContext =>
        builder.Add(
            new HealthCheckRegistration(
                typeof(T).Name,
                sp => new DbContextHealthCheck<T>(sp),
                HealthStatus.Unhealthy,
                []
            )
        );

    private sealed class DbContextHealthCheck<T>(IServiceProvider services) : IHealthCheck
        where T : DbContext
    {
        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken ct = default
        )
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<T>();
            return await db.Database.CanConnectAsync(ct)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database connection failed.");
        }
    }
}
