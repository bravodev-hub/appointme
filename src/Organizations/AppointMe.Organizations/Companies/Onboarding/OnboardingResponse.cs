namespace AppointMe.Organizations.Companies.Onboarding;

public sealed record OnboardingResponse
{
    public required ResourceId<CompanyId> Id { get; init; }
}
