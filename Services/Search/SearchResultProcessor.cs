
using System.Net;
using System.Text.RegularExpressions;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search;

public class SearchResultProcessor
{
    private static readonly HashSet<string> OfficialDomains =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "microsoft.com",
            "dotnet.microsoft.com",
            "angular.dev",
            "react.dev",
            "vuejs.org",
            "nodejs.org",
            "python.org",
            "docs.python.org",
            "typescriptlang.org",
            "developer.mozilla.org",
            "mozilla.org",
            "github.com",
            "docker.com",
            "kubernetes.io",
            "postgresql.org",
            "mysql.com",
            "oracle.com",
            "java.com",
            "openjdk.org",
            "learn.microsoft.com"
        };

    public List<SearchResult> Process(
        IEnumerable<SearchResult> input,
        SearchRequest request)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));

        if (request == null)
            throw new ArgumentNullException(nameof(request));

        var results = input
            .Where(result =>
                result != null &&
                !string.IsNullOrWhiteSpace(result.Url))
            .Select(NormalizeResult)
            .Where(result =>
                !IsExcludedDomain(result.Url, request))
            .ToList();

        // Eliminar duplicados por URL.
        var uniqueResults = new Dictionary<string, SearchResult>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var result in results)
        {
            string key = GetCanonicalUrl(result.Url);

            if (string.IsNullOrWhiteSpace(key))
                continue;

            if (uniqueResults.TryGetValue(key, out var existing))
            {
                MergeResults(existing, result);
            }
            else
            {
                uniqueResults[key] = result;
            }
        }

        // Ranking contextual.
        var rankedResults = uniqueResults.Values
            .Select(result => new
            {
                Result = result,
                Relevance = CalculateRelevance(result, request)
            })
            .OrderByDescending(item => item.Relevance)
            .ThenByDescending(item =>
                item.Result.PublishedDate ?? DateTimeOffset.MinValue)
            .Select(item => item.Result)
            .ToList();

        int maxResults = Math.Clamp(
            request.MaxResults,
            1,
            50
        );

        return rankedResults
            .Take(maxResults)
            .ToList();
    }

    private static SearchResult NormalizeResult(
        SearchResult result)
    {
        return new SearchResult
        {
            Title = CleanText(result.Title),
            Url = result.Url.Trim(),
            Content = CleanText(result.Content),
            PublishedDate = result.PublishedDate,
            Score = result.Score,
            ProviderName = result.ProviderName?.Trim() ?? "",
            Engine = result.Engine?.Trim(),
            Category = result.Category?.Trim()
        };
    }

    private static void MergeResults(
        SearchResult existing,
        SearchResult incoming)
    {
        if (incoming.Content.Length > existing.Content.Length)
            existing.Content = incoming.Content;

        if (string.IsNullOrWhiteSpace(existing.Title) &&
            !string.IsNullOrWhiteSpace(incoming.Title))
        {
            existing.Title = incoming.Title;
        }

        if (incoming.PublishedDate.HasValue &&
            (!existing.PublishedDate.HasValue ||
             incoming.PublishedDate > existing.PublishedDate))
        {
            existing.PublishedDate = incoming.PublishedDate;
        }

        if (!existing.Score.HasValue)
            existing.Score = incoming.Score;

        existing.ProviderName = MergeNames(
            existing.ProviderName,
            incoming.ProviderName
        );

        existing.Engine = MergeNames(
            existing.Engine ?? "",
            incoming.Engine ?? ""
        );

        if (string.IsNullOrWhiteSpace(existing.Category))
            existing.Category = incoming.Category;
    }

    private static string MergeNames(
        string first,
        string second)
    {
        var names = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (string name in new[] { first, second })
        {
            if (string.IsNullOrWhiteSpace(name))
                continue;

            foreach (string part in name.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries))
            {
                names.Add(part);
            }
        }

        return string.Join(", ", names);
    }

    private static double CalculateRelevance(
        SearchResult result,
        SearchRequest request)
    {
        var terms = GetSearchTerms(request.Query);

        if (terms.Count == 0)
            return 0;

        string title = result.Title.ToLowerInvariant();
        string content = result.Content.ToLowerInvariant();

        double score = 0;

        // 1. Coincidencia de términos.
        int titleMatches = 0;

        foreach (string term in terms)
        {
            if (title.Contains(term))
            {
                score += 4;
                titleMatches++;
            }

            if (content.Contains(term))
                score += 1;
        }

        // 2. Cobertura de términos en el título.
        score += (double)titleMatches / terms.Count * 6;

        // 3. Coincidencia de la consulta completa.
        string normalizedQuery = request.Query
            .Trim()
            .ToLowerInvariant();

        if (normalizedQuery.Length > 0)
        {
            if (title.Contains(normalizedQuery))
                score += 8;

            if (content.Contains(normalizedQuery))
                score += 3;
        }

        // 4. Relevancia contextual del dominio.
        score += CalculateDomainRelevance(
            result,
            request
        );

        // 5. Actualidad.
score += CalculateFreshness(
    result,
    request
);

// 6. Compatibilidad de versiones.
score += CalculateVersionRelevance(
    result,
    request
);

return score;
    }


    private static double CalculateVersionRelevance(
    SearchResult result,
    SearchRequest request)
{
    if (string.IsNullOrWhiteSpace(request.Technology) ||
        string.IsNullOrWhiteSpace(request.TechnologyVersion))
    {
        return 0;
    }

    // Primero revisamos título y URL, que son las señales
    // más fiables para identificar la versión de una página.
    string primaryText = $"{result.Title} {result.Url}";

    string? detectedVersion = DetectTechnologyVersion(
        primaryText,
        request.Technology
    );

    // Si no hay información de versión en título o URL,
    // utilizamos el contenido como fuente secundaria.
    if (detectedVersion == null)
    {
        detectedVersion = DetectTechnologyVersion(
            result.Content,
            request.Technology
        );
    }

    // No penalizamos documentación sin versión identificable.
    if (detectedVersion == null)
        return 0;

    string requestedVersion = NormalizeVersion(
        request.TechnologyVersion
    );

    string resultVersion = NormalizeVersion(
        detectedVersion
    );

    if (requestedVersion == resultVersion)
        return 12;

    return -15;
}

private static string? DetectTechnologyVersion(
    string text,
    string technology)
{
    if (string.IsNullOrWhiteSpace(text) ||
        string.IsNullOrWhiteSpace(technology))
    {
        return null;
    }

    string[] aliases = technology.ToLowerInvariant() switch
    {
        "asp.net core" => new[]
        {
            @"asp\.net\s*core",
            @"aspnet\s*core"
        },

        ".net" => new[]
        {
            @"(?<!asp)\.net",
            @"dotnet"
        },

        "angular" => new[]
        {
            @"angular"
        },

        "react" => new[]
        {
            @"react"
        },

        "vue" => new[]
        {
            @"vue(?:\.js)?",
            @"vuejs"
        },

        "node.js" => new[]
        {
            @"node\.js",
            @"nodejs"
        },

        "python" => new[]
        {
            @"python"
        },

        "java" => new[]
        {
            @"java"
        },

        "typescript" => new[]
        {
            @"typescript"
        },

        _ => new[]
        {
            Regex.Escape(technology)
        }
    };

    foreach (string alias in aliases)
    {
        // Tecnología seguida de versión:
        // Angular 20, Python 3.14, ASP.NET Core 10.
        Match match = Regex.Match(
            text,
            $@"(?<![\w])(?:{alias})(?![\w])\s*(?:version\s*)?v?(\d+(?:\.\d+){{0,2}})",
            RegexOptions.IgnoreCase
        );

        if (match.Success)
            return match.Groups[1].Value;
    }

    // Caso particular de Microsoft Learn:
    // ?view=aspnetcore-11.0
    if (technology.Equals(
        "ASP.NET Core",
        StringComparison.OrdinalIgnoreCase))
    {
        Match match = Regex.Match(
            text,
            @"view=aspnetcore-(\d+(?:\.\d+){0,2})",
            RegexOptions.IgnoreCase
        );

        if (match.Success)
            return match.Groups[1].Value;
    }

    return null;
}

private static string NormalizeVersion(string version)
{
    string[] parts = version.Split('.');

    int last = parts.Length - 1;

    while (last > 0 && parts[last] == "0")
        last--;

    return string.Join(".", parts.Take(last + 1));
}

    private static double CalculateDomainRelevance(
        SearchResult result,
        SearchRequest request)
    {
        string host = GetHost(result.Url);

        if (string.IsNullOrWhiteSpace(host))
            return 0;

        double score = 0;

        // Los dominios preferidos reciben prioridad.
        if (request.PreferredDomains?.Any(domain =>
            MatchesDomain(host, domain)) == true)
        {
            score += 15;
        }

        bool official = IsOfficialDomain(host);
        bool documentationSite =
            host.StartsWith("docs.", StringComparison.OrdinalIgnoreCase) ||
            host.StartsWith("developer.", StringComparison.OrdinalIgnoreCase) ||
            host.StartsWith("learn.", StringComparison.OrdinalIgnoreCase);

        bool github = MatchesDomain(host, "github.com");

        string path = GetPath(result.Url).ToLowerInvariant();

        switch (request.Intent)
        {
            case SearchIntent.Documentation:
                if (official)
                    score += 12;

                if (documentationSite)
                    score += 5;

                if (github && path.Contains("/docs"))
                    score += 4;
                break;

            case SearchIntent.SoftwareDevelopment:
                if (official)
                    score += 8;

                if (github)
                    score += 7;

                if (path.Contains("/issues/"))
                    score += 2;
                break;

            case SearchIntent.Troubleshooting:
                if (official)
                    score += 6;

                if (github && path.Contains("/issues/"))
                    score += 9;

                if (MatchesDomain(host, "stackoverflow.com"))
                    score += 7;
                break;

            case SearchIntent.TechnicalResearch:
                if (official)
                    score += 7;

                if (github)
                    score += 4;
                break;

            case SearchIntent.Tutorial:
                if (official)
                    score += 5;

                if (github)
                    score += 4;
                break;

            case SearchIntent.ProductResearch:
                if (official)
                    score += 5;
                break;

            case SearchIntent.News:
                if (result.PublishedDate.HasValue)
                    score += 2;
                break;
        }

        return score;
    }

    private static double CalculateFreshness(
        SearchResult result,
        SearchRequest request)
    {
        if (!result.PublishedDate.HasValue ||
            request.Recency == SearchRecency.Any)
        {
            return 0;
        }

        double ageDays = (
            DateTimeOffset.UtcNow -
            result.PublishedDate.Value
        ).TotalDays;

        if (ageDays < 0)
            return 0;

        double maximumAge = request.Recency switch
        {
            SearchRecency.Day => 1,
            SearchRecency.Week => 7,
            SearchRecency.Month => 30,
            SearchRecency.Year => 365,
            _ => double.MaxValue
        };

        return ageDays <= maximumAge ? 7 : -3;
    }

    private static bool IsOfficialDomain(string host)
    {
        return OfficialDomains.Any(domain =>
            MatchesDomain(host, domain));
    }

    private static bool IsExcludedDomain(
        string url,
        SearchRequest request)
    {
        string host = GetHost(url);

        if (string.IsNullOrWhiteSpace(host))
            return true;

        return request.ExcludedDomains?.Any(domain =>
            MatchesDomain(host, domain)) == true;
    }

    private static bool MatchesDomain(
        string host,
        string domain)
    {
        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(domain))
        {
            return false;
        }

        domain = domain.Trim();

        if (Uri.TryCreate(
            domain,
            UriKind.Absolute,
            out var domainUri))
        {
            domain = domainUri.Host;
        }

        domain = domain
            .Trim()
            .TrimStart('.');

        if (domain.StartsWith(
            "www.",
            StringComparison.OrdinalIgnoreCase))
        {
            domain = domain[4..];
        }

        return host.Equals(
                   domain,
                   StringComparison.OrdinalIgnoreCase) ||
               host.EndsWith(
                   "." + domain,
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string GetHost(string url)
    {
        if (!Uri.TryCreate(
            url,
            UriKind.Absolute,
            out var uri))
        {
            return "";
        }

        return uri.Host.StartsWith(
            "www.",
            StringComparison.OrdinalIgnoreCase)
            ? uri.Host[4..]
            : uri.Host;
    }

    private static string GetPath(string url)
    {
        return Uri.TryCreate(
            url,
            UriKind.Absolute,
            out var uri)
            ? uri.AbsolutePath
            : "";
    }

    private static HashSet<string> GetSearchTerms(
        string query)
    {
        string[] ignoredWords =
        {
            "de", "la", "el", "los", "las",
            "un", "una", "unos", "unas",
            "y", "o", "en", "con", "por",
            "para", "del", "al", "que",
            "como", "sobre", "entre", "the",
            "and", "for", "with", "from"
        };

        return Regex.Split(
                query.ToLowerInvariant(),
                @"[^\p{L}\p{N}]+"
            )
            .Where(term =>
                term.Length >= 2 &&
                !ignoredWords.Contains(term))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static string CleanText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        string decoded = WebUtility.HtmlDecode(value);

        return Regex.Replace(
            decoded,
            @"\s+",
            " "
        ).Trim();
    }

    private static string GetCanonicalUrl(string url)
    {
        if (!Uri.TryCreate(
            url,
            UriKind.Absolute,
            out var uri))
        {
            return "";
        }

        if (uri.Scheme != Uri.UriSchemeHttp &&
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return "";
        }

        var builder = new UriBuilder(uri)
        {
            Host = uri.Host.StartsWith(
                "www.",
                StringComparison.OrdinalIgnoreCase)
                ? uri.Host[4..]
                : uri.Host,
            Fragment = ""
        };

        var queryParameters = uri.Query
            .TrimStart('?')
            .Split(
                '&',
                StringSplitOptions.RemoveEmptyEntries
            )
            .Where(parameter =>
            {
                string name = parameter.Split('=')[0];

                return !name.StartsWith(
                           "utm_",
                           StringComparison.OrdinalIgnoreCase) &&
                       !name.Equals(
                           "fbclid",
                           StringComparison.OrdinalIgnoreCase) &&
                       !name.Equals(
                           "gclid",
                           StringComparison.OrdinalIgnoreCase);
            });

        builder.Query = string.Join("&", queryParameters);

        string path = builder.Path.TrimEnd('/');

        builder.Path = string.IsNullOrEmpty(path)
            ? "/"
            : path;

        return builder.Uri
            .GetComponents(
                UriComponents.HttpRequestUrl,
                UriFormat.SafeUnescaped
            )
            .TrimEnd('/');
    }
}
