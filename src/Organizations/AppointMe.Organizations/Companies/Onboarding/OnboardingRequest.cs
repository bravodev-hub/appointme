namespace AppointMe.Organizations.Companies.Onboarding;

public sealed record OnboardingRequest
{
    public required string CompanyName { get; init; }
    public required string TimeZone { get; init; }
}
