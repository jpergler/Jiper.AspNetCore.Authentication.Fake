using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Configures the fake sign-in.</summary>
public sealed class FakeSignInOptions
{
    /// <summary>
    /// The host environments the fake sign-in may run in; outside them the application refuses to
    /// start. Only <c>Development</c> by default — any other environment has to be listed explicitly.
    /// Compared without regard to case, as <see cref="Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsEnvironment"/> does.
    /// </summary>
    public ISet<string> AllowedEnvironments { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Development" };

    /// <summary>Where the page with the users to pick from is served. Its sign-in and sign-out endpoints live under it.</summary>
    public PathString Path { get; set; } = FakeAuthenticationDefaults.Path;

    /// <summary>
    /// Whether a user can be signed in and out by a plain link — <c>GET {Path}/as/{userId}</c> and
    /// <c>GET {Path}/sign-out</c> — without the page in between: what automated tests and agents
    /// use. On by default. Off, signing in and out goes only through the page's forms.
    /// </summary>
    public bool AllowDirectSignIn { get; set; } = true;

    /// <summary>The claim type the user's name is issued under, and the identity's name claim type.</summary>
    public string NameClaimType { get; set; } = ClaimTypes.Name;

    /// <summary>The claim type the user's roles are issued under, and the identity's role claim type.</summary>
    public string RoleClaimType { get; set; } = ClaimTypes.Role;

    /// <summary>
    /// Called before a user is signed in, to shape the claims the way the real sign-in would issue
    /// them — the claim types of an identity provider, claims looked up in the application's
    /// database. The identity already carries the user's id, name, e-mail, roles and claims.
    /// </summary>
    public Func<FakeSigningInContext, Task>? OnSigningIn { get; set; }

    /// <summary>The texts of the sign-in page.</summary>
    public FakeSignInTexts Texts { get; } = new();
}
