
using LocalAIHub.Models.Search;
using LocalAIHub.Services.SearchProviders;

namespace LocalAIHub.Services.Search;

public class SearchEngine
{
    private readonly ISearchProvider _searchProvider;
    private readonly SearchIntentAnalyzer _intentAnalyzer;
    private readonly SearchQueryPlanner _queryPlanner;
    private readonly SearchResultProcessor _resultProcessor;

    public SearchEngine(
        ISearchProvider searchProvider,
        SearchIntentAnalyzer intentAnalyzer,
        SearchQueryPlanner queryPlanner,
        SearchResultProcessor resultProcessor)
    {
        _searchProvider = searchProvider
            ?? throw new ArgumentNullException(nameof(searchProvider));

        _intentAnalyzer = intentAnalyzer
            ?? throw new ArgumentNullException(nameof(intentAnalyzer));

        _queryPlanner = queryPlanner
            ?? throw new ArgumentNullException(nameof(queryPlanner));

        _resultProcessor = resultProcessor
            ?? throw new ArgumentNullException(nameof(resultProcessor));
    }

    // Entrada sencilla: analiza automáticamente la consulta.
    public async Task<List<SearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        SearchRequest request = _intentAnalyzer.Analyze(query);

        return await SearchAsync(
            request,
            cancellationToken
        );
    }

    // Entrada avanzada: permite que un agente envíe
    // una solicitud previamente configurada.
    public async Task<List<SearchResult>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Query))
            throw new ArgumentException(
                "La consulta no puede estar vacía."
            );

        cancellationToken.ThrowIfCancellationRequested();

        // 1. Generar el plan de búsqueda.
        List<SearchRequest> plannedQueries =
            _queryPlanner.Plan(request);

            System.Diagnostics.Debug.WriteLine(
    $"[SEARCH ENGINE] Consulta original: {request.Query}"
);

System.Diagnostics.Debug.WriteLine(
    $"[SEARCH ENGINE] Intención detectada: {request.Intent}"
);

System.Diagnostics.Debug.WriteLine(
    $"[SEARCH ENGINE] Consultas planificadas: {plannedQueries.Count}"
);

foreach (var plannedRequest in plannedQueries)
{
    System.Diagnostics.Debug.WriteLine(
        $"[SEARCH ENGINE] Query: {plannedRequest.Query}"
    );
}

        var collectedResults = new List<SearchResult>();

        // 2. Ejecutar las consultas.
int queryNumber = 0;

foreach (SearchRequest plannedRequest in plannedQueries)
{
    cancellationToken.ThrowIfCancellationRequested();

    queryNumber++;

    System.Diagnostics.Debug.WriteLine(
        $"[SEARCH ENGINE] Ejecutando consulta {queryNumber}/{plannedQueries.Count}: {plannedRequest.Query}"
    );

    List<SearchResult> results =
        await _searchProvider.SearchAsync(
            plannedRequest,
            cancellationToken
        );

    System.Diagnostics.Debug.WriteLine(
        $"[SEARCH ENGINE] Consulta {queryNumber}: {results.Count} resultados recibidos."
    );

    collectedResults.AddRange(results);
}

System.Diagnostics.Debug.WriteLine(
    $"[SEARCH ENGINE] Total de resultados recopilados: {collectedResults.Count}"
);

        // 3. Procesar todos los resultados conjuntamente.
        return _resultProcessor.Process(
            collectedResults,
            request
        );
    }
}
