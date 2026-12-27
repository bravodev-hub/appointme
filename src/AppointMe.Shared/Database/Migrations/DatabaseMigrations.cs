using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AppointMe.Shared.Database.Migrations;

internal sealed class DatabaseMigrationOptions
{
    private readonly HashSet<Type> _seen = [];
    private readonly List<Type> _ordered = [];

    public IReadOnlyList<Type> ContextTypes => _ordered;

    public void Register<TContext>()
        where TContext : DbContext
    {
        if (_seen.Add(typeof(TContext)))
        {
            _ordered.Add(typeof(TContext));
        }
    }
}

internal sealed partial class DatabaseMigrator(
    IServiceScopeFactory scopeFactory,
    IOptions<DatabaseMigrationOptions> options,
    ILogger<DatabaseMigrator> logger
)
{
    public async Task Migrate(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();

        foreach (var contextType in options.Value.ContextTypes)
        {
            await MigrateContext(scope.ServiceProvider, contextType, cancellationToken);
        }
    }

    private async Task MigrateContext(
        IServiceProvider serviceProvider,
        Type contextType,
        CancellationToken cancellationToken
    )
    {
        var context = (DbContext)serviceProvider.GetRequiredService(contextType);

        LogApplyingMigrations(contextType.Name);

        await context.Database.MigrateAsync(cancellationToken);

        LogMigrationsApplied(contextType.Name);
    }

    [LoggerMessage(LogLevel.Information, "Applying migrations for {Context}...")]
    private partial void LogApplyingMigrations(string context);

    [LoggerMessage(LogLevel.Information, "Migrations applied for {Context}.")]
    private partial void LogMigrationsApplied(string context);
}

public static class DatabaseMigrationsExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDatabaseMigration<TContext>()
            where TContext : DbContext
        {
            services.TryAddSingleton<DatabaseMigrator>();
            services.Configure<DatabaseMigrationOptions>(options =>
            {
                options.Register<TContext>();
            });

            return services;
        }
    }

    extension(IHost host)
    {
        /// <summary>Applies the migrations of every module. Creates the database if the server doesn't have it yet.</summary>
        public Task MigrateDatabases(CancellationToken cancellationToken = default)
        {
            return host.Services.GetRequiredService<DatabaseMigrator>().Migrate(cancellationToken);
        }
    }
}
