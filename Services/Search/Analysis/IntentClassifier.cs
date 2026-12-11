
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search.Analysis;

public class IntentClassifier
{
    public SearchIntent Classify(string normalizedQuery)
    {
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            throw new ArgumentException(
                "La consulta no puede estar vacía.",
                nameof(normalizedQuery));
        }

        // Noticias y actualidad.
        if (ContainsAny(normalizedQuery,
            "noticias",
            "ultimas noticias",
            "actualidad",
            "novedades recientes",
            "que paso hoy",
            "noticias de hoy",
            "breaking news"))
        {
            return SearchIntent.News;
        }

        // Investigación de productos.
        if (ContainsAny(normalizedQuery,
            "mejores productos",
            "mejor procesador",
            "mejor gpu",
            "mejor tarjeta grafica",
            "mejor ssd",
            "mejor monitor",
            "comparativa de productos",
            "recomendaciones de productos",
            "comprar",
            "precios"))
        {
            return SearchIntent.ProductResearch;
        }

        // Comparaciones.
        if (ContainsAny(normalizedQuery,
            "comparar",
            "comparacion",
            "diferencias entre",
            "diferencia entre",
            "versus",
            " vs ",
            "mejor que",
            "cual conviene",
            "pros y contras"))
        {
            return SearchIntent.Comparison;
        }

        // Documentación.
        if (ContainsAny(normalizedQuery,
            "documentacion oficial",
            "documentacion",
            "api reference",
            "referencia oficial",
            "manual oficial",
            "docs de"))
        {
            return SearchIntent.Documentation;
        }

        // Tutoriales.
        if (ContainsAny(normalizedQuery,
            "como hacer",
            "como instalar",
            "como configurar",
            "como implementar",
            "paso a paso",
            "tutorial",
            "guia",
            "ejemplo practico"))
        {
            return SearchIntent.Tutorial;
        }

        // Diagnóstico técnico.
        if (ContainsAny(normalizedQuery,
            "no funciona",
            "dejo de funcionar",
            "dejo de responder",
            "no inicia",
            "no arranca",
            "se cierra inesperadamente",
            "pantalla azul",
            "error al instalar",
            "error al ejecutar",
            "exception",
            "stack trace",
            "crash",
            "debug",
            "bug en"))
        {
            return SearchIntent.Troubleshooting;
        }

        // Desarrollo de software.
        if (ContainsAny(normalizedQuery,
            "desarrollar",
            "desarrollo de software",
            "crear una aplicacion",
            "crear una app",
            "crear una api",
            "crear un sistema",
            "programar",
            "implementar",
            "codigo fuente",
            "arquitectura de software",
            "frontend",
            "backend",
            "full stack"))
        {
            return SearchIntent.SoftwareDevelopment;
        }

        // Investigación histórica.
        if (ContainsAny(normalizedQuery,
            "historia de",
            "origen de",
            "cuando se creo",
            "cuando fue creado",
            "acontecimientos historicos",
            "historia del"))
        {
            return SearchIntent.HistoricalResearch;
        }

        // Investigación técnica.
        if (ContainsAny(normalizedQuery,
            "como funciona",
            "arquitectura",
            "especificaciones tecnicas",
            "rendimiento",
            "benchmark",
            "analisis tecnico",
            "investigacion tecnica",
            "protocolo",
            "compatibilidad"))
        {
            return SearchIntent.TechnicalResearch;
        }
        if (ContainsAny(
    normalizedQuery,
    "vulnerabilidad",
    "vulnerabilidades",
    "vulnerable",
    "cve",
    "exploit",
    "exploits",
    "security advisory",
    "aviso de seguridad",
    "parche de seguridad",
    "security vulnerability",
    "zero day",
    "zero-day",
    "inyeccion sql",
    "sql injection",
    "cross site scripting",
    "security breach"))
{
    return SearchIntent.TechnicalResearch;
}

        return SearchIntent.General;
    }

    private static bool ContainsAny(
        string text,
        params string[] terms)
    {
        return terms.Any(term =>
            text.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
