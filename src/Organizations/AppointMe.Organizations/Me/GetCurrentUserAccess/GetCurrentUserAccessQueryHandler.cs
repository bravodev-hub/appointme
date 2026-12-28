namespace AppointMe.Organizations.Me.GetCurrentUserAccess;

public sealed class GetCurrentUserAccessQueryHandler
{
    public static GetCurrentUserAccessResponse Handle(GetCurrentUserAccessQuery query, Principal principal)
    {
        if (principal is not MemberPrincipal memberPrincipal)
        {
            throw new AccessDeniedException("You are not a member of this company.");
        }

        return new GetCurrentUserAccessResponse
        {
            CompanyId = memberPrincipal.CompanyId.Value,
            Roles = [.. memberPrincipal.Roles.Select(role => role.Name)],
            Permissions = [.. memberPrincipal.Permissions.Select(permission => permission.Code)],
        };
    }
}
