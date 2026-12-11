
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search.Analysis;

public class SearchContextAnalyzer
{
    private readonly QueryNormalizer _normalizer;
    private readonly IntentClassifier _intentClassifier;
    private readonly TechnologyDetector _technologyDetector;
    private readonly RecencyAnalyzer _recencyAnalyzer;
    private readonly SecurityQueryDetector _securityDetector;

    public SearchContextAnalyzer(
        QueryNormalizer normalizer,
        IntentClassifier intentClassifier,
        TechnologyDetector technologyDetector,
        RecencyAnalyzer recencyAnalyzer,
        SecurityQueryDetector securityDetector)
    {
        _normalizer = normalizer;
        _intentClassifier = intentClassifier;
        _technologyDetector = technologyDetector;
        _recencyAnalyzer = recencyAnalyzer;
        _securityDetector = securityDetector;
    }

    public SearchContextAnalysis Analyze(string userRequest)
    {
        if (string.IsNullOrWhiteSpace(userRequest))
        {
            throw new ArgumentException(
                "La consulta no puede estar vacía.",
                nameof(userRequest));
        }

        string normalizedQuery = _normalizer.Normalize(userRequest);

        var searchRequest = new SearchRequest
        {
            Query = normalizedQuery,
            OriginalQuery = userRequest,
            Intent = _intentClassifier.Classify(normalizedQuery),
            Recency = _recencyAnalyzer.Analyze(normalizedQuery)
        };

        _technologyDetector.Detect(searchRequest, normalizedQuery);

        bool requiresSecurityVerification =
            _securityDetector.RequiresSecurityVerification(normalizedQuery);

        return new SearchContextAnalysis
        {
            OriginalRequest = userRequest,
            NormalizedQuery = normalizedQuery,
            SearchRequest = searchRequest,
            RequiresSecurityVerification = requiresSecurityVerification
        };
    }
}

public class SearchContextAnalysis
{
    public string OriginalRequest { get; set; } = "";

    public string NormalizedQuery { get; set; } = "";

    public SearchRequest SearchRequest { get; set; } = new();

    public bool RequiresSecurityVerification { get; set; }
}
