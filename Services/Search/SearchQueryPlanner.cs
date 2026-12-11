
using LocalAIHub.Models.Search;
using System.Text.RegularExpressions;

namespace LocalAIHub.Services.Search;

public class SearchQueryPlanner
{
    private const int MaximumQueries = 3;
    private const int MaximumNormalQueries = 2;

    public List<SearchRequest> Plan(
        SearchRequest request,
        int maximumQueries = MaximumQueries,
        bool securityVerification = false)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Query))
        {
            throw new ArgumentException(
                "La consulta no puede estar vacía.",
                nameof(request));
        }

        int effectiveMaximum = Math.Min(
            maximumQueries,
            securityVerification
                ? MaximumQueries
                : MaximumNormalQueries);

        if (effectiveMaximum <= 0)
            return new List<SearchRequest>();

        var queries = new List<SearchRequest>();

        string originalQuery = NormalizeQuery(request.Query);

        queries.Add(CloneRequest(
            request,
            originalQuery,
            request.Purpose));

        foreach (var additional in GetAdditionalQueries(
            request,
            originalQuery,
            securityVerification))
        {
            if (queries.Count >= effectiveMaximum)
                break;

            string normalizedQuery = NormalizeQuery(additional.Query);

            if (string.IsNullOrWhiteSpace(normalizedQuery))
                continue;

            bool alreadyExists = queries.Any(existing =>
                string.Equals(
                    existing.Query,
                    normalizedQuery,
                    StringComparison.OrdinalIgnoreCase));

            if (alreadyExists)
                continue;

            queries.Add(CloneRequest(
                request,
                normalizedQuery,
                additional.Purpose));
        }

        return queries;
    }

    private static IEnumerable<(string Query, string Purpose)>
        GetAdditionalQueries(
            SearchRequest request,
            string originalQuery,
            bool securityVerification)
    {
        // Las verificaciones de seguridad no deben generar
        // consultas técnicas genéricas.
        if (securityVerification)
        {
            yield break;
        }

        string technologies = ExtractTechnologies(originalQuery);

        string technicalContext = !string.IsNullOrWhiteSpace(technologies)
            ? technologies
            : string.Join(" ", new[]
            {
                request.Technology,
                request.TechnologyVersion
            }.Where(value => !string.IsNullOrWhiteSpace(value)));

        if (string.IsNullOrWhiteSpace(technicalContext))
            technicalContext = originalQuery;

        switch (request.Intent)
        {
            case SearchIntent.Documentation:

                yield return (
                    $"{technicalContext} official documentation authentication configuration",
                    "Encontrar documentación oficial y procedimientos de configuración."
                );

                yield return (
                    $"{technicalContext} API reference classes methods code examples",
                    "Encontrar referencias de API, clases, métodos y ejemplos de código."
                );

                break;

            case SearchIntent.SoftwareDevelopment:

                yield return (
                    $"{technicalContext} official documentation implementation",
                    "Investigar la implementación mediante documentación oficial."
                );

                yield return (
                    $"{technicalContext} code examples best practices GitHub",
                    "Encontrar implementaciones reales, ejemplos y buenas prácticas."
                );

                break;

            case SearchIntent.Troubleshooting:

                yield return (
                    $"{originalQuery} error cause official documentation",
                    "Identificar causas del problema y documentación oficial relacionada."
                );

                yield return (
                    $"{originalQuery} GitHub issues solved fix",
                    "Encontrar incidencias similares y soluciones comprobadas."
                );

                break;

            case SearchIntent.TechnicalResearch:

                yield return (
                    $"{technicalContext} technical specifications architecture documentation",
                    "Investigar arquitectura y especificaciones técnicas."
                );

                yield return (
                    $"{technicalContext} performance benchmarks compatibility limitations",
                    "Analizar rendimiento, compatibilidad y limitaciones."
                );

                break;

            case SearchIntent.Tutorial:

                yield return (
                    $"{originalQuery} step by step implementation guide",
                    "Encontrar guías detalladas de implementación."
                );

                yield return (
                    $"{technicalContext} practical code example complete project",
                    "Encontrar ejemplos prácticos y proyectos de referencia."
                );

                break;

            case SearchIntent.ProductResearch:

                yield return (
                    $"{originalQuery} technical specifications official manufacturer",
                    "Consultar especificaciones oficiales del producto."
                );

                yield return (
                    $"{originalQuery} independent benchmarks reviews testing",
                    "Encontrar pruebas y análisis independientes."
                );

                break;

            case SearchIntent.Comparison:

                yield return (
                    $"{originalQuery} technical differences advantages disadvantages",
                    "Comparar características y diferencias técnicas."
                );

                yield return (
                    $"{originalQuery} performance benchmarks compatibility use cases",
                    "Comparar rendimiento y escenarios de utilización."
                );

                break;

            case SearchIntent.HistoricalResearch:

                yield return (
                    $"{originalQuery} historical timeline primary sources",
                    "Investigar cronología y fuentes históricas."
                );

                break;

            case SearchIntent.News:
            case SearchIntent.General:
            default:
                break;
        }
    }

    private static string ExtractTechnologies(string query)
    {
        var patterns = new[]
        {
            @"ASP\.NET Core\s*\d+(?:\.\d+)?",
            @"\.NET\s*\d+(?:\.\d+)?",
            @"Angular\s*\d+(?:\.\d+)?",
            @"React\s*\d+(?:\.\d+)?",
            @"Vue(?:\.js)?\s*\d+(?:\.\d+)?",
            @"Node\.js\s*\d+(?:\.\d+)?",
            @"Python\s*\d+(?:\.\d+)?",
            @"Java\s*\d+(?:\.\d+)?",
            @"TypeScript\s*\d+(?:\.\d+)?",
            @"C#",
            @"SQL Server",
            @"PostgreSQL",
            @"MySQL",
            @"MongoDB",
            @"Docker",
            @"Kubernetes",
            @"JWT",
            @"Entity Framework Core"
        };

        var matches = new List<string>();

        foreach (string pattern in patterns)
        {
            foreach (Match match in Regex.Matches(
                query,
                pattern,
                RegexOptions.IgnoreCase))
            {
                if (!matches.Contains(
                    match.Value,
                    StringComparer.OrdinalIgnoreCase))
                {
                    matches.Add(match.Value);
                }
            }
        }

        return string.Join(" ", matches);
    }

    private static string NormalizeQuery(string query)
    {
        return Regex.Replace(
            query.Trim(),
            @"\s+",
            " ");
    }

    private static SearchRequest CloneRequest(
        SearchRequest original,
        string query,
        string purpose)
    {
        return new SearchRequest
        {
            Query = query,
            OriginalQuery = original.OriginalQuery,
            Intent = original.Intent,
            Purpose = purpose,
            MaxResults = original.MaxResults,
            Recency = original.Recency,
            Language = original.Language,
            Technology = original.Technology,
            TechnologyVersion = original.TechnologyVersion,
            PreferredDomains = new List<string>(
                original.PreferredDomains),
            ExcludedDomains = new List<string>(
                original.ExcludedDomains)
        };
    }
}
