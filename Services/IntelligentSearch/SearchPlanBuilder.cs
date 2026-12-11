
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Services.IntelligentSearch;

public class SearchPlanBuilder
{
    private readonly SearchContextAnalyzer _contextAnalyzer;

    public SearchPlanBuilder(SearchContextAnalyzer contextAnalyzer)
    {
        _contextAnalyzer = contextAnalyzer
            ?? throw new ArgumentNullException(nameof(contextAnalyzer));
    }

    public SearchPlan Build(string userRequest)
    {
        if (string.IsNullOrWhiteSpace(userRequest))
        {
            throw new ArgumentException(
                "La consulta no puede estar vacía.",
                nameof(userRequest));
        }

        SearchContextAnalysis analysis = _contextAnalyzer.Analyze(userRequest);
        SearchRequest request = analysis.SearchRequest;

        bool securityVerification = analysis.RequiresSecurityVerification;

        bool requiresCurrentInformation =
            securityVerification ||
            request.Recency != SearchRecency.Any ||
            request.Intent == SearchIntent.News;

        bool requiresWebSearch =
            securityVerification ||
            requiresCurrentInformation ||
            request.Intent is
                SearchIntent.Troubleshooting or
                SearchIntent.Comparison or
                SearchIntent.Tutorial or
                SearchIntent.Documentation or
                SearchIntent.ProductResearch or
                SearchIntent.HistoricalResearch or
                SearchIntent.TechnicalResearch;

        int maximumQueries = securityVerification ? 3 : 2;

        var plan = new SearchPlan
        {
            OriginalRequest = userRequest,
            Objective = string.IsNullOrWhiteSpace(request.Purpose)
                ? request.Intent.ToString()
                : request.Purpose,
            Intent = request.Intent,
            RequiresWebSearch = requiresWebSearch,
            RequiresCurrentInformation = requiresCurrentInformation,
            RequiresSecurityVerification = securityVerification,
            Technology = request.Technology,
            TechnologyVersion = request.TechnologyVersion,
            MaximumSearchQueries = maximumQueries,
            Origin = SearchPlanOrigin.Host,
            DecisionReason = requiresWebSearch
                ? "La intención, recencia o naturaleza de la consulta requiere información externa."
                : "Los recursos locales pueden ser suficientes para resolver inicialmente la consulta."
        };

        request.MaxResults = 5;
        plan.Queries.Add(request);

        return plan;
    }
}
