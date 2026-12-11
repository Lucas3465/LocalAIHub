
using System.Globalization;
using System.Text;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search;

public class SearchIntentAnalyzer
{

    
   public SearchRequest Analyze(string query)
{
    if (string.IsNullOrWhiteSpace(query))
        throw new ArgumentException(
            "La consulta no puede estar vacía.",
            nameof(query)
        );

    string normalized = Normalize(query);

    SearchIntent intent = DetectIntent(normalized);

    var request = new SearchRequest
    {
        Query = query.Trim(),
        OriginalQuery = query.Trim(),
        Intent = intent,
        Purpose = GetPurpose(intent),
        MaxResults = GetMaxResults(intent),
        Recency = GetRecency(normalized, intent)
    };

    DetectTechnologyAndVersion(request, normalized);

    System.Diagnostics.Debug.WriteLine(
    $"[SEARCH ANALYZER] Intent: {request.Intent} | " +
    $"Technology: {request.Technology} | " +
    $"Version: {request.TechnologyVersion}"
);

    return request;
}

private static void DetectTechnologyAndVersion(
    SearchRequest request,
    string normalizedQuery)
{
    var technologies = new Dictionary<string, string[]>
    {
        ["ASP.NET Core"] = new[] { "asp.net core", "aspnet core" },
        [".NET"] = new[] { ".net", "dotnet" },
        ["Angular"] = new[] { "angular" },
        ["React"] = new[] { "react" },
        ["Vue"] = new[] { "vue.js", "vuejs", "vue" },
        ["Node.js"] = new[] { "node.js", "nodejs" },
        ["Python"] = new[] { "python" },
        ["Java"] = new[] { "java" },
        ["TypeScript"] = new[] { "typescript" },
        ["JavaScript"] = new[] { "javascript" },
        ["C#"] = new[] { "c#" },
        ["Docker"] = new[] { "docker" },
        ["Kubernetes"] = new[] { "kubernetes" },
        ["PostgreSQL"] = new[] { "postgresql", "postgres" },
        ["MySQL"] = new[] { "mysql" },
        ["MongoDB"] = new[] { "mongodb" }
    };

    foreach (var technology in technologies)
    {
        string? matchedName = technology.Value
            .OrderByDescending(name => name.Length)
            .FirstOrDefault(name =>
                normalizedQuery.Contains(
                    name,
                    StringComparison.OrdinalIgnoreCase
                )
            );

        if (matchedName == null)
            continue;

        request.Technology = technology.Key;

        string escapedTechnology = System.Text.RegularExpressions.Regex
    .Escape(matchedName)
    .Replace(@"\ ", @"\s+");

var versionMatch = System.Text.RegularExpressions.Regex.Match(
    normalizedQuery,
    $@"{escapedTechnology}\s*(?:version\s*)?v?\s*(\d+(?:\.\d+){{0,2}})",
    System.Text.RegularExpressions.RegexOptions.IgnoreCase
);

        if (versionMatch.Success)
            request.TechnologyVersion = versionMatch.Groups[1].Value;

        return;
    }
}



    private static SearchIntent DetectIntent(string query)
    {
        // Noticias y actualidad.
        if (ContainsAny(query,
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

        // Problemas y errores técnicos.
        if (ContainsAny(query,
            "error",
            "solucionar",
            "solucion",
            "corregir",
            "arreglar",
            "no funciona",
            "falla",
            "problema",
            "exception",
            "crash",
            "bug",
            "debug",
            "fix"))
        {
            return SearchIntent.Troubleshooting;
        }

        // Comparaciones.
        if (ContainsAny(query,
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

        // Tutoriales y procedimientos.
        if (ContainsAny(query,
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

        // Documentación oficial y referencias.
        if (ContainsAny(query,
            "documentacion",
            "documentacion oficial",
            "api reference",
            "referencia oficial",
            "manual oficial",
            "docs de"))
        {
            return SearchIntent.Documentation;
        }

        // Desarrollo de software.
        if (ContainsAny(query,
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

        // Investigación de productos.
        if (ContainsAny(query,
            "mejores productos",
            "mejor procesador",
            "mejor gpu",
            "mejor tarjeta grafica",
            "mejor ssd",
            "mejor monitor",
            "precio",
            "precios",
            "comprar",
            "recomendaciones de productos",
            "comparativa de productos"))
        {
            return SearchIntent.ProductResearch;
        }

        // Información histórica.
        if (ContainsAny(query,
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
        if (ContainsAny(query,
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

        return SearchIntent.General;
    }

    private static SearchRecency GetRecency(
        string query,
        SearchIntent intent)
    {
        if (ContainsAny(query,
            "hoy",
            "ahora",
            "ultima hora",
            "en tiempo real",
            "ultimas noticias",
            "noticias de hoy",
            "esta semana"))
        {
            return SearchRecency.Week;
        }

        if (intent == SearchIntent.News)
            return SearchRecency.Month;

        return SearchRecency.Any;
    }

    private static int GetMaxResults(SearchIntent intent)
    {
        return intent switch
        {
            SearchIntent.News => 10,
            SearchIntent.TechnicalResearch => 10,
            SearchIntent.Documentation => 8,
            SearchIntent.Troubleshooting => 8,
            SearchIntent.Tutorial => 8,
            SearchIntent.Comparison => 10,
            SearchIntent.SoftwareDevelopment => 10,
            SearchIntent.ProductResearch => 10,
            SearchIntent.HistoricalResearch => 8,
            _ => 5
        };
    }

    private static string GetPurpose(SearchIntent intent)
    {
        return intent switch
        {
            SearchIntent.News =>
                "Encontrar información periodística reciente.",

            SearchIntent.TechnicalResearch =>
                "Investigar información técnica y especializada.",

            SearchIntent.Documentation =>
                "Encontrar documentación técnica y referencias oficiales.",

            SearchIntent.Troubleshooting =>
                "Encontrar soluciones y diagnósticos para el problema.",

            SearchIntent.Tutorial =>
                "Encontrar instrucciones y procedimientos prácticos.",

            SearchIntent.Comparison =>
                "Obtener información para comparar las alternativas.",

            SearchIntent.SoftwareDevelopment =>
                "Investigar tecnologías, herramientas y soluciones de desarrollo.",

            SearchIntent.ProductResearch =>
                "Investigar características y alternativas de productos.",

            SearchIntent.HistoricalResearch =>
                "Investigar antecedentes e información histórica.",

            _ =>
                "Obtener información general sobre la consulta."
        };
    }

    private static bool ContainsAny(
        string text,
        params string[] terms)
    {
        return terms.Any(term =>
            text.Contains(term, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static string Normalize(string value)
    {
        string normalized = value
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder();

        foreach (char character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) !=
                UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder
            .ToString()
            .Normalize(NormalizationForm.FormC);
    }
}
