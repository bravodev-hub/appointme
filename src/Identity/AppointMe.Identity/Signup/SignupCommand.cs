namespace AppointMe.Identity.Signup;

public sealed record SignupCommand
{
    public required string Name { get; init; }
    public required string Email { get; init; }
}
