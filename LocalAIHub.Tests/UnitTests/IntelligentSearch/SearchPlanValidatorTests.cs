using LocalAIHub.Models.Search;
using LocalAIHub.Services.IntelligentSearch;

namespace LocalAIHub.Tests.UnitTests.IntelligentSearch;

public class SearchPlanValidatorTests
{
    private readonly SearchPlanValidator _validator = new();

    [Fact]
    public void Validate_EmptyOriginalRequest_ThrowsException()
    {
        var plan = new SearchPlan
        {
            OriginalRequest = " "
        };

        Assert.Throws<ArgumentException>(() => _validator.Validate(plan));
    }

    [Fact]
    public void Validate_TooManyQueries_LimitsToMaximumAllowed()
    {
        var plan = new SearchPlan
        {
            OriginalRequest = "Buscar documentación de C#",
            MaximumSearchQueries = 100
        };

        for (int i = 1; i <= 10; i++)
        {
            plan.Queries.Add(new SearchRequest
            {
                Query = $"Consulta de prueba {i}",
                MaxResults = 5
            });
        }

        SearchPlan result = _validator.Validate(plan);

        Assert.Equal(2, result.MaximumSearchQueries);
        Assert.Equal(2, result.Queries.Count);
    }

    [Fact]
    public void Validate_SecurityPlan_LimitsQueryBudgetToThree()
    {
        var plan = new SearchPlan
        {
            OriginalRequest = "Buscar vulnerabilidades de .NET",
            RequiresSecurityVerification = true,
            MaximumSearchQueries = 10
        };

        SearchPlan result = _validator.Validate(plan);

        Assert.True(result.RequiresCurrentInformation);
        Assert.True(result.RequiresWebSearch);
        Assert.Equal(3, result.MaximumSearchQueries);
    }

    [Fact]
    public void Validate_InvalidResultLimits_ClampsValues()
    {
        var plan = new SearchPlan
        {
            OriginalRequest = "Buscar documentación",
            MaximumSearchQueries = 1
        };

        plan.Queries.Add(new SearchRequest
        {
            Query = "Documentación de C#",
            MaxResults = 100
        });

        SearchPlan result = _validator.Validate(plan);

        Assert.Single(result.Queries);
        Assert.Equal(10, result.Queries[0].MaxResults);
    }
        [Fact]
    public void Validate_WhitespaceQueries_RemovesThemAfterNormalization()
    {
        var plan = new SearchPlan
        {
            OriginalRequest = "Buscar documentación",
            MaximumSearchQueries = 2
        };

        plan.Queries.Add(new SearchRequest
        {
            Query = "   ",
            MaxResults = 5
        });

        plan.Queries.Add(new SearchRequest
        {
            Query = "  Documentación de C#  ",
            MaxResults = 5
        });

        SearchPlan result = _validator.Validate(plan);

        var query = Assert.Single(result.Queries);

        Assert.Equal("Documentación de C#", query.Query);
    }
}