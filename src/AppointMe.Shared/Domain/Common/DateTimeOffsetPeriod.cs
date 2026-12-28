namespace AppointMe.Shared.Domain.Common;

public sealed record DateTimeOffsetPeriod(DateTimeOffset Start, DateTimeOffset End);

public static class DateTimeOffsetPeriodFactory
{
    extension(DateTimeOffsetPeriod)
    {
        public static DateTimeOffsetPeriod Create(DateTimeOffset start, DateTimeOffset end)
        {
            if (start.Offset != TimeSpan.Zero || end.Offset != TimeSpan.Zero)
            {
                throw new ValidationException("Start and end must be in UTC.");
            }

            if (end <= start)
            {
                throw new ValidationException("End time must be after start time.");
            }

            return new DateTimeOffsetPeriod(start, end);
        }

        public static DateTimeOffsetPeriod Create(DateTimeOffset start, DateTimeOffset end, TimeSpan maxLength)
        {
            var period = Create(start, end);
            if (end - start > maxLength)
            {
                var days = maxLength == TimeSpan.FromDays(1) ? "1 day" : $"{maxLength.TotalDays:0} days";
                throw new ValidationException($"The period can't be longer than {days}.");
            }

            return period;
        }

        public static DateTimeOffsetPeriod? CreateOrNull(DateTimeOffset? start, DateTimeOffset? end, TimeSpan maxLength)
        {
            return (start, end) switch
            {
                (null, null) => null,
                ({ } from, { } to) => Create(from, to, maxLength),
                _ => throw new ValidationException("Start and end must be provided together."),
            };
        }
    }
}
