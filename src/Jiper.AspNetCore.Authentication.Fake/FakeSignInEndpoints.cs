using System.Security.Claims;
using Jiper.AspNetCore.Authentication.Fake.Internal;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Maps the sign-in page and its endpoints.</summary>
public static class FakeSignInEndpoints
{
    internal const string ReturnUrlParameter = "ReturnUrl";
    internal const string AccessDeniedPath = "/access-denied";
    private const string SignInPath = "/sign-in";
    private const string SignOutPath = "/sign-out";
    internal const string UserIdField = "userId";
    private const string SignedOutParameter = "signedOut";

    /// <summary>
    /// Maps the sign-in page at <see cref="FakeSignInOptions.Path"/> and, under it, signing in and
    /// out (and the direct links, when <see cref="FakeSignInOptions.AllowDirectSignIn"/> is on). All
    /// of them allow anonymous access, so a fallback authorization policy does not lock them away.
    /// </summary>
    public static IEndpointConventionBuilder MapFakeSignIn(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (endpoints.ServiceProvider.GetService<FakeSignInMarker>() is null)
        {
            throw new InvalidOperationException(
                $"Add the fake sign-in to the services ({nameof(FakeSignInExtensions.AddFakeSignIn)}) before mapping its endpoints.");
        }

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<FakeSignInOptions>>().Value;
        var group = endpoints.MapGroup(options.Path).AllowAnonymous().ExcludeFromDescription();

        group.MapGet("", ShowPageAsync);
        group.MapGet(AccessDeniedPath, ShowAccessDeniedAsync);
        group.MapPost(SignInPath, SignInAsync);
        group.MapPost(SignOutPath, SignOutAsync);
        if (options.AllowDirectSignIn)
        {
            group.MapGet("/as/{userId}", SignInDirectlyAsync);
            group.MapGet(SignOutPath, SignOutDirectlyAsync);
        }

        return group;
    }

    private static Task<IResult> ShowPageAsync(HttpContext context, IFakeUserSource users, IAntiforgery antiforgery, IOptions<FakeSignInOptions> options) =>
        RenderAsync(context, users, antiforgery, options.Value,
            context.Request.Query.ContainsKey(SignedOutParameter) ? options.Value.Texts.SignedOut : null);

    private static Task<IResult> ShowAccessDeniedAsync(HttpContext context, IFakeUserSource users, IAntiforgery antiforgery, IOptions<FakeSignInOptions> options) =>
        RenderAsync(context, users, antiforgery, options.Value, options.Value.Texts.AccessDenied);

    private static async Task<IResult> RenderAsync(
        HttpContext context, IFakeUserSource users, IAntiforgery antiforgery, FakeSignInOptions options, string? message)
    {
        var signedIn = await context.AuthenticateAsync(FakeAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
        var html = await FakeSignInPageRenderer.RenderAsync(context, new Dictionary<string, object?>
        {
            [nameof(FakeSignInPage.Texts)] = options.Texts,
            [nameof(FakeSignInPage.Users)] = await users.GetUsersAsync(context.RequestAborted).ConfigureAwait(false),
            [nameof(FakeSignInPage.BasePath)] = BasePath(context, options),
            [nameof(FakeSignInPage.Antiforgery)] = antiforgery.GetAndStoreTokens(context),
            [nameof(FakeSignInPage.ReturnUrl)] = ReturnUrl.LocalOrNull(context.Request.Query[ReturnUrlParameter]),
            [nameof(FakeSignInPage.SignedInAs)] = signedIn.Succeeded ? signedIn.Principal.Identity?.Name : null,
            [nameof(FakeSignInPage.Message)] = message,
        }).ConfigureAwait(false);
        return Results.Content(html, "text/html; charset=utf-8");
    }

    private static async Task<IResult> SignInAsync(HttpContext context, IFakeUserSource users, IAntiforgery antiforgery, IOptions<FakeSignInOptions> options)
    {
        if (await ReadValidFormAsync(context, antiforgery).ConfigureAwait(false) is not { } form)
        {
            return InvalidForm();
        }

        return await users.FindAsync(form[UserIdField].ToString(), context.RequestAborted).ConfigureAwait(false) is { } user
            ? await SignInAsAsync(context, user, options.Value, form[ReturnUrlParameter]).ConfigureAwait(false)
            : Results.Text("There is no such user to sign in as.", statusCode: StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> SignInDirectlyAsync(
        HttpContext context, string userId, IFakeUserSource users, IOptions<FakeSignInOptions> options)
    {
        return await users.FindAsync(userId, context.RequestAborted).ConfigureAwait(false) is { } user
            ? await SignInAsAsync(context, user, options.Value, context.Request.Query[ReturnUrlParameter]).ConfigureAwait(false)
            : Results.Text("There is no such user to sign in as.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> SignOutAsync(HttpContext context, IAntiforgery antiforgery, IOptions<FakeSignInOptions> options)
    {
        if (await ReadValidFormAsync(context, antiforgery).ConfigureAwait(false) is not { } form)
        {
            return InvalidForm();
        }

        return await SignOutAndRedirectAsync(context, options.Value, form[ReturnUrlParameter]).ConfigureAwait(false);
    }

    private static Task<IResult> SignOutDirectlyAsync(HttpContext context, IOptions<FakeSignInOptions> options) =>
        SignOutAndRedirectAsync(context, options.Value, context.Request.Query[ReturnUrlParameter]);

    private static async Task<IResult> SignInAsAsync(HttpContext context, FakeUser user, FakeSignInOptions options, string? returnUrl)
    {
        var principal = FakePrincipal.For(user, options);
        if (options.OnSigningIn is { } onSigningIn)
        {
            await onSigningIn(new FakeSigningInContext(context, user, (ClaimsIdentity)principal.Identity!)).ConfigureAwait(false);
        }

        await context.SignInAsync(FakeAuthenticationDefaults.AuthenticationScheme, principal).ConfigureAwait(false);
        return Results.Redirect(ReturnUrl.Or(returnUrl, ReturnUrl.Root(context)));
    }

    private static async Task<IResult> SignOutAndRedirectAsync(HttpContext context, FakeSignInOptions options, string? returnUrl)
    {
        await context.SignOutAsync(FakeAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);
        return Results.Redirect(ReturnUrl.Or(returnUrl, $"{BasePath(context, options)}?{SignedOutParameter}=true"));
    }

    private static async Task<IFormCollection?> ReadValidFormAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (!context.Request.HasFormContentType)
        {
            return null;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context).ConfigureAwait(false);
        }
        catch (AntiforgeryValidationException)
        {
            return null;
        }

        return await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
    }

    private static IResult InvalidForm() =>
        Results.Text("The form has expired or did not come from the sign-in page. Open the page again.", statusCode: StatusCodes.Status400BadRequest);

    private static string BasePath(HttpContext context, FakeSignInOptions options) => context.Request.PathBase.Add(options.Path).ToString();

    internal static string SignInAction(string basePath) => basePath + SignInPath;

    internal static string SignOutAction(string basePath) => basePath + SignOutPath;
}
