namespace AppointMe.Organizations.Me.GetCurrentUser;

internal sealed class GetCurrentUserEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapGet("/me", GetCurrentUser)
            .WithName(nameof(GetCurrentUser))
            .WithoutCompany()
            .AllowAnonymous()
            .DisableRateLimiting();
    }

    private static async Task<GetCurrentUserResponse> GetCurrentUser(
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<GetCurrentUserResponse>(new GetCurrentUserQuery(), cancellationToken);
    }
}
