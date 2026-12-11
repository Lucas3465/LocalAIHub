
using LocalAIHub.Models.Search;
using LocalAIHub.Services.IntelligentSearch;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.IntelligentSearch;

public class SearchPolicyServiceTests
{
        [Fact]
    public void Evaluate_NormalPlan_ClampsQueryBudgetToTwo()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar documentación de C#",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = true,
            MaximumSearchQueries = 100,
            Queries = new List<SearchRequest>
            {
                new() { Query = "documentación C#", MaxResults = 5 },
                new() { Query = "tutoriales C#", MaxResults = 5 },
                new() { Query = "ejemplos C#", MaxResults = 5 }
            }
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.True(decision.AllowWebSearch);
        Assert.Equal(2, decision.MaximumSearchQueries);
    }
    private readonly SearchPolicyService _policyService = new(
        new QueryNormalizer(),
        new SecurityQueryDetector());

    [Fact]
    public void Evaluate_NormalRequest_AllowsLocalExecution()
    {
        var context = new SearchContext
        {
            UserRequest = "Explicame qué es una clase en C#",
            HasSearchProvider = false,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = false,
            MaximumSearchQueries = 2
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.False(decision.AllowWebSearch);
        Assert.True(decision.UseLocalResources);
        Assert.True(decision.CanProceedOffline);
        Assert.False(decision.RequiresUserNotice);
    }

    [Fact]
    public void Evaluate_SecurityPlanWithProvider_AllowsCurrentWebVerification()
    {
        var context = new SearchContext
        {
            UserRequest = "¿Qué vulnerabilidades afectan a .NET actualmente?",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = CreateSecurityPlan(context.UserRequest);

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.True(decision.AllowWebSearch);
        Assert.True(decision.RequiresCurrentInformation);
        Assert.False(decision.CanProceedOffline);
        Assert.False(decision.RequiresUserNotice);
        Assert.InRange(decision.MaximumSearchQueries, 1, 3);
        Assert.NotEmpty(decision.Restrictions);
    }

    [Fact]
    public void Evaluate_SecurityPlanWithStrictOffline_DeniesWebSearch()
    {
        var context = new SearchContext
        {
            UserRequest = "¿Qué vulnerabilidades afectan a .NET?",
            HasSearchProvider = true,
            WebSearchEnabled = true,
            StrictOfflineMode = true
        };

        var plan = CreateSecurityPlan(context.UserRequest);

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.False(decision.AllowWebSearch);
        Assert.False(decision.CanProceedOffline);
        Assert.True(decision.RequiresUserNotice);
        Assert.NotNull(decision.UserNotice);
    }

    [Fact]
    public void Evaluate_SecurityPlanWithoutProvider_ReportsMissingVerification()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades de .NET",
            HasSearchProvider = false,
            WebSearchEnabled = true
        };

        var plan = CreateSecurityPlan(context.UserRequest);

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.False(decision.AllowWebSearch);
        Assert.False(decision.CanProceedOffline);
        Assert.True(decision.RequiresUserNotice);
        Assert.NotEmpty(decision.Restrictions);
        Assert.NotNull(decision.UserNotice);
    }

    [Fact]
    public void Evaluate_SecurityRequestWithIncorrectPlan_StillRequiresVerification()
    {
        var context = new SearchContext
        {
            UserRequest = "¿Qué vulnerabilidades afectan a .NET?",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = false,
            RequiresCurrentInformation = false,
            RequiresSecurityVerification = false,
            MaximumSearchQueries = 2,
            Queries = new List<SearchRequest>
            {
                new()
                {
                    Query = "vulnerabilidades actuales de .NET",
                    MaxResults = 5
                }
            }
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.True(decision.AllowWebSearch);
        Assert.True(decision.RequiresCurrentInformation);
        Assert.False(decision.CanProceedOffline);
        Assert.NotEmpty(decision.Restrictions);
    }

    [Fact]
    public void Evaluate_CurrentInformationWithoutWebFlag_RequiresWebSearch()
    {
        var context = new SearchContext
        {
            UserRequest = "Consultar información",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = false,
            RequiresCurrentInformation = true,
            MaximumSearchQueries = 2,
            Queries = new List<SearchRequest>
            {
                new()
                {
                    Query = "información actual",
                    MaxResults = 5
                }
            }
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.True(decision.AllowWebSearch);
        Assert.True(decision.RequiresCurrentInformation);
        Assert.False(decision.CanProceedOffline);
    }

    [Fact]
    public void Evaluate_NormalPlanWithZeroBudget_DeniesWebSearch()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar documentación de C#",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = true,
            MaximumSearchQueries = 0,
            Queries = new List<SearchRequest>
            {
                new()
                {
                    Query = "documentación de C#",
                    MaxResults = 5
                }
            }
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.False(decision.AllowWebSearch);
        Assert.Equal(0, decision.MaximumSearchQueries);
    }

    [Fact]
    public void Evaluate_PlanWithoutQueries_DeniesWebSearch()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar documentación de C#",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        var plan = new SearchPlan
        {
            OriginalRequest = context.UserRequest,
            RequiresWebSearch = true,
            MaximumSearchQueries = 2
        };

        SearchDecision decision = _policyService.Evaluate(context, plan);

        Assert.False(decision.AllowWebSearch);
        Assert.Equal(0, decision.MaximumSearchQueries);
    }

    private static SearchPlan CreateSecurityPlan(string request)
    {
        return new SearchPlan
        {
            OriginalRequest = request,
            RequiresWebSearch = true,
            RequiresCurrentInformation = true,
            RequiresSecurityVerification = true,
            MaximumSearchQueries = 3,
            Queries = new List<SearchRequest>
            {
                new()
                {
                    Query = "vulnerabilidades actuales de .NET",
                    MaxResults = 5
                }
            }
        };
    }
}
