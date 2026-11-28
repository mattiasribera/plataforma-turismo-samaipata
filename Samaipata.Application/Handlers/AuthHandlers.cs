using Microsoft.Extensions.Logging;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ILogger<LoginHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.ToLower();
        var usuario = await _unitOfWork.Usuarios.GetByEmailAsync(email);

        if (usuario == null)
        {
            _logger.LogWarning("Login fallido: usuario no encontrado {Email}", email);
            await RegistrarLogin(null, email, false, "Usuario no encontrado");
            throw new UnauthorizedAccessException("Email o contraseña incorrectos");
        }

        if (!usuario.EsActivo)
        {
            _logger.LogWarning("Login fallido: usuario inactivo {Email}", email);
            await RegistrarLogin(usuario.Id, email, false, "Usuario inactivo");
            throw new UnauthorizedAccessException("Email o contraseña incorrectos");
        }

        bool passwordValido;
        try
        {
            passwordValido = _passwordHasher.Verify(request.Password, usuario.PasswordHash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar contraseña para {Email}", email);
            await RegistrarLogin(usuario.Id, email, false, "Error interno");
            throw;
        }

        if (!passwordValido)
        {
            _logger.LogWarning("Login fallido: contraseña incorrecta {Email}", email);
            await RegistrarLogin(usuario.Id, email, false, "Contraseña incorrecta");
            throw new UnauthorizedAccessException("Email o contraseña incorrectos");
        }

        usuario.LastLoginAt = DateTime.UtcNow;
        await _unitOfWork.Usuarios.UpdateAsync(usuario);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await RegistrarLogin(usuario.Id, email, true);

        var token = _tokenService.CreateToken(usuario);
        _logger.LogInformation("Login exitoso para usuario: {Email}", email);

        return new LoginResponse
        {
            Email = usuario.Email,
            Nombre = usuario.Nombre,
            Rol = usuario.Rol.ToString(),
            EsActivo = usuario.EsActivo,
            Token = token
        };
    }

    private async Task RegistrarLogin(Guid? usuarioId, string email, bool exito, string? mensajeError = null)
    {
        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Email = email,
            Accion = "Login",
            Entidad = "Usuario",
            EntidadId = usuarioId,
            EmailIntentado = email,
            Resultado = exito ? "Exito" : "Fallido",
            MensajeError = mensajeError,
            Fecha = DateTime.UtcNow
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);
        await _unitOfWork.SaveChangesAsync();
    }
}

public class ChangePasswordWithUserHandler : IRequestHandler<ChangePasswordWithUserCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<ChangePasswordWithUserHandler> _logger;

    public ChangePasswordWithUserHandler(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ILogger<ChangePasswordWithUserHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<bool> Handle(ChangePasswordWithUserCommand request, CancellationToken cancellationToken)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdAsync(request.UserId);
        if (usuario == null)
        {
            _logger.LogWarning("ChangePassword: usuario no encontrado {UserId}", request.UserId);
            return false;
        }

        bool passwordValida;
        try
        {
            passwordValida = _passwordHasher.Verify(request.CurrentPassword, usuario.PasswordHash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar contraseña actual para usuario {UserId}", request.UserId);
            throw;
        }

        if (!passwordValida)
        {
            _logger.LogWarning("ChangePassword: contraseña actual incorrecta para usuario {UserId}", request.UserId);
            return false;
        }

        usuario.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        usuario.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Usuarios.UpdateAsync(usuario);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ChangePassword exitoso para usuario {UserId}", request.UserId);
        return true;
    }
}
