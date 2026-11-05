namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Default values used by the fake sign-in.</summary>
public static class FakeAuthenticationDefaults
{
    /// <summary>The name of the authentication scheme the fake sign-in registers.</summary>
    public const string AuthenticationScheme = "Fake";

    /// <summary>The display name of the scheme.</summary>
    public const string DisplayName = "Fake sign-in";

    /// <summary>Where the page with the users to pick from is served.</summary>
    public const string Path = "/_fake-sign-in";

    /// <summary>The name of the cookie that keeps the signed-in user.</summary>
    public const string CookieName = ".Jiper.FakeSignIn";

    /// <summary>The configuration section the default user source reads.</summary>
    public const string ConfigurationSection = "FakeAuthentication";
}
