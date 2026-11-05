namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Somebody to sign in as. Settable properties, so that a list can be bound from configuration.</summary>
public sealed class FakeUser
{
    /// <summary>
    /// Stable identifier of the user, issued as the name identifier claim. Anything the
    /// application stores about the user hangs off it, so it must not change between runs.
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>The name shown on the sign-in page and issued as the name claim.</summary>
    public string Name { get; set; } = "";

    /// <summary>Optional e-mail, issued as the e-mail claim and shown under the name.</summary>
    public string? Email { get; set; }

    /// <summary>Roles issued as role claims.</summary>
    public IList<string> Roles { get; set; } = [];

    /// <summary>Any further claims, by claim type.</summary>
    public IDictionary<string, string> Claims { get; set; } = new Dictionary<string, string>();
}
