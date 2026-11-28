using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IPortalConfigRepository : IRepository<PortalConfig>
{
    Task<PortalConfig?> GetSingletonAsync();
}
