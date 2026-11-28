using System.Text;

namespace Samaipata.API.Security;

/// <summary>
/// Validates the JWT signing key at startup. Outside Development and Testing the key must be
/// at least 32 bytes and must not be a known development key or a template placeholder.
/// </summary>
public static class JwtKeyValidator
{
    /// <summary>Minimum key size in bytes for HMAC-SHA256 (256 bits).</summary>
    public const int MinimumKeyBytes = 32;

    // Markers of keys committed to this repository or copied from templates.
    private static readonly string[] WeakKeyMarkers =
    [
        "dev-secret",
        "development-only",
        "change-in-production",
        "e2e-test-secret",
        "changeme",
        "change-me",
        "change_me",
        "placeholder",
        "your-secret",
        "your_secret",
        "your-key",
        "example",
        "openssl",
        "<",
        ">",
    ];

    /// <summary>
    /// Returns an error message when the key is unacceptable for the environment, or null when it is valid.
    /// The message never contains the key itself.
    /// </summary>
    /// <param name="key">The configured <c>Jwt:Key</c> value.</param>
    /// <param name="environmentName">The host environment name.</param>
    public static string? Validate(string? key, string environmentName)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "Jwt:Key is not configured. Set the JWT_SECRET_KEY / Jwt__Key environment variable.";

        if (IsLocalEnvironment(environmentName))
            return null;

        if (Encoding.UTF8.GetByteCount(key) < MinimumKeyBytes)
            return $"Jwt:Key must be at least {MinimumKeyBytes} bytes in '{environmentName}'. Generate one with: openssl rand -base64 64";

        var lowered = key.ToLowerInvariant();
        if (key.Any(char.IsWhiteSpace) || WeakKeyMarkers.Any(lowered.Contains))
            return $"Jwt:Key looks like a development key or a template placeholder, which is not allowed in '{environmentName}'. Generate one with: openssl rand -base64 64";

        return null;
    }

    /// <summary>
    /// Throws when <see cref="Validate"/> reports an error; otherwise returns the key.
    /// </summary>
    /// <param name="key">The configured <c>Jwt:Key</c> value.</param>
    /// <param name="environmentName">The host environment name.</param>
    /// <exception cref="InvalidOperationException">The key is missing or weak for this environment.</exception>
    public static string EnsureValid(string? key, string environmentName)
    {
        var error = Validate(key, environmentName);
        if (error is not null)
            throw new InvalidOperationException(error);
        return key!;
    }

    private static bool IsLocalEnvironment(string environmentName) =>
        string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase);
}
