using AppointMe.Shared.Domain;

namespace AppointMe.Identity.Users.RegisterUser;

public sealed record UserRegistered(Guid UserId) : IDomainEvent;
