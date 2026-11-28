using FluentAssertions;
using Samaipata.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using Samaipata.Application.Behaviors;
using Samaipata.Application.Handlers;
using Samaipata.Core.Interfaces;

namespace Samaipata.Tests;

public class CachingBehaviorTests
{
    private readonly Mock<ICacheService> _cacheMock;
    private readonly Mock<ILogger<CachingBehavior<TestCacheableQuery, string>>> _loggerMock;

    public CachingBehaviorTests()
    {
        _cacheMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<CachingBehavior<TestCacheableQuery, string>>>();
    }

    [Fact]
    public async Task Handle_CacheHit_ReturnsCachedDataWithoutCallingNext()
    {
        var cachedResponse = "cached-data-123";
        var query = new TestCacheableQuery { Input = "test" };

        _cacheMock
            .Setup(c => c.GetAsync<string>(query.CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        var behavior = new CachingBehavior<TestCacheableQuery, string>(_cacheMock.Object, _loggerMock.Object);

        var result = await behavior.Handle(query, nextMock.Object, CancellationToken.None);

        result.Should().Be(cachedResponse);
        nextMock.Verify(n => n(), Times.Never);
    }

    [Fact]
    public async Task Handle_CacheMiss_CallsNextAndStoresInCache()
    {
        var query = new TestCacheableQuery { Input = "test" };
        var responseFromHandler = "fresh-data-456";

        _cacheMock
            .Setup(c => c.GetAsync<string>(query.CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.Setup(n => n()).ReturnsAsync(responseFromHandler);

        var behavior = new CachingBehavior<TestCacheableQuery, string>(_cacheMock.Object, _loggerMock.Object);

        var result = await behavior.Handle(query, nextMock.Object, CancellationToken.None);

        result.Should().Be(responseFromHandler);
        nextMock.Verify(n => n(), Times.Once);
        _cacheMock.Verify(
            c => c.SetAsync(query.CacheKey, responseFromHandler, query.Expiration!.Value, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_NonCacheableRequest_SkipsCacheAndCallsNext()
    {
        var query = new TestNonCacheableQuery();
        var response = "non-cached-response";

        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.Setup(n => n()).ReturnsAsync(response);

        var loggerMock2 = new Mock<ILogger<CachingBehavior<TestNonCacheableQuery, string>>>();
        var behavior = new CachingBehavior<TestNonCacheableQuery, string>(_cacheMock.Object, loggerMock2.Object);

        var result = await behavior.Handle(query, nextMock.Object, CancellationToken.None);

        result.Should().Be(response);
        nextMock.Verify(n => n(), Times.Once);
        _cacheMock.Verify(c => c.GetAsync<string>(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_CacheThrowsException_FallsBackToNext()
    {
        var query = new TestCacheableQuery { Input = "test" };
        var fallbackResponse = "fallback-data";

        _cacheMock
            .Setup(c => c.GetAsync<string>(query.CacheKey, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Redis timeout"));

        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.Setup(n => n()).ReturnsAsync(fallbackResponse);

        var behavior = new CachingBehavior<TestCacheableQuery, string>(_cacheMock.Object, _loggerMock.Object);

        var result = await behavior.Handle(query, nextMock.Object, CancellationToken.None);

        result.Should().Be(fallbackResponse);
        nextMock.Verify(n => n(), Times.Once);
    }

    [Fact]
    public async Task Handle_CacheHit_RespectsCacheKey()
    {
        var query1 = new TestCacheableQuery { Input = "key-a" };
        var query2 = new TestCacheableQuery { Input = "key-b" };

        _cacheMock
            .Setup(c => c.GetAsync<string>("cache:test:key-a", It.IsAny<CancellationToken>()))
            .ReturnsAsync("data-a");

        _cacheMock
            .Setup(c => c.GetAsync<string>("cache:test:key-b", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var nextMock = new Mock<RequestHandlerDelegate<string>>();
        nextMock.SetupSequence(n => n())
            .ReturnsAsync("fresh-b");

        var behavior = new CachingBehavior<TestCacheableQuery, string>(_cacheMock.Object, _loggerMock.Object);

        var resultA = await behavior.Handle(query1, nextMock.Object, CancellationToken.None);
        var resultB = await behavior.Handle(query2, nextMock.Object, CancellationToken.None);

        resultA.Should().Be("data-a");
        resultB.Should().Be("fresh-b");
    }
}

public record TestCacheableQuery : ICacheableQuery<string>
{
    public string Input { get; init; } = "";
    public string CacheKey => $"cache:test:{Input}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}

public record TestNonCacheableQuery : IRequest<string>;
