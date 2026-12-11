
namespace LocalAIHub.Models.Search;

public sealed class AuthorizedSearchExecution
{
    private readonly SearchPlan _plan;
    private readonly int _maximumQueries;
    private readonly string _originalRequest;

    internal AuthorizedSearchExecution(
        SearchPlan plan,
        int maximumQueries)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (maximumQueries <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumQueries));
        }

        _plan = ClonePlan(plan);
        int absoluteMaximum = _plan.RequiresSecurityVerification ? 3 : 2;

_maximumQueries = Math.Min(
    maximumQueries,
    absoluteMaximum);
        _originalRequest = _plan.OriginalRequest;
    }

    internal int MaximumQueries => _maximumQueries;

    internal string OriginalRequest => _originalRequest;

    internal SearchPlan CreatePlanSnapshot()
    {
        return ClonePlan(_plan);
    }

    private static SearchPlan ClonePlan(SearchPlan source)
    {
        return new SearchPlan
        {
            OriginalRequest = source.OriginalRequest,
            Objective = source.Objective,
            Intent = source.Intent,
            RequiresWebSearch = source.RequiresWebSearch,
            DecisionReason = source.DecisionReason,
            Technology = source.Technology,
            TechnologyVersion = source.TechnologyVersion,
            RequiresCurrentInformation = source.RequiresCurrentInformation,
            RequiresSecurityVerification = source.RequiresSecurityVerification,
            MaximumSearchQueries = source.MaximumSearchQueries,
            Origin = source.Origin,

            Queries = source.Queries.Select(CloneRequest).ToList()
        };
    }

    private static SearchRequest CloneRequest(SearchRequest source)
    {
        return new SearchRequest
        {
            Query = source.Query,
            OriginalQuery = source.OriginalQuery,
            Intent = source.Intent,
            Purpose = source.Purpose,
            MaxResults = source.MaxResults,
            Recency = source.Recency,
            Language = source.Language,
            PreferredDomains = source.PreferredDomains.ToList(),
            ExcludedDomains = source.ExcludedDomains.ToList(),
            Technology = source.Technology,
            TechnologyVersion = source.TechnologyVersion
        };
    }
}
