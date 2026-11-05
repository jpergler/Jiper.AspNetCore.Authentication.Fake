namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>A fixed list of users given in code.</summary>
internal sealed class StaticFakeUserSource(IReadOnlyList<FakeUser> users) : IFakeUserSource
{
    private readonly IReadOnlyList<FakeUser> users = FakeUsers.Validated(users, "the users given in code");

    public ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(users);
}
