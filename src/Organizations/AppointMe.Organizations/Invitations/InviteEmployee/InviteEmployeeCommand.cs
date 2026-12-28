namespace AppointMe.Organizations.Invitations.InviteEmployee;

public sealed record InviteEmployeeCommand
{
    public required string Email { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
}
