using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>
/// What <see cref="FakeSignInOptions.OnSigningIn"/> gets: the user being signed in and the identity
/// about to be issued for them, to add, change or remove claims on.
/// </summary>
public sealed class FakeSigningInContext(HttpContext httpContext, FakeUser user, ClaimsIdentity identity)
{
    /// <summary>The request signing the user in; its <see cref="HttpContext.RequestServices"/> reach the application's services.</summary>
    public HttpContext HttpContext { get; } = httpContext;

    /// <summary>The fake user being signed in.</summary>
    public FakeUser User { get; } = user;

    /// <summary>The identity that will be issued, already carrying the claims of <see cref="User"/>.</summary>
    public ClaimsIdentity Identity { get; } = identity;
}
