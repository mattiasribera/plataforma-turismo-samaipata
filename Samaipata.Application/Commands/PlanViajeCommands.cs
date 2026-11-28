using MediatR;
using Samaipata.Application.DTOs;

// ReSharper disable once CheckNamespace

namespace Samaipata.Application.Commands;

/// <summary>Obtiene el plan de viaje por DeviceToken.</summary>
public record GetPlanViajeQuery(string DeviceToken) : IRequest<PlanViajeDto?>;

/// <summary>Crea o actualiza un plan de viaje (upsert).</summary>
public record SavePlanViajeCommand(SavePlanViajeDto Dto) : IRequest<PlanViajeDto>;

/// <summary>Elimina (soft delete) un plan de viaje por DeviceToken.</summary>
public record DeletePlanViajeCommand(string DeviceToken) : IRequest<bool>;
