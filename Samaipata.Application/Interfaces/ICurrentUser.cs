namespace Samaipata.Application.Interfaces;

/// <summary>Port exposing the identity of the user behind the current operation.</summary>
public interface ICurrentUser
{
    /// <summary>The current user's email, or <c>null</c> when there is no authenticated user
    /// (anonymous requests, background work, design-time tooling).</summary>
    string? Email { get; }
}
