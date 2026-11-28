using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Infrastructure.Services;

/// <summary>Adapter from the <see cref="AbcSyncStatus"/> singleton to <see cref="IAbcSyncStatusReader"/>.</summary>
public class AbcSyncStatusReader : IAbcSyncStatusReader
{
    private readonly AbcSyncStatus _status;

    public AbcSyncStatusReader(AbcSyncStatus status) => _status = status;

    /// <inheritdoc />
    public AbcSyncStatusDto GetSnapshot()
    {
        var s = _status.GetSnapshot();
        return new AbcSyncStatusDto(
            s.Available, s.LastAttemptUtc, s.LastSuccessUtc, s.LastError, s.ConsecutiveFailures, s.NextAttemptUtc);
    }
}
