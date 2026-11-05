namespace Jiper.AspNetCore.Authentication.Fake;

internal static class FakeUsers
{
    /// <summary>
    /// The users as given, refusing a list nobody could sign in from reliably: a user without an
    /// id or a name, or two users sharing an id, would sign in as somebody else.
    /// </summary>
    public static IReadOnlyList<FakeUser> Validated(IReadOnlyList<FakeUser> users, string source)
    {
        if (users.FirstOrDefault(user => string.IsNullOrWhiteSpace(user.Id) || string.IsNullOrWhiteSpace(user.Name)) is { } incomplete)
        {
            throw new InvalidOperationException(
                $"A fake user in {source} has no {(string.IsNullOrWhiteSpace(incomplete.Id) ? nameof(FakeUser.Id) : nameof(FakeUser.Name))}; every user needs an Id and a Name.");
        }

        if (users.GroupBy(user => user.Id, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
        {
            throw new InvalidOperationException($"More than one fake user in {source} has the Id '{duplicate.Key}'.");
        }

        return users;
    }

    public static async ValueTask<FakeUser?> FindAsync(this IFakeUserSource source, string id, CancellationToken cancellationToken) =>
        (await source.GetUsersAsync(cancellationToken).ConfigureAwait(false)).FirstOrDefault(user => user.Id == id);
}
