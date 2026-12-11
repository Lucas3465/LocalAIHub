
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.IntelligentSearch;

public class SearchPlanValidator
{
    private const int AbsoluteMaximumQueries = 2;
    private const int MaximumQueryLength = 400;

    public SearchPlan Validate(SearchPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        plan.OriginalRequest = Normalize(plan.OriginalRequest, 2000);
        plan.Objective = Normalize(plan.Objective, 1000);
        plan.DecisionReason = Normalize(plan.DecisionReason, 1000);

        if (string.IsNullOrWhiteSpace(plan.OriginalRequest))
        {
            throw new ArgumentException(
                "El plan debe contener la solicitud original.");
        }

        // La verificación de seguridad debe conservar
        // un presupuesto suficiente para realizar búsquedas.
        if (plan.RequiresSecurityVerification)
        {
            plan.RequiresCurrentInformation = true;
            plan.RequiresWebSearch = true;
            plan.MaximumSearchQueries = Math.Clamp(
                plan.MaximumSearchQueries,
                1,
                3);
        }
        else
        {
            plan.MaximumSearchQueries = Math.Clamp(
                plan.MaximumSearchQueries,
                0,
                AbsoluteMaximumQueries);
        }

        plan.Queries ??= new List<SearchRequest>();

plan.Queries = plan.Queries
    .Where(q => q != null)
    .ToList();

foreach (SearchRequest query in plan.Queries)
{
    query.Query = Normalize(
        query.Query,
        MaximumQueryLength);
}

plan.Queries = plan.Queries
    .Where(q => !string.IsNullOrWhiteSpace(q.Query))
    .Take(plan.MaximumSearchQueries)
    .ToList();

        foreach (SearchRequest query in plan.Queries)
        {
            
            query.MaxResults = Math.Clamp(
                query.MaxResults,
                1,
                10);

            query.PreferredDomains ??= new List<string>();
            query.ExcludedDomains ??= new List<string>();

            query.PreferredDomains = query.PreferredDomains
                .Where(IsValidDomain)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToList();

            query.ExcludedDomains = query.ExcludedDomains
                .Where(IsValidDomain)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToList();
        }

        return plan;
    }

    private static string Normalize(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string normalized = value.Trim();

        return normalized.Length <= maximumLength
            ? normalized
            : normalized[..maximumLength];
    }

    private static bool IsValidDomain(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        string value = domain.Trim();

        return Uri.CheckHostName(value) == UriHostNameType.Dns
               && !value.Contains('/');
    }
}
