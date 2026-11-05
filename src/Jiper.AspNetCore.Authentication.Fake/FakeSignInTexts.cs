namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>The texts of the sign-in page, to be replaced in an application in another language.</summary>
public sealed class FakeSignInTexts
{
    /// <summary>The title of the page.</summary>
    public string Title { get; set; } = "Fake sign-in";

    /// <summary>The line under the title.</summary>
    public string Prompt { get; set; } = "Choose who to use the application as.";

    /// <summary>The warning that nobody is really authenticated here.</summary>
    public string Warning { get; set; } = "This sign-in is for development and testing only — the users are made up and nobody verifies them.";

    /// <summary>Shown after signing out.</summary>
    public string SignedOut { get; set; } = "You have been signed out.";

    /// <summary>Shown when the signed-in user may not see the page they came from.</summary>
    public string AccessDenied { get; set; } = "You are signed in, but not allowed to see that page. Sign in as somebody else.";

    /// <summary>Introduces the user who is signed in now.</summary>
    public string SignedInAs { get; set; } = "Signed in as";

    /// <summary>The sign-out button.</summary>
    public string SignOut { get; set; } = "Sign out";

    /// <summary>Shown when there is nobody to sign in as.</summary>
    public string NoUsers { get; set; } = "There are no users to sign in as. Add some to the configuration.";
}
