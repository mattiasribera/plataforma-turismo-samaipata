using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IPlanViajeRepository : IRepository<PlanViaje>
{
    Task<PlanViaje?> GetByDeviceTokenWithItemsAsync(string deviceToken);
}
