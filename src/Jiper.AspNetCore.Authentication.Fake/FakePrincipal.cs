using System.Security.Claims;

namespace Jiper.AspNetCore.Authentication.Fake;

internal static class FakePrincipal
{
    public static ClaimsPrincipal For(FakeUser user, FakeSignInOptions options)
    {
        var identity = new ClaimsIdentity(FakeAuthenticationDefaults.AuthenticationScheme, options.NameClaimType, options.RoleClaimType);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id));
        identity.AddClaim(new Claim(options.NameClaimType, user.Name));
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            identity.AddClaim(new Claim(ClaimTypes.Email, user.Email));
        }

        foreach (var role in user.Roles)
        {
            identity.AddClaim(new Claim(options.RoleClaimType, role));
        }

        foreach (var (type, value) in user.Claims)
        {
            identity.AddClaim(new Claim(type, value));
        }

        return new ClaimsPrincipal(identity);
    }
}
