using System.Security.Claims;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Mapping;

/// <summary>Builds the road status commands from the HTTP request DTOs and the caller's claims.</summary>
public static class CarreteraRequestMapping
{
    /// <summary>Maps PUT estado; the caller's email and role are recorded as the override author.</summary>
    public static UpdateEstadoCarreteraCommand ToCommand(this UpdateEstadoCarreteraDto dto, ClaimsPrincipal user) => new(
        dto.NivelAlerta,
        dto.MensajeDetalle,
        dto.TramosJson,
        dto.OverrideReason,
        dto.OverrideExpiresAt,
        user.FindFirst(ClaimTypes.Email)?.Value,
        user.FindFirst(ClaimTypes.Role)?.Value);

    /// <summary>Maps PUT tramos; the caller's email and role are recorded as the override author.</summary>
    public static UpdateCarreteraTramosCommand ToCommand(this UpdateCarreteraTramosDto dto, ClaimsPrincipal user) => new(
        dto,
        user.FindFirst(ClaimTypes.Email)?.Value,
        user.FindFirst(ClaimTypes.Role)?.Value);
}
