using Microsoft.AspNetCore.Http;

namespace Jiper.AspNetCore.Authentication.Fake;

internal static class ReturnUrl
{
    /// <summary>
    /// Where to go after signing in or out: the given address when it stays on this site, the root
    /// of the application otherwise — never another site somebody slipped into the link.
    /// </summary>
    public static string Or(string? url, string fallback) => IsLocal(url) ? url! : fallback;

    public static string? LocalOrNull(string? url) => IsLocal(url) ? url : null;

    public static string Root(HttpContext context) => $"{context.Request.PathBase}/";

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
        && !url.Any(char.IsControl);
}
