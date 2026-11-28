using MediatR;

namespace Samaipata.Application.Notifications;

public record CarreteraCacheInvalidatedNotification : INotification
{
    public string CacheKey { get; init; } = "carretera-summary";
}
