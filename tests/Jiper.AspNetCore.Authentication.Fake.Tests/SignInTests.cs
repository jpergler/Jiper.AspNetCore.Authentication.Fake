using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.AspNetCore.Authentication.Fake.Tests;

public sealed class SignInTests
{
    private static readonly FakeUser Alice = new()
    {
        Id = "alice",
        Name = "Alice Admin",
        Email = "alice@example.test",
        Roles = ["Admin", "Editor"],
        Claims = new Dictionary<string, string> { ["tenant"] = "contoso" },
    };

    private static readonly FakeUser Bob = new() { Id = "bob", Name = "Bob <b>Bold</b>" };

    [Fact]
    public async Task A_protected_page_sends_an_anonymous_visitor_to_the_sign_in_page()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var response = await browser.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/_fake-sign-in?ReturnUrl=%2Fme", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task The_page_lists_the_users_with_their_names_encoded()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var html = await browser.GetStringAsync("/_fake-sign-in");

        Assert.Contains("Alice Admin", html, StringComparison.Ordinal);
        Assert.Contains("alice@example.test", html, StringComparison.Ordinal);
        Assert.Contains("Bob &lt;b&gt;Bold&lt;/b&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>Bold</b>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Picking_a_user_on_the_page_signs_them_in_and_returns_to_where_they_came_from()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var response = await browser.SignInThroughPageAsync("alice", "/_fake-sign-in?ReturnUrl=%2Fme");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/me", response.Headers.Location!.OriginalString);
        Assert.Equal("Alice Admin", await browser.GetStringAsync("/me"));
    }

    [Fact]
    public async Task The_signed_in_user_carries_the_id_email_roles_and_claims_of_the_fake_user()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        await browser.SignInThroughPageAsync("alice");
        var claims = await browser.GetStringAsync("/claims");

        Assert.Contains($"{ClaimTypes.NameIdentifier}=alice", claims, StringComparison.Ordinal);
        Assert.Contains($"{ClaimTypes.Email}=alice@example.test", claims, StringComparison.Ordinal);
        Assert.Contains($"{ClaimTypes.Role}=Admin", claims, StringComparison.Ordinal);
        Assert.Contains($"{ClaimTypes.Role}=Editor", claims, StringComparison.Ordinal);
        Assert.Contains("tenant=contoso", claims, StringComparison.Ordinal);
        Assert.Equal("True", await browser.GetStringAsync("/is-admin"));
    }

    [Fact]
    public async Task The_signing_in_hook_shapes_the_claims_with_the_application_s_services()
    {
        await using var app = await StartAsync(
            options => options.OnSigningIn = context =>
            {
                var tenant = context.HttpContext.RequestServices.GetRequiredService<TenantDirectory>();
                context.Identity.AddClaim(new Claim("oid", context.User.Id));
                context.Identity.AddClaim(new Claim("tid", tenant.TenantOf(context.User)));
                context.Identity.RemoveClaim(context.Identity.FindFirst(ClaimTypes.Email));
                return Task.CompletedTask;
            },
            services => services.AddScoped<TenantDirectory>());
        using var browser = new Browser(app);

        await browser.GetAsync("/_fake-sign-in/as/alice");
        var claims = await browser.GetStringAsync("/claims");

        Assert.Contains("oid=alice", claims, StringComparison.Ordinal);
        Assert.Contains("tid=tenant-of-alice", claims, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaimTypes.Email, claims, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sign_in_without_the_page_s_antiforgery_token_is_refused()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var response = await browser.PostAsync("/_fake-sign-in/sign-in", new Dictionary<string, string> { ["userId"] = "alice" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Signing_in_as_somebody_who_is_not_among_the_users_is_refused()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        Assert.Equal(HttpStatusCode.BadRequest, (await browser.SignInThroughPageAsync("mallory")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/_fake-sign-in/as/mallory")).StatusCode);
    }

    [Fact]
    public async Task A_direct_link_signs_a_user_in_without_the_page()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var response = await browser.GetAsync("/_fake-sign-in/as/alice?ReturnUrl=%2Fme");

        Assert.Equal("/me", response.Headers.Location!.OriginalString);
        Assert.Equal("Alice Admin", await browser.GetStringAsync("/me"));
    }

    [Fact]
    public async Task Direct_links_are_not_there_when_turned_off()
    {
        await using var app = await StartAsync(options => options.AllowDirectSignIn = false);
        using var browser = new Browser(app);

        var response = await browser.GetAsync("/_fake-sign-in/as/alice");

        // nothing answers there, so the fallback policy sends the anonymous visitor to sign in
        Assert.StartsWith("/_fake-sign-in?ReturnUrl=", response.Headers.Location!.PathAndQuery, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/me")).StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    public async Task A_return_address_on_another_site_is_replaced_by_the_application_root(string returnUrl)
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        var response = await browser.GetAsync($"/_fake-sign-in/as/alice?ReturnUrl={Uri.EscapeDataString(returnUrl)}");

        Assert.Equal("/", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Signing_out_on_the_page_ends_the_session()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);
        await browser.SignInThroughPageAsync("alice");

        var html = await browser.GetStringAsync("/_fake-sign-in");
        Assert.Contains("Alice Admin</strong>", html, StringComparison.Ordinal);
        var response = await browser.PostAsync("/_fake-sign-in/sign-out", new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Browser.AntiforgeryToken(html),
        });

        Assert.Equal("/_fake-sign-in?signedOut=true", response.Headers.Location!.OriginalString);
        Assert.Contains("You have been signed out.", await browser.GetStringAsync(response.Headers.Location.OriginalString), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task A_direct_link_signs_out_too()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);
        await browser.GetAsync("/_fake-sign-in/as/alice");

        await browser.GetAsync("/_fake-sign-in/sign-out");

        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task A_user_without_the_role_a_page_needs_is_sent_to_the_access_denied_page()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);
        await browser.GetAsync("/_fake-sign-in/as/bob");

        var response = await browser.GetAsync("/admin");

        Assert.Equal("/_fake-sign-in/access-denied", response.Headers.Location!.AbsolutePath);
        Assert.Contains("not allowed to see that page", await browser.GetStringAsync(response.Headers.Location.PathAndQuery), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_pages_stay_reachable_behind_a_fallback_policy_that_requires_a_signed_in_user()
    {
        await using var app = await StartAsync();
        using var browser = new Browser(app);

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/_fake-sign-in")).StatusCode);
    }

    [Fact]
    public async Task Mapping_the_endpoints_without_adding_the_sign_in_is_refused()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => TestApp.StartAsync(
            services: services => services.AddAuthentication(),
            app: app => app.MapFakeSignIn()));
    }

    private static Task<WebApplication> StartAsync(Action<FakeSignInOptions>? configure = null, Action<IServiceCollection>? moreServices = null) =>
        TestApp.StartAsync(
            services: services =>
            {
                moreServices?.Invoke(services);
                services.AddAuthentication(FakeAuthenticationDefaults.AuthenticationScheme).AddFakeSignIn(configure);
                services.AddAuthorizationBuilder()
                    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
                services.AddFakeUsers(Alice, Bob);
            },
            app: app =>
            {
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapFakeSignIn();
                app.MapGet("/me", (HttpContext context) => context.User.Identity!.Name);
                app.MapGet("/claims", (HttpContext context) => string.Join("\n", context.User.Claims.Select(claim => $"{claim.Type}={claim.Value}")));
                app.MapGet("/is-admin", (HttpContext context) => context.User.IsInRole("Admin").ToString());
                app.MapGet("/admin", () => "admin").RequireAuthorization(policy => policy.RequireRole("Admin"));
            });

    private sealed class TenantDirectory
    {
        private readonly string prefix = "tenant-of-";

        public string TenantOf(FakeUser user) => prefix + user.Id;
    }
}
