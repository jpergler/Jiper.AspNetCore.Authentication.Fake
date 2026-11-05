using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.AspNetCore.Authentication.Fake.Tests;

public class UserSourceTests
{
    private static async Task<IReadOnlyList<FakeUser>> UsersOf(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IFakeUserSource>().GetUsersAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Reads_the_users_from_the_configuration_by_default()
    {
        await using var app = await TestApp.StartAsync(
            services: services => services.AddAuthentication().AddFakeSignIn(),
            configuration: new Dictionary<string, string?>
            {
                ["FakeAuthentication:Users:0:Id"] = "alice",
                ["FakeAuthentication:Users:0:Name"] = "Alice Admin",
                ["FakeAuthentication:Users:0:Email"] = "alice@example.test",
                ["FakeAuthentication:Users:0:Roles:0"] = "Admin",
                ["FakeAuthentication:Users:0:Claims:tenant"] = "acme",
                ["FakeAuthentication:Users:1:Id"] = "bob",
                ["FakeAuthentication:Users:1:Name"] = "Bob Builder",
            });

        var users = await UsersOf(app);

        Assert.Equal(["alice", "bob"], users.Select(user => user.Id));
        Assert.Equal("alice@example.test", users[0].Email);
        Assert.Equal(["Admin"], users[0].Roles);
        Assert.Equal("acme", users[0].Claims["tenant"]);
    }

    [Fact]
    public async Task Sees_a_change_of_the_configuration_without_a_restart()
    {
        await using var app = await TestApp.StartAsync(services: services => services.AddAuthentication().AddFakeSignIn());
        Assert.Empty(await UsersOf(app));

        app.Configuration["FakeAuthentication:Users:0:Id"] = "carol";
        app.Configuration["FakeAuthentication:Users:0:Name"] = "Carol";

        Assert.Equal("carol", Assert.Single(await UsersOf(app)).Id);
    }

    [Fact]
    public async Task Refuses_a_configured_user_without_a_name()
    {
        await using var app = await TestApp.StartAsync(
            services: services => services.AddAuthentication().AddFakeSignIn(),
            configuration: new Dictionary<string, string?> { ["FakeAuthentication:Users:0:Id"] = "nameless" });

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => UsersOf(app));
        Assert.Contains("Name", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_two_users_with_the_same_id()
    {
        var failure = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFakeUsers(
            new FakeUser { Id = "same", Name = "One" },
            new FakeUser { Id = "same", Name = "Two" }));
        Assert.Contains("'same'", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Takes_users_given_in_code_instead_of_the_configuration()
    {
        await using var app = await TestApp.StartAsync(services: services =>
        {
            services.AddAuthentication().AddFakeSignIn();
            services.AddFakeUsers(new FakeUser { Id = "dave", Name = "Dave" });
        });

        Assert.Equal("dave", Assert.Single(await UsersOf(app)).Id);
    }

    [Fact]
    public async Task Takes_users_from_a_scoped_source_with_its_own_dependencies()
    {
        await using var app = await TestApp.StartAsync(services: services =>
        {
            services.AddAuthentication().AddFakeSignIn();
            services.AddScoped<FakeDatabase>();
            services.AddFakeUserSource<DatabaseUserSource>();
        });

        Assert.Equal("erin", Assert.Single(await UsersOf(app)).Id);
    }

    [Fact]
    public async Task Takes_users_from_a_delegate()
    {
        await using var app = await TestApp.StartAsync(services: services =>
        {
            services.AddAuthentication().AddFakeSignIn();
            services.AddFakeUserSource(async (_, cancellationToken) =>
            {
                await Task.Delay(1, cancellationToken);
                return [new FakeUser { Id = "frank", Name = "Frank" }];
            });
        });

        Assert.Equal("frank", Assert.Single(await UsersOf(app)).Id);
    }

    private sealed class FakeDatabase
    {
        public FakeUser[] Users { get; } = [new FakeUser { Id = "erin", Name = "Erin" }];
    }

    private sealed class DatabaseUserSource(FakeDatabase database) : IFakeUserSource
    {
        public ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<FakeUser>>(database.Users);
    }
}
