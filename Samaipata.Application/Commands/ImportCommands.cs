using MediatR;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Commands;

public record GetImportHealthQuery : IRequest<HealthResult>;
public record NuclearResetCommand : IRequest<ImportResult>;
public record SetupInitialDataCommand : IRequest<ImportResult>;
public record SetupServicesDataCommand : IRequest<ImportResult>;
