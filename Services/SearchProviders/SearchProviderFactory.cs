
using LocalAIHub.Models;
using LocalAIHub.Services.SearchProviders;

namespace LocalAIHub.Services;

public class SearchProviderFactory
{
    public ISearchProvider? Create(AppSettings settings)
    {
        if (settings == null)
            throw new ArgumentNullException(nameof(settings));

        string provider = settings.SearchProvider?.Trim() ?? "";

        if (provider.Equals(
                "Tavily",
                StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(settings.TavilyApiKey))
                return null;

            return new TavilySearchProvider(
                settings.TavilyApiKey
            );
        }

        if (provider.Equals(
                "SearXNG",
                StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(settings.SearXNGInstanceUrl))
                return null;

            return new SearXNGSearchProvider(
                settings.SearXNGInstanceUrl
            );
        }

        return null;
    }
}
