namespace AppointMe.Booking.ServiceProviders.Database;

internal sealed record ServiceProviderRecord
{
    public required Guid Id { get; init; }
    public required string FirstName { get; init; }
    public string? LastName { get; init; }
}

internal static class ServiceProviderRecordExtensions
{
    extension(ServiceProviderRecord record)
    {
        internal ServiceProviderDto ToDto()
        {
            var personName = new PersonName(record.FirstName, record.LastName);
            return new ServiceProviderDto
            {
                Id = new ServiceProviderId(record.Id),
                FirstName = personName.FirstName,
                LastName = personName.LastName,
                FullName = personName.FullName,
            };
        }
    }
}
