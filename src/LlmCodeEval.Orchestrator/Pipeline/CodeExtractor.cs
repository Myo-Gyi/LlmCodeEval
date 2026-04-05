using System.Text.RegularExpressions;

namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Extracts C# source code from LLM responses that may contain markdown formatting.
/// </summary>
public static partial class CodeExtractor
{
    /// <summary>
    /// Extracts C# code from an LLM response. Tries multiple strategies:
    /// 1. Fenced ```csharp or ```cs blocks
    /// 2. Any fenced ``` blocks
    /// 3. Entire response as raw code (fallback)
    /// If multiple code blocks found, concatenates them.
    /// </summary>
    public static string ExtractCode(string llmResponse)
    {
        if (string.IsNullOrWhiteSpace(llmResponse))
            return string.Empty;

        // Strategy 1: Match ```csharp or ```cs fenced blocks
        var csharpBlocks = CsharpFenceRegex().Matches(llmResponse);
        if (csharpBlocks.Count > 0)
        {
            return string.Join(Environment.NewLine + Environment.NewLine,
                csharpBlocks.Select(m => m.Groups[1].Value.Trim()));
        }

        // Strategy 2: Match any fenced ``` blocks
        var anyBlocks = AnyFenceRegex().Matches(llmResponse);
        if (anyBlocks.Count > 0)
        {
            return string.Join(Environment.NewLine + Environment.NewLine,
                anyBlocks.Select(m => m.Groups[1].Value.Trim()));
        }

        // Strategy 3: Treat entire response as code
        return llmResponse.Trim();
    }

    [GeneratedRegex(@"```(?:csharp|cs)\s*\n([\s\S]*?)```", RegexOptions.IgnoreCase)]
    private static partial Regex CsharpFenceRegex();

    [GeneratedRegex(@"```\w*\s*\n([\s\S]*?)```", RegexOptions.IgnoreCase)]
    private static partial Regex AnyFenceRegex();
}
