namespace AppointMe.Shared.Authorization.Roles;

public record Role(string Name)
{
    public const int MaxLength = 50;

    public static readonly SystemRole Owner = new("Owner");
    public static readonly Role Manager = new("Manager");
    public static readonly Role Staff = new("Staff");
    public static readonly Role Receptionist = new("Receptionist");

    public static IReadOnlyCollection<Role> BuiltIn { get; } = [Owner, Manager, Staff, Receptionist];
    public static IReadOnlyCollection<Role> Configurable { get; } = [.. BuiltIn.Where(role => role is not SystemRole)];
}

public static class RoleFactory
{
    extension(Role)
    {
        public static Role Create(string name) =>
            Role.BuiltIn.FirstOrDefault(role => role.Name == name)
            ?? throw new ValidationException($"Unknown role: '{name}'.", code: RoleErrorCodes.UnknownRole);
    }
}
