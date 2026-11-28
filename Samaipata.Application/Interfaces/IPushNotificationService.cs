using Samaipata.Core.Entities;

namespace Samaipata.Application.Interfaces;

public interface IPushNotificationService
{
    Task<int> SendRoadAlertAsync(NivelAlerta nivel, string titulo, string? cuerpo, string? zona = null);
    Task<int> SendTestNotificationAsync();
}
