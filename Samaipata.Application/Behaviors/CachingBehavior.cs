using MediatR;
using Samaipata.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Behaviors;

public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : class
{
    private readonly ICacheService _cache;
    private readonly ILogger<CachingBehavior<TRequest, TResponse>> _logger;

    public CachingBehavior(ICacheService cache, ILogger<CachingBehavior<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ICacheableQuery<TResponse> cacheable)
            return await next();

        try
        {
            var cached = await _cache.GetAsync<TResponse>(cacheable.CacheKey, cancellationToken);
            if (cached != null)
            {
                _logger.LogDebug("Cache HIT for {CacheKey}", cacheable.CacheKey);
                return cached;
            }

            var response = await next();

            var expiry = cacheable.Expiration ?? TimeSpan.FromMinutes(5);
            await _cache.SetAsync(cacheable.CacheKey, response, expiry, cancellationToken);
            _logger.LogDebug("Cache SET for {CacheKey} ({ExpiryMin}m)", cacheable.CacheKey, expiry.TotalMinutes);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cache error for {CacheKey}, falling back to database", cacheable.CacheKey);
            return await next();
        }
    }
}
