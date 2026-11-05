using Jiper.AspNetCore.Authentication.Fake;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(FakeAuthenticationDefaults.AuthenticationScheme).AddFakeSignIn();
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapFakeSignIn();
app.MapGet("/", (HttpContext context) => Results.Content(
    $"""
    <h1>Hello, {System.Net.WebUtility.HtmlEncode(context.User.Identity!.Name)}</h1>
    <ul>{string.Concat(context.User.Claims.Select(claim => $"<li>{System.Net.WebUtility.HtmlEncode($"{claim.Type}: {claim.Value}")}</li>"))}</ul>
    <a href="{FakeAuthenticationDefaults.Path}">Switch user</a>
    """,
    "text/html; charset=utf-8"));

app.Run();
