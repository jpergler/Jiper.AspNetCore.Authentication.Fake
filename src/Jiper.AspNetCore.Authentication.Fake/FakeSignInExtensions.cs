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
    /// not allow (only <c>Development</c> by default). The users come from the
    /// <c>FakeAuthentication:Users</c> configuration section unless another source is registered
    /// (<see cref="AddFakeUserSource{TSource}"/>, <see cref="AddFakeUsers"/>).
    /// </summary>
    public static AuthenticationBuilder AddFakeSignIn(this AuthenticationBuilder builder, Action<FakeSignInOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddOptions<FakeSignInOptions>()
            .Configure(options => configure?.Invoke(options))
            .ValidateOnStart();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<FakeSignInOptions>, FakeSignInOptionsValidator>());
        builder.Services.TryAddScoped<IFakeUserSource, ConfigurationFakeUserSource>();

        return builder;
    }

    /// <summary>
    /// Takes the users from <typeparamref name="TSource"/> instead of the configuration. Registered
    /// as scoped, so it may depend on a database context or any other scoped service.
    /// </summary>
    public static IServiceCollection AddFakeUserSource<TSource>(this IServiceCollection services)
        where TSource : class, IFakeUserSource
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.Replace(ServiceDescriptor.Scoped<IFakeUserSource, TSource>());
    }

    /// <summary>Takes the users from a delegate instead of the configuration; it gets the request's services.</summary>
    public static IServiceCollection AddFakeUserSource(
        this IServiceCollection services, Func<IServiceProvider, CancellationToken, ValueTask<IReadOnlyList<FakeUser>>> getUsers)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(getUsers);
        return services.Replace(ServiceDescriptor.Scoped<IFakeUserSource>(provider => new DelegateFakeUserSource(provider, getUsers)));
    }

    /// <summary>Takes a fixed list of users given in code instead of the configuration.</summary>
    public static IServiceCollection AddFakeUsers(this IServiceCollection services, params FakeUser[] users)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(users);
        return services.Replace(ServiceDescriptor.Singleton<IFakeUserSource>(new StaticFakeUserSource([.. users])));
    }
}
