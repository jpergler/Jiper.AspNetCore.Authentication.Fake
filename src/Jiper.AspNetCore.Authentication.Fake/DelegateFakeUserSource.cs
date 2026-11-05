namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Users from a delegate, for a source not worth a class of its own.</summary>
internal sealed class DelegateFakeUserSource(
    IServiceProvider services,
    Func<IServiceProvider, CancellationToken, ValueTask<IReadOnlyList<FakeUser>>> getUsers) : IFakeUserSource
{
    public async ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken) =>
        FakeUsers.Validated(await getUsers(services, cancellationToken).ConfigureAwait(false), "the user source delegate");
}
