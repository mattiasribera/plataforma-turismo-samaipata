using System.Threading.RateLimiting;

namespace Samaipata.API.Composition;

/// <summary>Per-IP rate limiting: a global limiter plus the named endpoint policies.</summary>
public static class RateLimitingExtensions
{
    /// <summary>
    /// Registers the rate limiter: a global 1000/min per-IP window and the
    /// <c>LoginLimit</c>, <c>UploadLimit</c> and <c>PublicEndpoints</c> policies, answering 429 with a JSON body.
    /// </summary>
    public static WebApplicationBuilder AddSamaipataRateLimiting(this WebApplicationBuilder builder)
    {
        // Rate Limiting - Protección contra abuso y ataques de fuerza bruta
        builder.Services.AddRateLimiter(options => {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 1000,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

            options.AddPolicy("LoginLimit", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    }));

            options.AddPolicy("UploadLimit", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    }));

            options.AddPolicy("PublicEndpoints", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 60,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    }));

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfterValue)
                    ? retryAfterValue.TotalSeconds
                    : 60;
                context.HttpContext.Response.Headers.RetryAfter = retryAfter.ToString("F0");
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    code = "TOO_MANY_REQUESTS",
                    message = "Has superado el límite de peticiones. Intenta de nuevo más tarde.",
                    retryAfterSeconds = retryAfter
                });
            };
        });

        return builder;
    }
}
