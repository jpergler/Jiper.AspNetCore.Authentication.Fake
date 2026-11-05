using Microsoft.Extensions.Configuration;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>
/// The default source: the <c>FakeAuthentication:Users</c> section of the configuration, read anew
/// each time, so an edited appsettings file applies without a restart.
/// </summary>
internal sealed class ConfigurationFakeUserSource(IConfiguration configuration) : IFakeUserSource
{
    public const string UsersSection = $"{FakeAuthenticationDefaults.ConfigurationSection}:Users";

    public ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = configuration.GetSection(UsersSection).Get<FakeUser[]>() ?? [];
        return ValueTask.FromResult(FakeUsers.Validated(users, $"the '{UsersSection}' configuration section"));
    }
}
