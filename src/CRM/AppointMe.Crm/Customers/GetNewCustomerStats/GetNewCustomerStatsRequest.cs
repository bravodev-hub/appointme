namespace AppointMe.Crm.Customers.GetNewCustomerStats;

public sealed record GetNewCustomerStatsRequest
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
    public DateTimeOffset? CompareFrom { get; init; }
    public DateTimeOffset? CompareTo { get; init; }
    public required string Bucket { get; init; }
    public required string TimeZone { get; init; }
}

public static class GetNewCustomerStatsRequestExtensions
{
    extension(GetNewCustomerStatsRequest request)
    {
        public GetNewCustomerStatsQuery ToQuery()
        {
            if (request.CompareFrom.HasValue != request.CompareTo.HasValue)
            {
                throw new ValidationException("CompareFrom and CompareTo must be provided together.");
            }

            var bucket = StatsBucket.Parse(request.Bucket);
            return new GetNewCustomerStatsQuery
            {
                Period = DateTimeOffsetPeriod.Create(request.From, request.To, bucket.MaxPeriod),
                ComparePeriod =
                    request.CompareFrom.HasValue && request.CompareTo.HasValue
                        ? DateTimeOffsetPeriod.Create(
                            request.CompareFrom.Value,
                            request.CompareTo.Value,
                            bucket.MaxPeriod
                        )
                        : null,
                Bucket = bucket,
                TimeZone = request.TimeZone,
            };
        }
    }
}
