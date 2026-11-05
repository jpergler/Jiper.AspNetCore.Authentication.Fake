using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.AspNetCore.Authentication.Fake.Tests;

/// <summary>A minimal application on the test server, in the environment and with the configuration a test needs.</summary>
internal static class TestApp
{
    public static async Task<WebApplication> StartAsync(
        string environment = "Development",
        Action<IServiceCollection>? services = null,
        Action<WebApplication>? app = null,
        IDictionary<string, string?>? configuration = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        if (configuration is not null)
        {
            builder.Configuration.AddInMemoryCollection(configuration);
        }

        services?.Invoke(builder.Services);

        var built = builder.Build();
        app?.Invoke(built);
        await built.StartAsync(TestContext.Current.CancellationToken);
        return built;
    }
}
