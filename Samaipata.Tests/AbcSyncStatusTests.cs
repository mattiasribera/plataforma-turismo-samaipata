using System.Net;
using System.Text.Json;
using FluentAssertions;
using Samaipata.Infrastructure.Workers;

namespace Samaipata.Tests;

public class AbcSyncStatusTests
{
    private static readonly DateTime T0 = new(2026, 10, 11, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, 15)]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(3, 120)]
    [InlineData(4, 240)]
    [InlineData(5, 360)]
    [InlineData(6, 360)]
    [InlineData(50, 360)]
    [InlineData(int.MaxValue, 360)]
    public void Backoff_GetDelay_DoublesFrom15MinutesAndCapsAt6Hours(int consecutiveFailures, int expectedMinutes)
    {
        AbcSyncBackoff.GetDelay(consecutiveFailures).Should().Be(TimeSpan.FromMinutes(expectedMinutes));
    }

    [Fact]
    public void Backoff_GetDelay_NegativeFailures_TreatedAsZero()
    {
        AbcSyncBackoff.GetDelay(-1).Should().Be(TimeSpan.FromMinutes(15));
    }

    [Fact]
    public void Snapshot_BeforeFirstAttempt_IsUnknown()
    {
        var status = new AbcSyncStatus();

        var snapshot = status.GetSnapshot();

        snapshot.LastAttemptUtc.Should().BeNull();
        snapshot.LastSuccessUtc.Should().BeNull();
        snapshot.LastError.Should().BeNull();
        snapshot.FirstAttemptUtc.Should().BeNull();
        snapshot.NextAttemptUtc.Should().BeNull();
        snapshot.ConsecutiveFailures.Should().Be(0);
        snapshot.Available.Should().BeFalse();
    }

    [Fact]
    public void RecordFailure_IncrementsFailuresAndKeepsReason()
    {
        var status = new AbcSyncStatus();

        status.RecordFailure(T0, "ABC exige captcha (HTTP 403)");
        status.RecordFailure(T0.AddMinutes(15), "ABC exige captcha (HTTP 403)");

        var snapshot = status.GetSnapshot();
        snapshot.LastAttemptUtc.Should().Be(T0.AddMinutes(15));
        snapshot.FirstAttemptUtc.Should().Be(T0);
        snapshot.LastSuccessUtc.Should().BeNull();
        snapshot.LastError.Should().Be("ABC exige captcha (HTTP 403)");
        snapshot.ConsecutiveFailures.Should().Be(2);
        snapshot.Available.Should().BeFalse();
        status.ConsecutiveFailures.Should().Be(2);
    }

    [Fact]
    public void RecordSuccess_ResetsFailuresAndClearsError()
    {
        var status = new AbcSyncStatus();
        status.RecordFailure(T0, "ABC respondió HTTP 500");

        var recovered = status.RecordSuccess(T0.AddMinutes(30));

        recovered.Should().BeTrue();
        var snapshot = status.GetSnapshot();
        snapshot.LastSuccessUtc.Should().Be(T0.AddMinutes(30));
        snapshot.LastAttemptUtc.Should().Be(T0.AddMinutes(30));
        snapshot.ConsecutiveFailures.Should().Be(0);
        snapshot.LastError.Should().BeNull();
        snapshot.Available.Should().BeTrue();
    }

    [Fact]
    public void RecordSuccess_WithoutPreviousFailures_IsNotARecovery()
    {
        var status = new AbcSyncStatus();

        status.RecordSuccess(T0).Should().BeFalse();
    }

    [Fact]
    public void RecordFailure_ReportsWhetherReasonChanged()
    {
        var status = new AbcSyncStatus();

        status.RecordFailure(T0, "A").Should().BeTrue();
        status.RecordFailure(T0.AddMinutes(15), "A").Should().BeFalse();
        status.RecordFailure(T0.AddMinutes(45), "B").Should().BeTrue();
    }

    [Fact]
    public void SetNextAttempt_IsExposedInSnapshot()
    {
        var status = new AbcSyncStatus();

        status.SetNextAttempt(T0.AddMinutes(1));

        status.GetSnapshot().NextAttemptUtc.Should().Be(T0.AddMinutes(1));
    }

    [Fact]
    public async Task Status_IsThreadSafe_UnderConcurrentFailures()
    {
        var status = new AbcSyncStatus();

        await Task.WhenAll(Enumerable.Range(0, 1000)
            .Select(i => Task.Run(() => status.RecordFailure(T0.AddSeconds(i), "x"))));

        status.GetSnapshot().ConsecutiveFailures.Should().Be(1000);
    }

    [Theory]
    [InlineData(403, "{\"error\":\"Acceso denegado. Complete el captcha primero.\",\"redirect\":\"https://x/captcha-form\"}")]
    [InlineData(403, "Request forbidden by administrative rules.")]
    [InlineData(200, "{\"error\":\"Acceso denegado. Complete el captcha primero.\"}")]
    public void FailureReason_FromResponse_DetectsCaptcha(int statusCode, string body)
    {
        AbcSyncFailureReason.FromResponse((HttpStatusCode)statusCode, body)
            .Should().Be($"ABC exige captcha (HTTP {statusCode})");
    }

    [Fact]
    public void FailureReason_FromResponse_OtherStatus_ReportsStatusCode()
    {
        AbcSyncFailureReason.FromResponse(HttpStatusCode.BadGateway, "<html>bad gateway</html>")
            .Should().Be("ABC respondió HTTP 502");
    }

    [Fact]
    public void FailureReason_IsCaptchaChallenge_IgnoresNormalPayload()
    {
        AbcSyncFailureReason.IsCaptchaChallenge("[{\"ruta\":\"0007\",\"tramo\":\"SC08\"}]").Should().BeFalse();
        AbcSyncFailureReason.IsCaptchaChallenge(null).Should().BeFalse();
    }

    [Fact]
    public void FailureReason_FromException_UsesAbcSyncExceptionReason()
    {
        var ex = new AbcSyncException("ABC exige captcha (HTTP 403)", HttpStatusCode.Forbidden);

        AbcSyncFailureReason.FromException(ex).Should().Be("ABC exige captcha (HTTP 403)");
    }

    [Fact]
    public void FailureReason_FromException_MapsKnownExceptionTypes()
    {
        AbcSyncFailureReason.FromException(new HttpRequestException("x", null, HttpStatusCode.ServiceUnavailable))
            .Should().Be("ABC respondió HTTP 503");
        AbcSyncFailureReason.FromException(new HttpRequestException("dns"))
            .Should().Be("No se pudo conectar con ABC");
        AbcSyncFailureReason.FromException(new TaskCanceledException("t", new TimeoutException()))
            .Should().Be("Tiempo de espera agotado al consultar ABC");
        AbcSyncFailureReason.FromException(new JsonException("bad"))
            .Should().Be("Respuesta de ABC con formato inesperado");
        AbcSyncFailureReason.FromException(new InvalidOperationException("boom"))
            .Should().Be("Error inesperado (InvalidOperationException)");
    }
}
