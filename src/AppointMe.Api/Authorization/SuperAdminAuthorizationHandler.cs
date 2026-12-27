using AppointMe.Api.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace AppointMe.Api.Authorization;

public sealed class SuperAdminAuthorizationHandler(
    HttpIdentityResolver httpIdentityResolver,
    SuperAdminRegistry registry
) : AuthorizationHandler<SuperAdminRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SuperAdminRequirement requirement
    )
    {
        var identity = await httpIdentityResolver.Resolve(CancellationToken.None);

        if (identity is UserIdentity user && registry.IsSuperAdmin(user.Email.Value))
        {
            context.Succeed(requirement);
        }
    }
}
