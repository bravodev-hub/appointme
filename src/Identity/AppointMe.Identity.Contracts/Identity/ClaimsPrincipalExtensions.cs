using System.Security.Claims;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Identity.Contracts.Identity;

public static class ClaimsPrincipalExtensions
{
    extension(ClaimsPrincipal claimsPrincipal)
    {
        public AuthenticatedUser ToAuthenticatedUser()
        {
            var subject = claimsPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? throw new AccessDeniedException("Missing subject claim");

            var name = claimsPrincipal.FindFirst(ClaimTypes.Name)?.Value
                       ?? throw new AccessDeniedException("The account has no name");

            var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value
                        ?? throw new AccessDeniedException("The account has no email address");

            return new AuthenticatedUser
            {
                IdentityProviderUserId = new IdentityProviderUserId(subject),
                Name = PersonName.FromFullName(name),
                Email = Email.Create(email),
                IsEmailVerified = claimsPrincipal.HasClaim("email_verified", "true")
            };
        }
    }
}
