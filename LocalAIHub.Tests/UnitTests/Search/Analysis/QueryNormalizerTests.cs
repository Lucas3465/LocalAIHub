
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class QueryNormalizerTests
{
    private readonly QueryNormalizer _normalizer = new();

    [Theory]
    [InlineData("¿QUÉ ES C#?", "¿que es c#?")]
    [InlineData("DOCUMENTACIÓN DE .NET", "documentacion de .net")]
    [InlineData("C++ PARA PRINCIPIANTES", "c++ para principiantes")]
    [InlineData("  NODE.JS   24  ", "node.js 24")]
    [InlineData("Instalación de ÁNGULAR", "instalacion de angular")]
    [InlineData("  Hola     MUNDO  ", "hola mundo")]
    public void Normalize_ValidQuery_ReturnsExpectedResult(
        string input,
        string expected)
    {
        string result = _normalizer.Normalize(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Normalize_EmptyQuery_ThrowsArgumentException(
        string input)
    {
        Assert.Throws<ArgumentException>(
            () => _normalizer.Normalize(input));
    }
}
