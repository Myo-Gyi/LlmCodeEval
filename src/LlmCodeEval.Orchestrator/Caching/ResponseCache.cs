using System.Text.Json;

namespace LlmCodeEval.Orchestrator.Caching;

/// <summary>
/// Disk-based response cache for LLM responses. Ensures reproducibility and avoids redundant API calls.
/// </summary>
public class ResponseCache
{
    private readonly string _basePath;
    private readonly bool _enabled;

    public ResponseCache(string basePath, bool enabled)
    {
        _basePath = basePath;
        _enabled = enabled;
    }

    public string GetCachePath(string llmName, string scenarioId, int runIndex = 0)
    {
        return Path.Combine(_basePath, llmName, scenarioId, $"run-{runIndex}");
    }

    public bool TryGetCachedResponse(string llmName, string scenarioId, int runIndex, out CachedResponse? cached)
    {
        cached = null;
        if (!_enabled) return false;

        var cacheDir = GetCachePath(llmName, scenarioId, runIndex);
        var cachePath = Path.Combine(cacheDir, "raw-response.json");

        if (!File.Exists(cachePath)) return false;

        try
        {
            var json = File.ReadAllText(cachePath);
            cached = JsonSerializer.Deserialize<CachedResponse>(json);
            return cached != null;
        }
        catch
        {
            return false;
        }
    }

    public async Task SaveResponseAsync(string llmName, string scenarioId, int runIndex, CachedResponse response)
    {
        var cacheDir = GetCachePath(llmName, scenarioId, runIndex);
        Directory.CreateDirectory(cacheDir);

        var cachePath = Path.Combine(cacheDir, "raw-response.json");
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(cachePath, json);

        // Also save the extracted code separately for easy inspection
        if (!string.IsNullOrEmpty(response.ExtractedCode))
        {
            var codePath = Path.Combine(cacheDir, "implementation.cs");
            await File.WriteAllTextAsync(codePath, response.ExtractedCode);
        }
    }
}

public class CachedResponse
{
    public string LlmName { get; set; } = string.Empty;
    public string ScenarioId { get; set; } = string.Empty;
    public int RunIndex { get; set; }
    public string RawResponse { get; set; } = string.Empty;
    public string ExtractedCode { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public long ResponseTimeMs { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
}
