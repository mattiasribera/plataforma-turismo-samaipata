using MediatR;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the Usuarios vertical (never exposes the password hash).</summary>
public static class UsuarioMapping
{
    public static UsuarioListDto ToListDto(Usuario u) => new()
    {
        Id = u.Id,
        Email = u.Email,
        Nombre = u.Nombre,
        Rol = u.Rol.ToString(),
        EsActivo = u.EsActivo,
        LastLoginAt = u.LastLoginAt,
        CreatedAt = u.CreatedAt,
        UpdatedAt = u.UpdatedAt,
    };
}

public class GetUsuariosHandler : IRequestHandler<GetUsuariosQuery, List<UsuarioListDto>>
{
    private readonly IUnitOfWork _uow;

    public GetUsuariosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<UsuarioListDto>> Handle(GetUsuariosQuery request, CancellationToken ct)
    {
        var usuarios = await _uow.Usuarios.GetAllWithIncludesAsync();
        return usuarios.Select(UsuarioMapping.ToListDto).ToList();
    }
}

public class GetUsuarioByIdHandler : IRequestHandler<GetUsuarioByIdQuery, UsuarioListDto?>
{
    private readonly IUnitOfWork _uow;

    public GetUsuarioByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<UsuarioListDto?> Handle(GetUsuarioByIdQuery request, CancellationToken ct)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(request.Id);
        return usuario == null ? null : UsuarioMapping.ToListDto(usuario);
    }
}

public class CreateUsuarioHandler : IRequestHandler<CreateUsuarioCommand, UsuarioListDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<CreateUsuarioHandler> _logger;

    public CreateUsuarioHandler(IUnitOfWork uow, IPasswordHasher passwordHasher, ILogger<CreateUsuarioHandler> logger)
    {
        _uow = uow;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<UsuarioListDto?> Handle(CreateUsuarioCommand request, CancellationToken ct)
    {
        if (await _uow.Usuarios.ExistsByEmailAsync(request.Email))
            return null;

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Nombre = request.Nombre,
            Rol = request.Rol,
            EsActivo = true,
            CreatedBy = request.Admin
        };

        await _uow.Usuarios.AddAsync(usuario);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("SuperAdmin {Admin} creó usuario {Email} con rol {Rol}",
            request.Admin, usuario.Email, usuario.Rol);

        return UsuarioMapping.ToListDto(usuario);
    }
}

public class UpdateUsuarioHandler : IRequestHandler<UpdateUsuarioCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UpdateUsuarioHandler> _logger;

    public UpdateUsuarioHandler(IUnitOfWork uow, IPasswordHasher passwordHasher, ILogger<UpdateUsuarioHandler> logger)
    {
        _uow = uow;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateUsuarioCommand request, CancellationToken ct)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(request.Id);
        if (usuario == null) return false;

        usuario.Nombre = request.Nombre;
        usuario.Rol = request.Rol;
        usuario.EsActivo = request.EsActivo;

        if (!string.IsNullOrWhiteSpace(request.NuevaPassword))
        {
            usuario.PasswordHash = _passwordHasher.Hash(request.NuevaPassword);
        }

        await _uow.Usuarios.UpdateAsync(usuario);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("SuperAdmin {Admin} actualizó usuario {Email}, nuevo rol: {Rol}",
            request.Admin, usuario.Email, usuario.Rol);

        return true;
    }
}

public class DeleteUsuarioHandler : IRequestHandler<DeleteUsuarioCommand, DeleteUsuarioOutcome>
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<DeleteUsuarioHandler> _logger;

    public DeleteUsuarioHandler(IUnitOfWork uow, ILogger<DeleteUsuarioHandler> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task<DeleteUsuarioOutcome> Handle(DeleteUsuarioCommand request, CancellationToken ct)
    {
        var usuario = await _uow.Usuarios.GetByIdAsync(request.Id);
        if (usuario == null) return DeleteUsuarioOutcome.NotFound;

        if (usuario.Email == request.Admin)
            return DeleteUsuarioOutcome.SelfDelete;

        await _uow.Usuarios.DeleteAsync(request.Id);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("SuperAdmin {Admin} eliminó usuario {Email}", request.Admin, usuario.Email);

        return DeleteUsuarioOutcome.Deleted;
    }
}
