using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace Samaipata.API.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        object response;
        int statusCode;

        switch (exception)
        {
            case ValidationException validationEx:
                _logger.LogWarning("Validation failed: {Errors}", validationEx.Errors.Select(e => e.ErrorMessage));
                statusCode = StatusCodes.Status400BadRequest;
                response = new
                {
                    errors = validationEx.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
                };
                break;

            case UnauthorizedAccessException:
                _logger.LogWarning(exception, "Acceso no autorizado");
                statusCode = StatusCodes.Status401Unauthorized;
                response = new { message = exception.Message ?? "Email o contraseña incorrectos" };
                break;

            case KeyNotFoundException:
                _logger.LogError(exception, "Resource not found: {Message}", exception.Message);
                statusCode = StatusCodes.Status404NotFound;
                response = new { errors = new Dictionary<string, string[]> { ["general"] = new[] { exception.Message } } };
                break;

            case ArgumentException argEx:
                _logger.LogError(exception, "Invalid argument: {Message}", argEx.Message);
                statusCode = StatusCodes.Status400BadRequest;
                response = new { errors = new Dictionary<string, string[]> { ["general"] = new[] { argEx.Message } } };
                break;

            case InvalidOperationException invalidOpEx:
                _logger.LogError(exception, "Invalid operation: {Message}", invalidOpEx.Message);
                statusCode = StatusCodes.Status400BadRequest;
                response = new { errors = new Dictionary<string, string[]> { ["general"] = new[] { invalidOpEx.Message } } };
                break;

            default:
                _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
                statusCode = StatusCodes.Status500InternalServerError;
                var genericMsg = _environment.IsDevelopment()
                    ? exception.Message
                    : "Ocurrió un error interno. Por favor intenta de nuevo.";
                var errors = new Dictionary<string, string[]>
                {
                    ["general"] = new[] { genericMsg }
                };
                if (_environment.IsDevelopment())
                {
                    response = new
                    {
                        errors,
                        stackTrace = exception.StackTrace,
                        innerException = exception.InnerException?.Message
                    };
                }
                else
                {
                    response = new { errors };
                }
                break;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        await context.Response.WriteAsync(json, cancellationToken);
        return true;
    }
}
