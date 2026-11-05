namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>
/// Where the users to sign in as come from. Asked every time the page is shown and every time
/// somebody signs in, so a change shows without a restart. Resolved per request, so an
/// implementation may depend on scoped services such as a database context.
/// </summary>
public interface IFakeUserSource
{
    /// <summary>The users to offer, in the order they are shown.</summary>
    ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken);
}
