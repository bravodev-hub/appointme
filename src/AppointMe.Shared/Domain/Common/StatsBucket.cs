namespace AppointMe.Shared.Domain.Common;

public enum StatsBucket
{
    Day,
    Week,
    Month,
}

public static class StatsBucketExtensions
{
    // A stats response holds one entry per bucket, so the period is capped at roughly this many: a little over a
    // year of days. The dashboard's longest preset is a year of months.
    private const int MaxBuckets = 400;

    extension(StatsBucket bucket)
    {
        public TimeSpan MaxPeriod =>
            bucket switch
            {
                StatsBucket.Week => TimeSpan.FromDays(MaxBuckets * 7),
                StatsBucket.Month => TimeSpan.FromDays(MaxBuckets * 31),
                _ => TimeSpan.FromDays(MaxBuckets),
            };
    }
}

public static class StatsBucketFactory
{
    extension(StatsBucket)
    {
        public static StatsBucket Parse(string value)
        {
            return value.ToLowerInvariant() switch
            {
                "day" => StatsBucket.Day,
                "week" => StatsBucket.Week,
                "month" => StatsBucket.Month,
                _ => throw new ValidationException($"Unknown bucket '{value}'. Expected 'day', 'week' or 'month'."),
            };
        }
    }
}
