using System.Text.Json;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.API.Services;

public class AuditService : IAuditService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        IUnitOfWork unitOfWork,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditService> logger)
    {
        _unitOfWork = unitOfWork;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task LogAsync(string accion, string entidad, object? entidadId = null,
                               object? antes = null, object? despues = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var email = httpContext?.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                    ?? "system";
        var userIdStr = httpContext?.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = httpContext?.Request?.Headers?.UserAgent.ToString();

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            UsuarioId = string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var uid) ? null : uid,
            Email = email,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId is Guid guid ? guid : null,
            DetallesAntes = antes != null ? JsonSerializer.Serialize(antes) : null,
            DetallesDespues = despues != null ? JsonSerializer.Serialize(despues) : null,
            DireccionIp = ip,
            Navegador = userAgent,
            Fecha = DateTime.UtcNow
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("[AUDIT] {Accion} {Entidad}#{EntidadId} por {Email}",
            accion, entidad, entidadId, email);
    }

    // TODO: Implementar cron job de limpieza automática para borrar logs mayores a 6 meses.
    // Se puede usar IHostedService con Timer o Hangfire para ejecutar mensualmente:
    // DELETE FROM "AuditLogs" WHERE "Fecha" < NOW() - INTERVAL '6 months'
}
