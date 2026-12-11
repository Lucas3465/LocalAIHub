
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class RecencyAnalyzerTests
{
    private readonly RecencyAnalyzer _analyzer = new();

    [Theory]
    [InlineData("que paso hoy", SearchRecency.Day)]
    [InlineData("noticias de hoy", SearchRecency.Day)]
    [InlineData("ultimas 24 horas", SearchRecency.Day)]
    [InlineData("what happened today", SearchRecency.Day)]
    [InlineData("ultimas noticias de tecnologia", SearchRecency.Week)]
    [InlineData("cambios recientes de angular", SearchRecency.Week)]
    [InlineData("latest .net updates", SearchRecency.Week)]
    [InlineData("cambios de este mes", SearchRecency.Month)]
    [InlineData("version mas reciente de node.js", SearchRecency.Month)]
    [InlineData("ultimos 30 dias", SearchRecency.Month)]
    [InlineData("novedades de este ano", SearchRecency.Year)]
    [InlineData("this year", SearchRecency.Year)]
    [InlineData("documentacion de c# 12", SearchRecency.Any)]
    [InlineData("como funciona tcp ip", SearchRecency.Any)]
    [InlineData("angular 20", SearchRecency.Any)]
    [InlineData("precio actual de una gpu", SearchRecency.Day)]
    [InlineData("cotizacion del dolar", SearchRecency.Day)]
    [InlineData("disponibilidad actual de una laptop", SearchRecency.Day)]
    [InlineData("disponible actualmente", SearchRecency.Day)]
    [InlineData("valor actual del euro", SearchRecency.Day)]
    [InlineData("ultima version de angular", SearchRecency.Month)]
    [InlineData("ultima actualizacion de windows", SearchRecency.Month)]
    [InlineData("changelog de una biblioteca", SearchRecency.Month)]
    [InlineData("release notes de node.js", SearchRecency.Month)]
    [InlineData("fecha de lanzamiento de gta vi", SearchRecency.Any)]
    [InlineData("lanzamiento de un juego hoy", SearchRecency.Day)]
    public void Analyze_ReturnsExpectedRecency(
        string query,
        SearchRecency expected)
    {
        SearchRecency result = _analyzer.Analyze(query);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Analyze_EmptyQuery_ThrowsArgumentException(string query)
    {
        Assert.Throws<ArgumentException>(
            () => _analyzer.Analyze(query));
    }
}
