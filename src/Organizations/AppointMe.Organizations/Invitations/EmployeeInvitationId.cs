using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Invitations;

public readonly record struct EmployeeInvitationId(Guid Value) : IId
{
    public static string Prefix => "inv";
}
