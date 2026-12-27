using System.Security.Claims;

namespace AppointMe.Api.Tests.Authentication;

public static class SignedInUser
{
    public static ClaimsPrincipal WithEmail(string email) =>
        new(
            new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, email),
                    new Claim(ClaimTypes.Name, "Anna"),
                    new Claim(ClaimTypes.Email, email),
                    new Claim("email_verified", "true"),
                ],
                authenticationType: "TestAuth"
            )
        );
}
