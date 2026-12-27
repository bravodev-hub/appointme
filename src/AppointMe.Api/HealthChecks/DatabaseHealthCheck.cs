using AppointMe.Shared.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AppointMe.Api.HealthChecks;

internal sealed class DatabaseHealthCheck(IDbConnectionFactory connectionFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
            using var command = connection.CreateCommand();
            command.CommandText = "select 1";
            command.ExecuteScalar();

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new HealthCheckResult(
                context.Registration.FailureStatus,
                "The database is not reachable.",
                exception
            );
        }
    }
}
