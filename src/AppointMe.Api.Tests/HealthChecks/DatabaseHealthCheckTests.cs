using System.Data.Common;
using AppointMe.Api.HealthChecks;
using AppointMe.Shared.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AppointMe.Api.Tests.HealthChecks;

public class DatabaseHealthCheckTests
{
    [Fact]
    public async Task should_report_unhealthy_when_database_is_unreachable()
    {
        var failure = new InvalidOperationException("no route to host");
        var healthCheck = new DatabaseHealthCheck(new FailingConnectionFactory(failure));

        var result = await healthCheck.CheckHealthAsync(
            CreateContext(healthCheck),
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Same(failure, result.Exception);
    }

    [Fact]
    public async Task should_propagate_cancellation()
    {
        var healthCheck = new DatabaseHealthCheck(new FailingConnectionFactory(new OperationCanceledException()));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            healthCheck.CheckHealthAsync(CreateContext(healthCheck), TestContext.Current.CancellationToken)
        );
    }

    private static HealthCheckContext CreateContext(IHealthCheck healthCheck) =>
        new()
        {
            Registration = new HealthCheckRegistration("database", healthCheck, HealthStatus.Unhealthy, tags: null),
        };

    private sealed class FailingConnectionFactory(Exception exception) : IDbConnectionFactory
    {
        public Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken) =>
            Task.FromException<DbConnection>(exception);
    }
}
