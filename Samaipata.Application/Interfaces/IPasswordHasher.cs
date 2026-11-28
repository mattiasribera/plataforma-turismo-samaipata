namespace Samaipata.Application.Interfaces;

/// <summary>Port for hashing and verifying user passwords.</summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plain-text password for storage.</summary>
    /// <param name="password">The plain-text password.</param>
    /// <returns>The password hash.</returns>
    string Hash(string password);

    /// <summary>Verifies a plain-text password against a stored hash.</summary>
    /// <param name="password">The plain-text password.</param>
    /// <param name="passwordHash">The stored hash.</param>
    /// <returns><c>true</c> when the password matches the hash.</returns>
    /// <exception cref="Exception">Thrown when the stored hash is malformed.</exception>
    bool Verify(string password, string passwordHash);
}
