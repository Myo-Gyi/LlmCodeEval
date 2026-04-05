namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Assembles the full prompt from system prompt + user story + interface source code.
/// </summary>
public class PromptAssembler
{
    private readonly string _systemPrompt;

    public PromptAssembler(string systemPromptPath)
    {
        if (!File.Exists(systemPromptPath))
            throw new FileNotFoundException($"System prompt not found: {systemPromptPath}");

        _systemPrompt = File.ReadAllText(systemPromptPath);
    }

    public (string SystemPrompt, string UserPrompt) AssemblePrompt(
        string scenarioId,
        string userStoryPath,
        string interfaceSourcePath)
    {
        var userStory = File.ReadAllText(userStoryPath);
        var interfaceSource = File.ReadAllText(interfaceSourcePath);

        var userPrompt = $"""
            ## User Story

            {userStory}

            ## API Contract (Interface to Implement)

            ```csharp
            {interfaceSource}
            ```

            Implement the interface above. Follow all requirements from the user story.
            """;

        return (_systemPrompt, userPrompt);
    }
}
