using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class GetImportHealthHandler : IRequestHandler<GetImportHealthQuery, HealthResult>
{
    private readonly IDataImportRepository _repo;
    public GetImportHealthHandler(IDataImportRepository repo) => _repo = repo;
    public async Task<HealthResult> Handle(GetImportHealthQuery request, CancellationToken ct) => await _repo.GetHealthAsync();
}

public class NuclearResetHandler : IRequestHandler<NuclearResetCommand, ImportResult>
{
    private readonly IDataImportRepository _repo;
    public NuclearResetHandler(IDataImportRepository repo) => _repo = repo;
    public async Task<ImportResult> Handle(NuclearResetCommand request, CancellationToken ct) => await _repo.NuclearResetAsync();
}

public class SetupInitialDataHandler : IRequestHandler<SetupInitialDataCommand, ImportResult>
{
    private readonly IDataImportRepository _repo;
    public SetupInitialDataHandler(IDataImportRepository repo) => _repo = repo;
    public async Task<ImportResult> Handle(SetupInitialDataCommand request, CancellationToken ct) => await _repo.SetupInitialDataAsync();
}

public class SetupServicesDataHandler : IRequestHandler<SetupServicesDataCommand, ImportResult>
{
    private readonly IDataImportRepository _repo;
    public SetupServicesDataHandler(IDataImportRepository repo) => _repo = repo;
    public async Task<ImportResult> Handle(SetupServicesDataCommand request, CancellationToken ct) => await _repo.SetupServicesDataAsync();
}
