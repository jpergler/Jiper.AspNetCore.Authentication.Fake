using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>
/// Keeps the fake sign-in out of every environment it was not allowed in. Validated on start, so a
/// misconfigured host fails right away instead of letting anybody in.
/// </summary>
internal sealed class FakeSignInOptionsValidator(IHostEnvironment environment) : IValidateOptions<FakeSignInOptions>
{
    public ValidateOptionsResult Validate(string? name, FakeSignInOptions options)
    {
        if (!options.AllowedEnvironments.Contains(environment.EnvironmentName))
        {
            return ValidateOptionsResult.Fail(
                $"The fake sign-in is registered in the '{environment.EnvironmentName}' environment, which is not among "
                + $"its allowed environments ({string.Join(", ", options.AllowedEnvironments)}). Do not register it "
                + $"there, or allow that environment explicitly in {nameof(FakeSignInOptions)}.{nameof(FakeSignInOptions.AllowedEnvironments)}.");
        }

        if (!options.Path.HasValue || options.Path.Value == "/")
        {
            return ValidateOptionsResult.Fail($"{nameof(FakeSignInOptions)}.{nameof(FakeSignInOptions.Path)} has to be a path of its own, not the root.");
        }

        return ValidateOptionsResult.Success;
    }
}
