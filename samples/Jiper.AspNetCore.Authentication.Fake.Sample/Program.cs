using System.Net;
using System.Security.Claims;
using Jiper.AspNetCore.Authentication.Fake;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(FakeAuthenticationDefaults.AuthenticationScheme)
    .AddFakeSignIn(options =>
    {
        // Issue the claims the way Microsoft Entra ID (through Microsoft.Identity.Web) would, so the
        // rest of the application reads the same claims whichever sign-in is plugged in.
        options.OnSigningIn = context =>
        {
            context.Identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", context.User.Id));
            context.Identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/tenantid", "00000000-0000-0000-0000-000000000001"));
            context.Identity.AddClaim(new Claim("preferred_username", context.User.Email ?? context.User.Id));
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapFakeSignIn();
app.MapGet("/", (HttpContext context) => Results.Content(
    $"""
    <h1>Hello, {WebUtility.HtmlEncode(context.User.Identity!.Name)}</h1>
    <ul>{string.Concat(context.User.Claims.Select(claim => $"<li>{WebUtility.HtmlEncode($"{claim.Type}: {claim.Value}")}</li>"))}</ul>
    <p><a href="/admin">Admins only</a> · <a href="{FakeAuthenticationDefaults.Path}">Switch user</a></p>
    """,
    "text/html; charset=utf-8"));
app.MapGet("/admin", () => "Only admins see this.").RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();
