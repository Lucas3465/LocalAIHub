
using System.Text.RegularExpressions;

namespace LocalAIHub.Services.Search.Analysis;

public class SecurityQueryDetector
{
    private static readonly string[] SecurityTerms =
    {
        // Vulnerabilidades y avisos
        "cve",
        "vulnerabilidad",
        "vulnerabilidades",
        "vulnerable",
        "exploit",
        "exploits",
        "security advisory",
        "aviso de seguridad",
        "parche de seguridad",
        "actualizacion de seguridad",
        "security update",
        "security patch",
        "brecha de seguridad",
        "fallo de seguridad",
        "falla de seguridad",
        "security breach",
        "security vulnerability",
        "zero day",
        "zero-day",
        "dia cero",

        // Ejecución y escalada
        "rce",
        "remote code execution",
        "ejecucion remota de codigo",
        "privilege escalation",
        "escalada de privilegios",
        "arbitrary code execution",
        "ejecucion arbitraria de codigo",
        "remote command execution",

        // Inyecciones y ataques web
        "inyeccion sql",
        "sql injection",
        "cross site scripting",
        "xss",
        "csrf",
        "cross site request forgery",
        "command injection",
        "inyeccion de comandos",
        "ldap injection",
        "xml external entity",
        "xxe",
        "server side request forgery",
        "ssrf",

        // Acceso y autenticación
        "autenticacion insegura",
        "configuracion insegura",
        "authentication bypass",
        "bypass de autenticacion",
        "bypass de autenticación",
        "broken access control",
        "control de acceso roto",
        "path traversal",
        "directory traversal",
        "traversal de directorios",

        // Memoria y corrupción
        "buffer overflow",
        "desbordamiento de buffer",
        "stack overflow vulnerability",
        "heap overflow",
        "use after free",
        "use-after-free",
        "memory corruption",
        "corrupcion de memoria",
        "out of bounds write",
        "out of bounds read",

        // Exposición de información
        "data breach",
        "exposicion de datos",
        "filtracion de datos",
        "data leak",
        "information disclosure",
        "divulgacion de informacion sensible"
    };

    public bool RequiresSecurityVerification(string normalizedQuery)
    {
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            return false;
        }

        foreach (string term in SecurityTerms)
        {
            string pattern =
                $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(term).Replace(@"\ ", @"\s+")}(?![\p{{L}}\p{{N}}])";

            if (Regex.IsMatch(
                normalizedQuery,
                pattern,
                RegexOptions.IgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
