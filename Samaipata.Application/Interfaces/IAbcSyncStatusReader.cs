using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>Read-only view of the in-memory ABC sync worker state.</summary>
public interface IAbcSyncStatusReader
{
    /// <summary>Returns a consistent copy of the current sync state.</summary>
    AbcSyncStatusDto GetSnapshot();
}
