using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace AppointMe.Aspire;

internal static class LocalData
{
    /// <summary>
    /// Deletes the volumes of the containers and starts the containers again. The API is restarted with them, because it
    /// creates the database when it starts.
    /// </summary>
    public static async Task<ExecuteCommandResult> Reset(
        ExecuteCommandContext context,
        ContainerResource[] containers,
        IResource api
    )
    {
        var commands = context.Services.GetRequiredService<ResourceCommandService>();
        var notifications = context.Services.GetRequiredService<ResourceNotificationService>();
        var cancellationToken = context.CancellationToken;

        // An API that waits for the containers starts by itself when they are ready. Stopping it would never finish.
        var current = await notifications.WaitForResourceAsync(api.Name, _ => true, cancellationToken);
        var isWaiting = current.Snapshot.State?.Text == KnownResourceStates.Waiting;
        IResource[] resources = isWaiting ? containers : [.. containers, api];

        await Task.WhenAll(
            resources.Select(resource =>
                commands.ExecuteCommandAsync(resource, KnownResourceCommands.StopCommand, cancellationToken)
            )
        );

        try
        {
            foreach (var volume in containers.SelectMany(VolumesOf))
            {
                var users = await Docker(["ps", "--all", "--quiet", "--filter", $"volume={volume}"], cancellationToken);
                foreach (var container in users.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    await Docker(["rm", container], cancellationToken);
                }

                await Docker(["volume", "rm", "--force", volume], cancellationToken);
            }
        }
        catch (InvalidOperationException exception)
        {
            return CommandResults.Failure(exception);
        }

        var started = await Task.WhenAll(
            resources.Select(resource =>
                commands.ExecuteCommandAsync(resource, KnownResourceCommands.StartCommand, cancellationToken)
            )
        );

        return started.FirstOrDefault(result => !result.Success)
            ?? CommandResults.Success("The local data is deleted.");
    }

    private static IEnumerable<string> VolumesOf(ContainerResource container) =>
        container
            .Annotations.OfType<ContainerMountAnnotation>()
            .Where(mount => mount.Type == ContainerMountType.Volume)
            .Select(mount => mount.Source)
            .OfType<string>();

    private static async Task<string> Docker(string[] arguments, CancellationToken cancellationToken)
    {
        var result = await Process.RunAndCaptureTextAsync("docker", arguments, cancellationToken);

        return result.ExitStatus.ExitCode == 0
            ? result.StandardOutput
            : throw new InvalidOperationException(
                $"'docker {string.Join(' ', arguments)}' failed: {result.StandardError.Trim()}"
            );
    }
}
