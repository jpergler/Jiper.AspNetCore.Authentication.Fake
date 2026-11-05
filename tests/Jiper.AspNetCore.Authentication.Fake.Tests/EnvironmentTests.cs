using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jiper.AspNetCore.Authentication.Fake.Tests;

public class EnvironmentTests
{
    [Fact]
    public async Task Starts_in_development_by_default()
    {
        await using var app = await TestApp.StartAsync("Development", services => services.AddAuthentication().AddFakeSignIn());
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Testing")]
    public async Task Refuses_to_start_in_any_other_environment_by_default(string environment)
    {
        var failure = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            TestApp.StartAsync(environment, services => services.AddAuthentication().AddFakeSignIn()));

        Assert.Contains($"'{environment}'", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Starts_in_an_environment_allowed_explicitly_whatever_its_case()
    {
        await using var app = await TestApp.StartAsync("TESTING", services => services.AddAuthentication()
            .AddFakeSignIn(options => options.AllowedEnvironments.Add("Testing")));
    }

    [Fact]
    public async Task Production_stays_refused_even_with_other_environments_allowed()
    {
        await Assert.ThrowsAsync<OptionsValidationException>(() =>
            TestApp.StartAsync("Production", services => services.AddAuthentication()
                .AddFakeSignIn(options => options.AllowedEnvironments.Add("Testing"))));
    }

    [Fact]
    public async Task Refuses_the_root_as_its_path()
    {
        await Assert.ThrowsAsync<OptionsValidationException>(() =>
            TestApp.StartAsync("Development", services => services.AddAuthentication()
                .AddFakeSignIn(options => options.Path = "/")));
    }
}
