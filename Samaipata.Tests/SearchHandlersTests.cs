using FluentAssertions;
using Moq;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Handlers;
using Samaipata.Application.Interfaces;
using Samaipata.Application.Validators;

namespace Samaipata.Tests;

/// <summary>
/// Handler tests for the search vertical with a fake read port: orchestration (short-query shortcut, the search is a
/// pure read), scoring, the recording of finished searches (with results through
/// <see cref="IBusquedaRegistroService"/>, without through <see cref="IBusquedaFallidaService"/>), and the stats read
/// through <see cref="ISearchStatsReadService"/>. The SQL matching is
/// characterized against PostgreSQL in <c>SearchPostgresCharacterizationTests</c>.
/// </summary>
public class SearchHandlersTests
{
    private readonly Mock<ISearchReadService> _reader = new();
    private readonly Mock<IBusquedaFallidaService> _recorder = new();
    private readonly Mock<IBusquedaRegistroService> _hitRecorder = new();
    private readonly Mock<ISearchStatsReadService> _stats = new();

    private SearchQueryHandler Handler() => new(_reader.Object);

    private RegistrarBusquedaHandler LogHandler() => new(_hitRecorder.Object, _recorder.Object);

    [Theory]
    [InlineData("")]
    [InlineData(" x ")]
    public async Task Handle_QueryShorterThanTwo_ReturnsEmpty_WithoutReading(string q)
    {
        var result = await Handler().Handle(new SearchQuery(q, 10), CancellationToken.None);

        result.Should().BeEmpty();
        _reader.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_NoHits_ReturnsEmpty()
    {
        _reader.Setup(r => r.FindAtractivosAsync("cascada")).ReturnsAsync(new List<SearchHit>());
        _reader.Setup(r => r.FindServiciosAsync("cascada")).ReturnsAsync(new List<SearchHit>());

        var result = await Handler().Handle(new SearchQuery(" cascada ", 10), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithHits_ScoresAndOrdersAndLimits()
    {
        var a1 = new SearchHit(Guid.NewGuid(), "Mirador", "Vista del Fuerte", "mirador");
        var a2 = new SearchHit(Guid.NewGuid(), "El Fuerte", null, "el-fuerte");
        var s1 = new SearchHit(Guid.NewGuid(), "Bar Fuerte", "El fuerte del pueblo", "bar-fuerte");
        _reader.Setup(r => r.FindAtractivosAsync("fuerte")).ReturnsAsync(new List<SearchHit> { a1, a2 });
        _reader.Setup(r => r.FindServiciosAsync("fuerte")).ReturnsAsync(new List<SearchHit> { s1 });

        var result = await Handler().Handle(new SearchQuery("fuerte", 2), CancellationToken.None);

        result.Select(r => (r.Titulo, r.Tipo, r.Relevancia)).Should().Equal(
            ("Bar Fuerte", "Servicio", 4),
            ("El Fuerte", "Atractivo", 3));
        result[0].Snippet.Should().Be("El <mark>fuerte</mark> del pueblo");
        result[0].Slug.Should().Be("bar-fuerte");
        result[1].Snippet.Should().Be("Sin descripción disponible.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public async Task Log_WithResults_RecordsTheTermAndCount_AsASearchWithResults(int count)
    {
        _hitRecorder.Setup(r => r.RegistrarAsync(It.IsAny<string>(), It.IsAny<int>())).Returns(Task.CompletedTask);

        await LogHandler().Handle(new RegistrarBusquedaCommand(" Cascada ", count), CancellationToken.None);

        _hitRecorder.Verify(r => r.RegistrarAsync(" Cascada ", count), Times.Once);
        _hitRecorder.VerifyNoOtherCalls();
        _recorder.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Log_ZeroResults_RecordsAFailedSearch_WithoutSession()
    {
        _recorder.Setup(r => r.RegistrarBusquedaAsync(It.IsAny<string>(), It.IsAny<string?>())).Returns(Task.CompletedTask);

        await LogHandler().Handle(new RegistrarBusquedaCommand("piscina", 0), CancellationToken.None);

        _recorder.Verify(r => r.RegistrarBusquedaAsync("piscina", null), Times.Once);
        _recorder.VerifyNoOtherCalls();
        _hitRecorder.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("ca", 0, true)]
    [InlineData("  ca  ", 3, true)]
    [InlineData(" c ", 1, false)]
    [InlineData("cascada", -1, false)]
    public void LogValidator_ChecksTrimmedTermLengthAndNonNegativeCount(string termino, int count, bool valid)
    {
        new RegistrarBusquedaCommandValidator().Validate(new RegistrarBusquedaCommand(termino, count))
            .IsValid.Should().Be(valid);
    }

    [Fact]
    public void LogValidator_RejectsTermsLongerThan200AfterTrim()
    {
        var validator = new RegistrarBusquedaCommandValidator();

        validator.Validate(new RegistrarBusquedaCommand($" {new string('x', 200)} ", 1)).IsValid.Should().BeTrue();
        validator.Validate(new RegistrarBusquedaCommand(new string('x', 201), 1)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task GetStats_ReturnsTopSearchesAndTopWithoutResultsFromTheReadPort()
    {
        _stats.Setup(s => s.GetTopBusquedasAsync(5)).ReturnsAsync(new List<BusquedaTerminoDto>
        {
            new() { Termino = "cascada", TotalBusquedas = 7 },
            new() { Termino = "fuerte", TotalBusquedas = 2 },
        });
        _stats.Setup(s => s.GetTopSinResultadosAsync(5)).ReturnsAsync(new List<BusquedaTerminoDto>
        {
            new() { Termino = "piscina", TotalBusquedas = 4 },
        });

        var stats = await new GetSearchStatsQueryHandler(_stats.Object)
            .Handle(new GetSearchStatsQuery(5), CancellationToken.None);

        stats.TopBusquedas.Select(t => (t.Termino, t.TotalBusquedas)).Should().Equal(("cascada", 7), ("fuerte", 2));
        stats.TopSinResultados.Select(t => (t.Termino, t.TotalBusquedas)).Should().Equal(("piscina", 4));
    }

    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(10, 10)]
    [InlineData(51, 50)]
    public async Task GetStats_ClampsLimitBetween1And50(int requested, int expected)
    {
        _stats.Setup(s => s.GetTopBusquedasAsync(It.IsAny<int>())).ReturnsAsync(new List<BusquedaTerminoDto>());
        _stats.Setup(s => s.GetTopSinResultadosAsync(It.IsAny<int>())).ReturnsAsync(new List<BusquedaTerminoDto>());

        await new GetSearchStatsQueryHandler(_stats.Object).Handle(new GetSearchStatsQuery(requested), CancellationToken.None);

        _stats.Verify(s => s.GetTopBusquedasAsync(expected), Times.Once);
        _stats.Verify(s => s.GetTopSinResultadosAsync(expected), Times.Once);
    }
}
