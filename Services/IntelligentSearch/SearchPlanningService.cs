
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.IntelligentSearch;

public class SearchPlanningService
{
    private readonly SearchPlanBuilder _planBuilder;
    private readonly SearchPlanValidator _planValidator;

    public SearchPlanningService(
        SearchPlanBuilder planBuilder,
        SearchPlanValidator planValidator)
    {
        _planBuilder = planBuilder
            ?? throw new ArgumentNullException(nameof(planBuilder));

        _planValidator = planValidator
            ?? throw new ArgumentNullException(nameof(planValidator));
    }

    public SearchPlan CreatePlan(string userRequest)
    {
        SearchPlan plan = _planBuilder.Build(userRequest);

        return _planValidator.Validate(plan);
    }
}
