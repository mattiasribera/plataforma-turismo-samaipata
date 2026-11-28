namespace Samaipata.API.Security;

/// <summary>
/// Decides whether the local development authentication bypass may run.
/// The bypass grants SuperAdmin to anonymous requests, so it is opt-in:
/// it requires BOTH the Development environment AND <c>DEV_AUTH_BYPASS=true</c>.
/// </summary>
public static class DevAuthBypass
{
    /// <summary>Name of the environment variable / configuration key that opts into the bypass.</summary>
    public const string FlagName = "DEV_AUTH_BYPASS";

    private const string DevelopmentEnvironment = "Development";

    /// <summary>
    /// Returns true only when the environment is Development and the flag is exactly "true" (case-insensitive).
    /// </summary>
    /// <param name="environmentName">The host environment name.</param>
    /// <param name="flag">The raw <c>DEV_AUTH_BYPASS</c> value, or null when unset.</param>
    public static bool IsEnabled(string environmentName, string? flag) =>
        IsDevelopment(environmentName) && IsFlagSet(flag);

    /// <summary>
    /// Fails startup when the bypass flag is set outside Development, so a misconfigured
    /// deployment never silently runs with the flag present.
    /// </summary>
    /// <param name="environmentName">The host environment name.</param>
    /// <param name="flag">The raw <c>DEV_AUTH_BYPASS</c> value, or null when unset.</param>
    /// <exception cref="InvalidOperationException">The flag is set and the environment is not Development.</exception>
    public static void EnsureAllowed(string environmentName, string? flag)
    {
        if (IsFlagSet(flag) && !IsDevelopment(environmentName))
        {
            throw new InvalidOperationException(
                $"{FlagName}=true is only allowed in the Development environment (current: '{environmentName}'). " +
                $"Remove {FlagName} from this deployment.");
        }
    }

    private static bool IsDevelopment(string environmentName) =>
        string.Equals(environmentName, DevelopmentEnvironment, StringComparison.OrdinalIgnoreCase);

    private static bool IsFlagSet(string? flag) =>
        string.Equals(flag?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
}
