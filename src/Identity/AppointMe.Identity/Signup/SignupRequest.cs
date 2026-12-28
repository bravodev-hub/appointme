namespace AppointMe.Identity.Signup;

public sealed record SignupRequest
{
    public required string Name { get; init; }
    public required string Email { get; init; }
}
