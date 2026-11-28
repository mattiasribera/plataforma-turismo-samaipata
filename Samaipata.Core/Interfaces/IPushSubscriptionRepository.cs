using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IPushSubscriptionRepository : IRepository<PushSubscription>
{
    Task<PushSubscription?> GetByEndpointAsync(string endpoint);
    Task<int> CountActiveAsync();
    Task<int> CountFailedAsync();
}
