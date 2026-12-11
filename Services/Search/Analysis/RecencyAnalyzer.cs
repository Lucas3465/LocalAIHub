
using System.Text.RegularExpressions;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search.Analysis;

public class RecencyAnalyzer
{
    private static readonly (SearchRecency Recency, string[] Terms)[] RecencyRules =
    {
        (
            SearchRecency.Day,
            new[]
            {
                "hoy",
                "today",
                "ahora",
                "actualmente",
                "actual",
                "actuales",
                "precio actual",
                "precios actuales",
                "cotizacion",
                "tipo de cambio",
                "valor actual",
                "valor del dolar",
                "valor del euro",
                "en tiempo real",
                "tiempo real",
                "ultimas 24 horas",
                "last 24 hours",
                "esta manana",
                "ayer",
                "disponibilidad actual",
                "disponible actualmente",
                "stock disponible"
            }
        ),
        (
            SearchRecency.Week,
            new[]
            {
                "esta semana",
                "ultimos dias",
                "ultimas noticias",
                "ultimas novedades",
                "recientemente",
                "reciente",
                "recientes",
                "latest",
                "recent",
                "recently",
                "this week"
            }
        ),
        (
            SearchRecency.Month,
            new[]
            {
                "este mes",
                "ultimos 30 dias",
                "last 30 days",
                "this month",
                "actualizado recientemente",
                "version mas reciente",
                "ultima version",
                "ultimas versiones",
                "ultima actualizacion",
                "ultimas actualizaciones",
                "changelog",
                "release notes",
                "ultima release",
                "ultimo parche",
                "ultimos parches",
                "actualizacion mas reciente"
            }
        ),
        (
            SearchRecency.Year,
            new[]
            {
                "este ano",
                "durante este ano",
                "this year",
                "ultimos 12 meses",
                "last 12 months"
            }
        )
    };

    public SearchRecency Analyze(string normalizedQuery)
    {
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            throw new ArgumentException(
                "La consulta no puede estar vacía.",
                nameof(normalizedQuery));
        }

        // Las referencias explícitas al presente tienen prioridad.
        if (ContainsAny(normalizedQuery, RecencyRules[0].Terms))
        {
            return SearchRecency.Day;
        }

        // Las expresiones temporales restantes se evalúan
        // por especificidad, priorizando la coincidencia más larga.
        SearchRecency detectedRecency = SearchRecency.Any;
        int longestMatch = 0;

        foreach (var rule in RecencyRules.Skip(1))
        {
            foreach (string term in rule.Terms)
            {
                string pattern = BuildPattern(term);

                Match match = Regex.Match(
                    normalizedQuery,
                    pattern,
                    RegexOptions.IgnoreCase);

                if (match.Success && match.Length > longestMatch)
                {
                    longestMatch = match.Length;
                    detectedRecency = rule.Recency;
                }
            }
        }

        return detectedRecency;
    }

    private static bool ContainsAny(string query, string[] terms)
    {
        return terms.Any(term =>
            Regex.IsMatch(
                query,
                BuildPattern(term),
                RegexOptions.IgnoreCase));
    }

    private static string BuildPattern(string term)
    {
        return $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(term).Replace(@"\ ", @"\s+")}(?![\p{{L}}\p{{N}}])";
    }
}
