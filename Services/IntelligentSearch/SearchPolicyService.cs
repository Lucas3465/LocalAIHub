
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Services.IntelligentSearch;

public class SearchPolicyService
{
    private const int MaximumAllowedQueries = 2;
    private const int MaximumSecurityQueries = 3;

    private readonly QueryNormalizer _normalizer;
    private readonly SecurityQueryDetector _securityDetector;

    public SearchPolicyService(
        QueryNormalizer normalizer,
        SecurityQueryDetector securityDetector)
    {
        _normalizer = normalizer
            ?? throw new ArgumentNullException(nameof(normalizer));

        _securityDetector = securityDetector
            ?? throw new ArgumentNullException(nameof(securityDetector));
    }

    public SearchDecision Evaluate(
        SearchContext context,
        SearchPlan plan)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(plan);

        // Verificar nuevamente la solicitud original.
        bool requestRequiresSecurity = false;

        if (!string.IsNullOrWhiteSpace(context.UserRequest))
        {
            string normalizedRequest =
                _normalizer.Normalize(context.UserRequest);

            requestRequiresSecurity =
                _securityDetector.RequiresSecurityVerification(
                    normalizedRequest);
        }

        // La solicitud original tiene prioridad sobre el plan.
        bool requiresSecurity =
            requestRequiresSecurity ||
            plan.RequiresSecurityVerification;

        bool requiresCurrentInformation =
            requiresSecurity ||
            plan.RequiresCurrentInformation;

        bool requiresWebSearch =
            requiresCurrentInformation ||
            plan.RequiresWebSearch;

        int maximumQueries = requiresSecurity
            ? Math.Clamp(
                plan.MaximumSearchQueries,
                1,
                MaximumSecurityQueries)
            : Math.Clamp(
                plan.MaximumSearchQueries,
                0,
                MaximumAllowedQueries);

        var decision = new SearchDecision
        {
            RequiresSecurityVerification = requiresSecurity,
            UseLocalResources = true,
            RequiresCurrentInformation = requiresCurrentInformation,
            MaximumSearchQueries = maximumQueries
        };

        if (requiresSecurity)
        {
            decision.Restrictions.Add(
                "La consulta requiere verificación de seguridad con fuentes actuales.");

            decision.Restrictions.Add(
                "No presentar vulnerabilidades ni recomendaciones de seguridad sin evidencia verificable.");
        }

        if (context.StrictOfflineMode)
        {
            return DenyWebSearch(
                decision,
                "El modo sin conexión está activado.",
                requiresCurrentInformation);
        }

        if (!context.WebSearchEnabled)
        {
            return DenyWebSearch(
                decision,
                "La búsqueda web está deshabilitada en la configuración.",
                requiresCurrentInformation);
        }

        if (requiresWebSearch && !context.HasSearchProvider)
        {
            return DenyWebSearch(
                decision,
                "No hay un proveedor de búsqueda web disponible.",
                requiresCurrentInformation);
        }

        // No autorizar búsquedas sin consultas ejecutables.
        if (requiresWebSearch &&
            (maximumQueries <= 0 ||
             plan.Queries is null ||
             plan.Queries.Count == 0))
        {
            decision.MaximumSearchQueries = 0;

            return DenyWebSearch(
                decision,
                "El plan no contiene consultas válidas para ejecutar.",
                requiresCurrentInformation);
        }

        decision.AllowWebSearch = requiresWebSearch;
        decision.CanProceedOffline = !requiresCurrentInformation;

        decision.Reason = requiresWebSearch
            ? "La consulta requiere información externa y la búsqueda está permitida."
            : "Los recursos locales son suficientes según el análisis inicial.";

        return decision;
    }

    private static SearchDecision DenyWebSearch(
        SearchDecision decision,
        string reason,
        bool requiresCurrentInformation)
    {
        decision.AllowWebSearch = false;
        decision.CanProceedOffline = !requiresCurrentInformation;
        decision.Reason = reason;

        if (requiresCurrentInformation)
        {
            decision.RequiresUserNotice = true;
            decision.UserNotice =
                "No se pudo verificar información actualizada. "
                + "La respuesta podría estar incompleta o desactualizada.";
        }

        return decision;
    }
}
