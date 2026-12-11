
using System.Text.RegularExpressions;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.Search.Analysis;

public class TechnologyDetector
{
    private sealed record TechnologyDefinition(
        string Name,
        string[] Aliases);

    private static readonly TechnologyDefinition[] Technologies =
    {
        new(".NET", new[] { ".net", "dotnet" }),
        new("ASP.NET Core", new[] { "asp.net core", "aspnet core" }),
        new("Angular", new[] { "angular" }),
        new("React", new[] { "react", "react.js", "reactjs" }),
        new("Vue.js", new[] { "vue.js", "vuejs" }),
        new("Node.js", new[] { "node.js", "nodejs" }),
        new("Next.js", new[] { "next.js", "nextjs" }),
        new("Nuxt", new[] { "nuxt", "nuxt.js" }),
        new("Python", new[] { "python" }),
        new("Java", new[] { "java" }),
        new("JavaScript", new[] { "javascript" }),
        new("TypeScript", new[] { "typescript" }),
        new("C#", new[] { "c#" }),
        new("C++", new[] { "c++" }),
        new("C", new[] { "lenguaje c" }),
        new("PHP", new[] { "php" }),
        new("Go", new[] { "go", "golang" }),
        new("Rust", new[] { "rust" }),
        new("Ruby", new[] { "ruby" }),
        new("Kotlin", new[] { "kotlin" }),
        new("Swift", new[] { "swift" }),
        new("Dart", new[] { "dart" }),
        new("Flutter", new[] { "flutter" }),
        new("Docker", new[] { "docker" }),
        new("Kubernetes", new[] { "kubernetes", "k8s" }),
        new("PostgreSQL", new[] { "postgresql", "postgres" }),
        new("MySQL", new[] { "mysql" }),
        new("SQL Server", new[] { "sql server", "mssql" }),
        new("MongoDB", new[] { "mongodb", "mongo db" }),
        new("Redis", new[] { "redis" }),
        new("SQLite", new[] { "sqlite" }),
        new("Oracle Database", new[] { "oracle database" }),
        new("Entity Framework Core", new[] { "entity framework core", "ef core" }),
        new("Spring Boot", new[] { "spring boot" }),
        new("Django", new[] { "django" }),
        new("FastAPI", new[] { "fastapi" }),
        new("Laravel", new[] { "laravel" }),
        new("Unity", new[] { "unity engine" }),
        new("Unreal Engine", new[] { "unreal engine" }),
        new("Godot", new[] { "godot engine" }),
        new("Linux", new[] { "linux" }),
        new("Windows", new[] { "windows" }),
        new("Ubuntu", new[] { "ubuntu" }),
        new("Debian", new[] { "debian" }),
        new("Arch Linux", new[] { "arch linux" }),
    };

    public void Detect(SearchRequest request, string normalizedQuery)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(normalizedQuery))
            return;

        var matches = Technologies
            .SelectMany(technology => technology.Aliases.Select(alias =>
                new
                {
                    Technology = technology,
                    Alias = alias
                }))
            .OrderByDescending(match => match.Alias.Length);

        foreach (var match in matches)
        {
            string pattern =
                $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(match.Alias).Replace(@"\ ", @"\s+")}(?![\p{{L}}\p{{N}}])";

            Match technologyMatch = Regex.Match(
                normalizedQuery,
                pattern,
                RegexOptions.IgnoreCase);

            if (!technologyMatch.Success)
                continue;

            request.Technology = match.Technology.Name;

            DetectVersion(
                request,
                normalizedQuery,
                technologyMatch.Index,
                technologyMatch.Length);

            return;
        }
    }

    private static void DetectVersion(
        SearchRequest request,
        string query,
        int technologyIndex,
        int technologyLength)
    {
        string remainingQuery = query[
            (technologyIndex + technologyLength)..];

        Match versionMatch = Regex.Match(
            remainingQuery,
            @"^\s*(?:version\s*|v\s*)?(\d+(?:\.\d+){0,3})(?![\p{L}\p{N}])",
            RegexOptions.IgnoreCase);

        if (versionMatch.Success)
        {
            request.TechnologyVersion = versionMatch.Groups[1].Value;
        }
    }
}
