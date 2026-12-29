using AppointMe.Shared.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AppointMe.Api.HealthChecks;

internal sealed class DatabaseHealthCheck(IDbConnectionFactory connectionFactory) : IHealthCheck
{
    private const int CommandTimeoutSeconds = 2;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "select 1";
            // The token isn't enough: a cancelled command waits until the server confirms it, and a server that
            // hangs never does.
            command.CommandTimeout = CommandTimeoutSeconds;
            await command.ExecuteScalarAsync(cancellationToken);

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
