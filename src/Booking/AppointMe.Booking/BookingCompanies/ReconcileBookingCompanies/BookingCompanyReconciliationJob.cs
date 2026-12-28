using Microsoft.Extensions.Logging;

namespace AppointMe.Booking.BookingCompanies.ReconcileBookingCompanies;

public sealed partial class BookingCompanyReconciliationJob(
    IMessageBus bus,
    ILogger<BookingCompanyReconciliationJob> logger
)
{
    public async Task Run(CancellationToken cancellationToken)
    {
        await bus.InvokeAsSystemWithoutCompany(new ReconcileBookingCompaniesCommand(), cancellationToken);
        LogReconciliationFinished();
    }

    [LoggerMessage(LogLevel.Information, "Booking company reconciliation finished.")]
    private partial void LogReconciliationFinished();
}
