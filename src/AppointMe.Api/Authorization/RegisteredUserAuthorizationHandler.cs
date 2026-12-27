using AppointMe.Api.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace AppointMe.Api.Authorization;

public sealed class RegisteredUserAuthorizationHandler(HttpIdentityResolver httpIdentityResolver)
    : AuthorizationHandler<RegisteredUserRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RegisteredUserRequirement requirement
    )
    {
        var identity = await httpIdentityResolver.Resolve(CancellationToken.None);

        if (identity is UserIdentity)
        {
            context.Succeed(requirement);
        }
    }
}
