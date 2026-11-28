using System.Security.Claims;
using Samaipata.Application.Interfaces;

namespace Samaipata.API.Security;

/// <summary>
/// <see cref="ICurrentUser"/> backed by the ambient <see cref="HttpContext"/>. Safe as a singleton:
/// <see cref="IHttpContextAccessor"/> resolves the context per async flow, and outside a request
/// (background workers) the email is <c>null</c>.
/// </summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public string? Email => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value;
}
