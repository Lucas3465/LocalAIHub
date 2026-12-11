
using System.Text;
using LocalAIHub.Services.Context.Estimation;

namespace LocalAIHub.Services.Context.Management;

public sealed class ContextMessageTokenEstimator
{
    private readonly TokenEstimationService _estimationService;

    public ContextMessageTokenEstimator(
        TokenEstimationService estimationService)
    {
        ArgumentNullException.ThrowIfNull(estimationService);

        _estimationService = estimationService;
    }

    public TokenEstimate Estimate(
        ContextMessageGroup group,
        string modelName,
        string? architecture = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new ArgumentException(
                "The model name cannot be empty.",
                nameof(modelName));
        }

        ArgumentNullException.ThrowIfNull(group.Messages);

        var text = new StringBuilder();
        bool containsImages = false;

        foreach (var message in group.Messages)
        {
            if (message is null)
            {
                throw new ArgumentException(
                    "The message group cannot contain null messages.",
                    nameof(group));
            }

            text.AppendLine(message.Role);
            text.AppendLine(message.Content);

            if (!string.IsNullOrWhiteSpace(message.ToolName))
            {
                text.AppendLine(message.ToolName);
            }

            if (message.ToolCalls is not null)
            {
                foreach (var toolCall in message.ToolCalls)
                {
                    if (toolCall is null)
                        continue;

                    text.AppendLine(toolCall.Function.Name);

                    var arguments = toolCall.Function.Arguments;

                    if (arguments.ValueKind != System.Text.Json.JsonValueKind.Undefined &&
                        arguments.ValueKind != System.Text.Json.JsonValueKind.Null)
                    {
                        text.AppendLine(arguments.GetRawText());
                    }
                }
            }

            if (message.Images is { Count: > 0 })
            {
                containsImages = true;
            }
        }

        var estimate = _estimationService.Estimate(
            text.ToString(),
            modelName,
            architecture);

        if (!containsImages)
        {
            return estimate;
        }

        return new TokenEstimate
        {
            TokenCount = estimate.TokenCount,
            IsExact = false,
            Confidence = estimate.Confidence,
            EstimatorName = estimate.EstimatorName,
            Notes = string.IsNullOrWhiteSpace(estimate.Notes)
                ? "Image payloads are not included in this estimate."
                : $"{estimate.Notes} Image payloads are not included in this estimate."
        };
    }
}
