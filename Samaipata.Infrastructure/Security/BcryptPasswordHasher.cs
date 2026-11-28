using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Security;

/// <summary>BCrypt implementation of <see cref="IPasswordHasher"/> (work factor 12).</summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    /// <inheritdoc />
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);

    /// <inheritdoc />
    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}
