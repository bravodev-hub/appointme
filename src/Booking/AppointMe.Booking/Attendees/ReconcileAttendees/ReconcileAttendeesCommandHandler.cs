using System.Runtime.CompilerServices;
using AppointMe.Booking.Database;
using AppointMe.Crm.Contracts.Customers;
using AppointMe.Shared.Pagination;
using Microsoft.Extensions.Logging;

namespace AppointMe.Booking.Attendees.ReconcileAttendees;

public sealed partial class ReconcileAttendeesCommandHandler(
    BookingDbContext dbContext,
    ICustomerRehydrationSource source,
    AttendeeSynchronizer synchronizer,
    ILogger<ReconcileAttendeesCommandHandler> logger
)
{
    private const int PageSize = 100;

    public async Task HandleAsync(ReconcileAttendeesCommand _, CompanyId companyId, CancellationToken cancellationToken)
    {
        await foreach (var snapshot in GetCustomerSnapshots(companyId, cancellationToken))
        {
            await ReconcileAttendee(snapshot, companyId, cancellationToken);
        }

        LogReconciliationFinished(companyId.Value);
    }

    private async IAsyncEnumerable<CustomerSnapshot> GetCustomerSnapshots(
        CompanyId companyId,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var pageNumber = 1;
        var hasMore = true;

        while (hasMore)
        {
            var page = await source.GetByCompany(
                companyId.Value,
                new PaginationFilter(limit: PageSize, page: pageNumber),
                cancellationToken
            );

            foreach (var snapshot in page.Items)
            {
                yield return snapshot;
            }

            hasMore = pageNumber < page.TotalPages;
            pageNumber++;
        }
    }

    private async Task ReconcileAttendee(
        CustomerSnapshot snapshot,
        CompanyId companyId,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await synchronizer.Apply(snapshot, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogAttendeeReconciliationFailed(exception, new AttendeeId(snapshot.CustomerId), companyId.Value);

            dbContext.ChangeTracker.Clear();
        }
    }

    [LoggerMessage(LogLevel.Information, "Finished attendee reconciliation for company {CompanyId}.")]
    private partial void LogReconciliationFinished(Guid companyId);

    [LoggerMessage(LogLevel.Error, "Failed to reconcile attendee {AttendeeId} in company {CompanyId}.")]
    private partial void LogAttendeeReconciliationFailed(
        Exception exception,
        ResourceId<AttendeeId> attendeeId,
        Guid companyId
    );
}
