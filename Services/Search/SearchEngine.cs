
using LocalAIHub.Models.Search;
using LocalAIHub.Services.SearchProviders;

namespace LocalAIHub.Services.Search;

public class SearchEngine
{
    private readonly ISearchProvider _searchProvider;
    private readonly SearchQueryPlanner _queryPlanner;
    private readonly SearchResultProcessor _resultProcessor;

    public SearchEngine(
        ISearchProvider searchProvider,
        SearchQueryPlanner queryPlanner,
        SearchResultProcessor resultProcessor)
    {
        _searchProvider = searchProvider
            ?? throw new ArgumentNullException(nameof(searchProvider));

        _queryPlanner = queryPlanner
            ?? throw new ArgumentNullException(nameof(queryPlanner));

        _resultProcessor = resultProcessor
            ?? throw new ArgumentNullException(nameof(resultProcessor));
    }

    public async Task<List<SearchResult>> SearchAsync(
        AuthorizedSearchExecution authorization,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authorization);

        SearchPlan plan = authorization.CreatePlanSnapshot();

        if (!plan.RequiresWebSearch)
        {
            throw new InvalidOperationException(
                "No se puede ejecutar un plan que no requiere búsqueda web.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (plan.Queries.Count == 0)
            return new List<SearchResult>();

        // Límites globales independientes de los valores del plan.
        int hardLimit = plan.RequiresSecurityVerification ? 3 : 2;

        int maximumQueries = Math.Min(
            Math.Min(plan.MaximumSearchQueries, authorization.MaximumQueries),
            hardLimit);

        if (maximumQueries <= 0)
            return new List<SearchResult>();

        var processedResults = new List<SearchResult>();
        int executedQueries = 0;

        System.Diagnostics.Debug.WriteLine(
            $"[SEARCH ENGINE] Plan autorizado. Presupuesto: {maximumQueries}");

        // El presupuesto se comparte entre todas las solicitudes.
        foreach (SearchRequest request in plan.Queries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (executedQueries >= maximumQueries)
                break;

            List<SearchRequest> plannedQueries = _queryPlanner.Plan(
                request,
                maximumQueries - executedQueries,
                plan.RequiresSecurityVerification);

            var collectedResults = new List<SearchResult>();

            foreach (SearchRequest plannedRequest in plannedQueries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (executedQueries >= maximumQueries)
                    break;

                executedQueries++;

                System.Diagnostics.Debug.WriteLine(
                    $"[SEARCH ENGINE] Ejecutando {executedQueries}/{maximumQueries}: {plannedRequest.Query}");

                List<SearchResult> results =
                    await _searchProvider.SearchAsync(
                        plannedRequest,
                        cancellationToken);

                collectedResults.AddRange(results);
            }

            if (collectedResults.Count > 0)
            {
                processedResults.AddRange(
                    _resultProcessor.Process(collectedResults, request));
            }
        }

        System.Diagnostics.Debug.WriteLine(
            $"[SEARCH ENGINE] Consultas ejecutadas: {executedQueries}");

        System.Diagnostics.Debug.WriteLine(
            $"[SEARCH ENGINE] Resultados procesados: {processedResults.Count}");

        return processedResults;
    }
}
