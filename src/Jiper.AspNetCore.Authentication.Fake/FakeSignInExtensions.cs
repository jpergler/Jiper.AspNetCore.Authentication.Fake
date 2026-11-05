using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>Registers the fake sign-in.</summary>
public static class FakeSignInExtensions
{
    /// <summary>
    /// Adds the fake sign-in. The application refuses to start in an environment the options do
    /// not allow (only <c>Development</c> by default).
    /// </summary>
    public static AuthenticationBuilder AddFakeSignIn(this AuthenticationBuilder builder, Action<FakeSignInOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<FakeSignInOptions>()
            .Configure(options => configure?.Invoke(options))
            .ValidateOnStart();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FakeSignInOptions>, FakeSignInOptionsValidator>());

        return builder;
    }
}
