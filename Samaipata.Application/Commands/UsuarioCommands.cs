using MediatR;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;

namespace Samaipata.Application.Commands;

/// <summary>Lists every (not deleted) user for the SuperAdmin panel.</summary>
public record GetUsuariosQuery : IRequest<List<UsuarioListDto>>;

/// <summary>Returns one user by id, or null when it does not exist.</summary>
public record GetUsuarioByIdQuery(Guid Id) : IRequest<UsuarioListDto?>;

/// <summary>
/// Creates an active user with a hashed password. Returns null when the email is already taken.
/// <see cref="Admin"/> is the email of the SuperAdmin performing the change (stored as CreatedBy).
/// </summary>
public record CreateUsuarioCommand(string Email, string Password, string Nombre, UserRole Rol, string? Admin)
    : IRequest<UsuarioListDto?>;

/// <summary>
/// Updates name, role and active flag; a non-blank <see cref="NuevaPassword"/> also resets the password.
/// Returns false when the user does not exist.
/// </summary>
public record UpdateUsuarioCommand(Guid Id, string Nombre, UserRole Rol, bool EsActivo, string? NuevaPassword, string? Admin)
    : IRequest<bool>;

/// <summary>Soft-deletes a user other than the caller (<see cref="Admin"/>).</summary>
public record DeleteUsuarioCommand(Guid Id, string? Admin) : IRequest<DeleteUsuarioOutcome>;

/// <summary>Outcome of <see cref="DeleteUsuarioCommand"/>.</summary>
public enum DeleteUsuarioOutcome { Deleted, NotFound, SelfDelete }
