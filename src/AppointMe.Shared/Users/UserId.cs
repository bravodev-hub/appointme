using AppointMe.Shared.Domain;

namespace AppointMe.Shared.Users;

public readonly record struct UserId(Guid Value) : IId
{
    public static string Prefix => "usr";
}
