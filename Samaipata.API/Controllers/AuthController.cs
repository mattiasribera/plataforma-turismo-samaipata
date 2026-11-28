using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.Interfaces;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;
    private readonly IPasswordHasher _passwordHasher;

    public AuthController(
        IMediator mediator,
        IConfiguration config,
        ILogger<AuthController> logger,
        IPasswordHasher passwordHasher)
    {
        _mediator = mediator;
        _config = config;
        _logger = logger;
        _passwordHasher = passwordHasher;
    }

    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("LoginLimit")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _mediator.Send(new LoginCommand(request.Email, request.Password));

        var expiryHours = _config.GetValue<double>("Jwt:ExpiryHours", 24);
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddHours(expiryHours),
            Path = "/"
        };
        Response.Cookies.Append("jwt", result.Token!, cookieOptions);

        return Ok(result);
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("jwt", new CookieOptions { Path = "/" });
        return Ok(new { message = "Logout exitoso" });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.Sid)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogWarning("ChangePassword: No se pudo extraer el userId del token JWT");
            return Unauthorized(new { message = "Token inválido o expirado" });
        }

        var success = await _mediator.Send(new ChangePasswordWithUserCommand(userId, request.CurrentPassword, request.NewPassword));
        if (!success)
        {
            return BadRequest(new { message = "La contraseña actual es incorrecta" });
        }

        _logger.LogInformation("Cambio de contraseña exitoso para usuario {UserId}", userId);
        return Ok(new { message = "Contraseña actualizada exitosamente" });
    }

    [HttpPost("hash-password")]
    public IActionResult HashPassword([FromBody] HashPasswordRequest request, [FromServices] IWebHostEnvironment env)
    {
        if (!env.IsDevelopment()) return NotFound();

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return BadRequest(new { message = "La contraseña debe tener al menos 8 caracteres" });
        }

        var hash = _passwordHasher.Hash(request.Password);

        return Ok(new
        {
            message = "Usa este hash como valor de AdminCredentials__PasswordHash en tu entorno o appsettings.json",
            hash
        });
    }
}
