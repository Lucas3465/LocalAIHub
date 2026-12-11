
using LocalAIHub.Services;

namespace LocalAIHub.Services.Context.Management;

public sealed class ContextMessageGrouper
{
    public IReadOnlyList<ContextMessageGroup> GroupMessages(
        IReadOnlyList<OllamaChatMessage> messages,
        ContextReductionOptions options)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.IsValid)
        {
            throw new ArgumentException(
                "The context reduction options are invalid.",
                nameof(options));
        }

        if (messages.Any(message => message is null))
        {
            throw new ArgumentException(
                "The message collection cannot contain null messages.",
                nameof(messages));
        }

        var groups = new List<ContextMessageGroup>();

        int lastAssistantIndex = -1;

        if (options.PreserveLastAssistantMessage)
        {
            for (int i = messages.Count - 1; i >= 0; i--)
            {
                if (IsRole(messages[i], "assistant"))
                {
                    lastAssistantIndex = i;
                    break;
                }
            }
        }

        int index = 0;

        while (index < messages.Count)
        {
            var current = messages[index];

            bool isProtected =
                options.PreserveSystemMessages &&
                IsRole(current, "system");

            int groupStartIndex = index;

            var groupMessages = new List<OllamaChatMessage>
            {
                current
            };

            if (IsRole(current, "assistant") &&
                current.ToolCalls is { Count: > 0 })
            {
                var pendingToolCalls =
                    new Dictionary<string, int>(
                        StringComparer.OrdinalIgnoreCase);

                bool sequenceIsValid = true;

                AddExpectedToolCalls(
                    current,
                    pendingToolCalls,
                    ref sequenceIsValid);

                index++;

                while (index < messages.Count)
                {
                    var next = messages[index];

                    if (IsRole(next, "tool"))
                    {
                        groupMessages.Add(next);

                        if (string.IsNullOrWhiteSpace(next.ToolName) ||
                            !ConsumeToolResponse(
                                next.ToolName,
                                pendingToolCalls))
                        {
                            sequenceIsValid = false;
                        }

                        index++;
                        continue;
                    }

                    if (IsRole(next, "assistant"))
                    {
                        groupMessages.Add(next);
                        index++;

                        if (next.ToolCalls is { Count: > 0 })
                        {
                            if (pendingToolCalls.Values.Any(count => count > 0))
                            {
                                sequenceIsValid = false;
                            }

                            pendingToolCalls.Clear();

                            AddExpectedToolCalls(
                                next,
                                pendingToolCalls,
                                ref sequenceIsValid);

                            continue;
                        }

                        if (pendingToolCalls.Values.Any(count => count > 0))
                        {
                            sequenceIsValid = false;
                        }

                        break;
                    }

                    // Unexpected messages are retained in the same group.
                    // This prevents removing part of an interrupted sequence.
                    groupMessages.Add(next);
                    sequenceIsValid = false;
                    index++;
                }

                if (pendingToolCalls.Values.Any(count => count > 0))
                {
                    sequenceIsValid = false;
                }

                if (!sequenceIsValid)
                {
                    isProtected = true;
                }
            }
            else
            {
                index++;
            }

            bool containsLastAssistant =
                lastAssistantIndex >= groupStartIndex &&
                lastAssistantIndex < index;

            if (options.PreserveLastAssistantMessage &&
                containsLastAssistant)
            {
                isProtected = true;
            }

            groups.Add(new ContextMessageGroup
            {
                Messages = groupMessages.AsReadOnly(),
                IsProtected = isProtected
            });
        }

        return groups.AsReadOnly();
    }

    private static void AddExpectedToolCalls(
        OllamaChatMessage message,
        Dictionary<string, int> pendingToolCalls,
        ref bool sequenceIsValid)
    {
        if (message.ToolCalls is not { Count: > 0 })
        {
            sequenceIsValid = false;
            return;
        }

        foreach (var call in message.ToolCalls)
        {
            string? toolName = call.Function?.Name;

            if (string.IsNullOrWhiteSpace(toolName))
            {
                sequenceIsValid = false;
                continue;
            }

            pendingToolCalls.TryGetValue(toolName, out int count);
            pendingToolCalls[toolName] = count + 1;
        }
    }

    private static bool ConsumeToolResponse(
        string toolName,
        Dictionary<string, int> pendingToolCalls)
    {
        if (!pendingToolCalls.TryGetValue(toolName, out int count) ||
            count <= 0)
        {
            return false;
        }

        pendingToolCalls[toolName] = count - 1;
        return true;
    }

    private static bool IsRole(
        OllamaChatMessage message,
        string role)
    {
        return string.Equals(
            message.Role,
            role,
            StringComparison.OrdinalIgnoreCase);
    }
}
