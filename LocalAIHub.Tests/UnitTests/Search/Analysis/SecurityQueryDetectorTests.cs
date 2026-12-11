
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class SecurityQueryDetectorTests
{
    private readonly SecurityQueryDetector _detector = new();

    [Theory]
    [InlineData("buscar vulnerabilidades de angular")]
    [InlineData("cve de openssl")]
    [InlineData("security advisory de microsoft")]
    [InlineData("parche de seguridad para windows")]
    [InlineData("remote code execution en asp.net core")]
    [InlineData("sql injection en mi aplicacion")]
    [InlineData("ataques zero day")]
    [InlineData("configuracion insegura del servidor")]
    [InlineData("ejecucion remota de codigo")]
    [InlineData("cross site scripting en angular")]
    [InlineData("security breach")]
    [InlineData("vulnerabilidades conocidas de docker")]
    [InlineData("cve-2026-1234 en openssl")]
    [InlineData("buffer overflow en windows")]
    [InlineData("privilege escalation en linux")]
    [InlineData("authentication bypass en una api")]
    [InlineData("path traversal en asp.net core")]
    [InlineData("server side request forgery")]
    [InlineData("xxe en un parser xml")]
    [InlineData("command injection en mi servidor")]
    [InlineData("exposicion de datos personales")]
    [InlineData("information disclosure en una aplicacion")]
    [InlineData("use after free en un navegador")]
    [InlineData("heap overflow en un servicio")]
    public void RequiresSecurityVerification_SecurityQuery_ReturnsTrue(
        string query)
    {
        bool result = _detector.RequiresSecurityVerification(query);

        Assert.True(result);
    }

    [Theory]
    [InlineData("como funciona aes")]
    [InlineData("explicame el protocolo tcp ip")]
    [InlineData("como crear una api en asp.net core")]
    [InlineData("documentacion de angular 20")]
    [InlineData("que es la criptografia")]
    [InlineData("como funciona la autenticacion")]
    [InlineData("introduccion a las bases de datos")]
    [InlineData("como programar en c sharp")]
    [InlineData("como configurar un firewall")]
    [InlineData("que es un certificado digital")]
    [InlineData("como funciona oauth 2")]
    [InlineData("explicame como funciona tcp ip")]
    [InlineData("como proteger mi servidor con firewall")]
    [InlineData("introduccion a la seguridad informatica")]
    public void RequiresSecurityVerification_GeneralQuery_ReturnsFalse(
        string query)
    {
        bool result = _detector.RequiresSecurityVerification(query);

        Assert.False(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void RequiresSecurityVerification_EmptyQuery_ReturnsFalse(
        string query)
    {
        bool result = _detector.RequiresSecurityVerification(query);

        Assert.False(result);
    }
}
