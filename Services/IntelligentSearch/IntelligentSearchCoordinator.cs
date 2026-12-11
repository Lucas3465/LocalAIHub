
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.IntelligentSearch;

public class IntelligentSearchCoordinator
{
    private readonly SearchPlanningService _planningService;
    private readonly SearchPolicyService _policyService;

    public IntelligentSearchCoordinator(
        SearchPlanningService planningService,
        SearchPolicyService policyService)
    {
        _planningService = planningService
            ?? throw new ArgumentNullException(nameof(planningService));

        _policyService = policyService
            ?? throw new ArgumentNullException(nameof(policyService));
    }

    public SearchExecutionResult Prepare(SearchContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        SearchPlan plan = _planningService.CreatePlan(context.UserRequest);

        SearchDecision decision = _policyService.Evaluate(context, plan);

        // Sincronizar el plan con los requisitos efectivos
        // determinados por la política.
        plan.RequiresSecurityVerification =
            decision.RequiresSecurityVerification;

        plan.RequiresCurrentInformation =
            decision.RequiresCurrentInformation;

        if (decision.RequiresCurrentInformation)
        {
            plan.RequiresWebSearch = true;
        }

        SearchExecutionStatus status;

        if (decision.AllowWebSearch)
        {
            status = SearchExecutionStatus.NotStarted;
        }
        else if (context.StrictOfflineMode)
        {
            status = SearchExecutionStatus.Offline;
        }
        else if (!context.WebSearchEnabled &&
                 plan.RequiresWebSearch)
        {
            status = SearchExecutionStatus.WebSearchDisabled;
        }
        else if (!context.HasSearchProvider &&
                 plan.RequiresWebSearch)
        {
            status = SearchExecutionStatus.ProviderUnavailable;
        }
        else if (plan.RequiresWebSearch)
        {
            status = SearchExecutionStatus.NoResults;
        }
        else
        {
            status = SearchExecutionStatus.LocalOnly;
        }

        var warnings = decision.Restrictions.ToList();

        if (decision.RequiresUserNotice &&
            !string.IsNullOrWhiteSpace(decision.UserNotice))
        {
            warnings.Add(decision.UserNotice);
        }

        AuthorizedSearchExecution? authorization = null;

        if (decision.AllowWebSearch &&
            plan.RequiresWebSearch &&
            decision.MaximumSearchQueries > 0 &&
            plan.Queries.Count > 0)
        {
            authorization = new AuthorizedSearchExecution(
                plan,
                decision.MaximumSearchQueries);
        }

        return new SearchExecutionResult
        {
            Plan = plan,
            Decision = decision,
            Authorization = authorization,
            Success = true,
            Status = status,
            UsedLocalResources = decision.UseLocalResources,
            Message = decision.Reason,
            Warnings = warnings
        };
    }
}
