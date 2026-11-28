namespace Samaipata.API.Composition;

/// <summary>Memory, response and distributed (Redis or in-memory) caching.</summary>
public static class CachingExtensions
{
    /// <summary>
    /// Registers the memory cache, response caching, the distributed cache (Redis when
    /// <c>REDIS_CONNECTION_STRING</c> is set, otherwise in-memory) and the <see cref="Samaipata.Core.Interfaces.ICacheService"/> on top of it.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataCaching(this WebApplicationBuilder builder)
    {
        // ── Memory Cache (for internal services) ────────────────────
        builder.Services.AddMemoryCache();

        // ── Response Caching (for public GET endpoints) ──────────
        builder.Services.AddResponseCaching();
        // ── Redis Distributed Cache ─────────────────────────────────
        var redisConnectionString = builder.Configuration["REDIS_CONNECTION_STRING"];

        if (!string.IsNullOrEmpty(redisConnectionString))
        {
            builder.Services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "samaipata_";
            });
        }
        else
        {
            builder.Services.AddDistributedMemoryCache();
        }

        // Cache Service (Distributed)
        builder.Services.AddScoped<Samaipata.Core.Interfaces.ICacheService, Samaipata.Infrastructure.Services.CacheService>();

        return builder;
    }
}
