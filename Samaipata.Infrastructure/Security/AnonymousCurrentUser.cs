using Samaipata.Application.Interfaces;

namespace Samaipata.Infrastructure.Security;

/// <summary><see cref="ICurrentUser"/> for contexts without a user, such as design-time tooling.</summary>
public sealed class AnonymousCurrentUser : ICurrentUser
{
    /// <summary>Shared instance; the type is stateless.</summary>
    public static readonly AnonymousCurrentUser Instance = new();

    /// <inheritdoc />
    public string? Email => null;
}
