using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Notifications;

namespace Samaipata.API.Notifications;

public class CarreteraCacheInvalidatedHandler : INotificationHandler<CarreteraCacheInvalidatedNotification>
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<CarreteraCacheInvalidatedHandler> _logger;

    public CarreteraCacheInvalidatedHandler(IMemoryCache cache, ILogger<CarreteraCacheInvalidatedHandler> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task Handle(CarreteraCacheInvalidatedNotification notification, CancellationToken cancellationToken)
    {
        _cache.Remove(notification.CacheKey);
        _logger.LogInformation("Cache invalidated for key: {CacheKey}", notification.CacheKey);
        return Task.CompletedTask;
    }
}
