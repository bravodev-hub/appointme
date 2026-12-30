using AppointMe.Api.Demo;
using AppointMe.Api.Wolverine.Middleware;
using AppointMe.Booking.Contracts.Attendees.Events;
using AppointMe.Shared.Domain;
using AppointMe.Shared.Domain.Errors;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Model;
using Microsoft.Data.SqlClient;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.AzureServiceBus;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.RDBMS;
using Wolverine.SqlServer;

[assembly: WolverineModule]

namespace AppointMe.Api.Wolverine;

public static class WolverineHostBuilderExtensions
{
    private const int DuplicateKey = 2627;

    extension(IHostBuilder builder)
    {
        public void AddWolverine(IConfiguration configuration, IHostEnvironment environment, bool isCodegen)
        {
            var transport = configuration["Wolverine:Transport"] ?? "SqlDurable";

            builder.UseWolverine(options =>
            {
                options.PersistMessagesWithSqlServer(
                    configuration.GetConnectionString("AppointMeSql")
                        ?? throw new InvalidOperationException("Connection string 'AppointMeSql' not found"),
                    schema: "wolverine"
                );

                options.Durability.DurabilityAgentEnabled = !isCodegen;

                options.CodeGeneration.TypeLoadMode = environment.IsDevelopment()
                    ? TypeLoadMode.Dynamic
                    : TypeLoadMode.Static;

                // Build-time OpenAPI generation starts the host with no database and no pre-built handler types.
                // Mediator mode only affects a started host, so the handler code `codegen write` emits is unchanged.
                if (isCodegen)
                {
                    options.Durability.Mode = DurabilityMode.MediatorOnly;
                    options.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;
                }

                // Modules keep the classes behind their contracts internal, so the generated code can't create them
                // itself and has to ask the container for them.
                options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;

                options.Durability.MessageIdentity = MessageIdentity.IdAndDestination;

                // Registering the saga makes its table part of the storage Wolverine creates and upgrades at
                // startup. Otherwise the table is only touched on the saga's first use, while the open-saga
                // metric queries it every minute from the start and fails on a table an older Wolverine created.
                options.AddSagaType<DemoSeedingSaga>();

                options.Policies.Add<CompanyPolicy>();
                options.Policies.Add<IdentityPolicy>();
                options.Policies.Add<PrincipalPolicy>();
                options.MetadataRules.Add(new QueuedMessageRule());

                options.UseEntityFrameworkCoreTransactions();
                options.PublishDomainEventsFromEntityFrameworkCore<AggregateRoot>(root =>
                {
                    return root.Events.Select(domainEvent => domainEvent.AsSystem());
                });
                options.Policies.UseDurableLocalQueues();
                options.Policies.AutoApplyTransactions();

                // InvokeAsync throws the failure to its caller, which logs it. A queued message is logged as an
                // error once it's moved to the error queue.
                options.Policies.MessageFailureLogLevel(LogLevel.Debug);
                options.OnException<ValidationException>().MoveToErrorQueue();

                // Demo seeding projects 150 attendees at once, and every one of those events updates the
                // same saga. One at a time keeps them from colliding on a single node; the retries cover
                // the collisions that remain when several nodes share the queue, and two events that start
                // the same saga at once: the second one can't insert it, but finds it on the retry.
                options.LocalQueueFor<AttendeeProjected>().Sequential();
                options
                    .OnException<SagaConcurrencyException>()
                    .Or<SqlException>(exception => exception.Number == DuplicateKey)
                    .RetryWithCooldown(
                        TimeSpan.FromMilliseconds(50),
                        TimeSpan.FromMilliseconds(250),
                        TimeSpan.FromSeconds(1)
                    );

                switch (transport)
                {
                    case "SqlDurable":
                        // SQL durable local queues only — already wired above. No external broker.
                        break;
                    case "AzureServiceBus":
                        var serviceBusConnection = configuration.GetConnectionString("AppointMeMessaging")
                            ?? throw new InvalidOperationException(
                                "Connection string 'AppointMeMessaging' is required when Wolverine:Transport=AzureServiceBus."
                            );
                        options.UseAzureServiceBus(serviceBusConnection).AutoProvision();
                        break;
                    default:
                        throw new InvalidOperationException(
                            $"Unknown Wolverine:Transport '{transport}'. Expected 'SqlDurable' or 'AzureServiceBus'."
                        );
                }
            });
        }
    }
}
