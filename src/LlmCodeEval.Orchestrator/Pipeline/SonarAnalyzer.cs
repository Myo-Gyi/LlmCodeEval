using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LlmCodeEval.Orchestrator.Config;
using LlmCodeEval.Orchestrator.Results;

namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Runs SonarCloud analysis and fetches metrics via the Web API.
/// </summary>
public class SonarAnalyzer
{
    private readonly SonarCloudConfig _config;
    private readonly HttpClient _httpClient;

    private static readonly string[] MetricKeys =
    [
        "code_smells", "cognitive_complexity", "duplicated_lines_density",
        "sqale_index", "sqale_rating", "ncloc", "complexity",
        "bugs", "vulnerabilities", "security_rating", "reliability_rating"
    ];

    public SonarAnalyzer(SonarCloudConfig config)
    {
        _config = config;
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _config.Token);
    }

    /// <summary>
    /// Runs the full SonarCloud analysis pipeline: begin → build → end → fetch metrics.
    /// </summary>
    public async Task<SonarResult> AnalyzeAsync(string projectKey, string csprojPath, string workingDirectory)
    {
        var fullProjectKey = $"{_config.ProjectKeyPrefix}_{projectKey}";

        // Step 1: Begin
        var beginArgs = $"sonarscanner begin " +
                        $"/k:\"{fullProjectKey}\" " +
                        $"/o:\"{_config.Organization}\" " +
                        $"/d:sonar.token=\"{_config.Token}\" " +
                        $"/d:sonar.host.url=\"{_config.BaseUrl}\" " +
                        $"/d:sonar.dotnet.excludeTestProjects=true";

        var (beginExit, beginOut, beginErr) = await ProjectBuilder.RunProcessAsync("dotnet", beginArgs, workingDirectory);
        if (beginExit != 0)
        {
            return SonarResult.Failed($"SonarScanner begin failed: {beginErr}");
        }

        // Step 2: Build
        var (buildExit, buildOut, buildErr) = await ProjectBuilder.RunProcessAsync(
            "dotnet", $"build \"{csprojPath}\" --no-incremental", workingDirectory);
        if (buildExit != 0)
        {
            return SonarResult.Failed($"Build during Sonar analysis failed: {buildErr}");
        }

        // Step 3: End
        var endArgs = $"sonarscanner end /d:sonar.token=\"{_config.Token}\"";
        var (endExit, endOut, endErr) = await ProjectBuilder.RunProcessAsync("dotnet", endArgs, workingDirectory);
        if (endExit != 0)
        {
            return SonarResult.Failed($"SonarScanner end failed: {endErr}");
        }

        // Step 4: Wait for analysis to complete
        await WaitForAnalysisCompletion(fullProjectKey);

        // Step 5: Fetch metrics
        return await FetchMetricsAsync(fullProjectKey);
    }

    private async Task WaitForAnalysisCompletion(string projectKey, int maxWaitSeconds = 120)
    {
        var deadline = DateTime.UtcNow.AddSeconds(maxWaitSeconds);

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"{_config.BaseUrl}/api/ce/component?component={Uri.EscapeDataString(projectKey)}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    if (json.TryGetProperty("current", out var current))
                    {
                        var status = current.GetProperty("status").GetString();
                        if (status is "SUCCESS" or "FAILED" or "CANCELLED")
                            return;
                    }
                }
            }
            catch
            {
                // Ignore transient errors, will retry
            }

            await Task.Delay(5000);
        }
    }

    private async Task<SonarResult> FetchMetricsAsync(string projectKey)
    {
        var metricsParam = string.Join(",", MetricKeys);
        var url = $"{_config.BaseUrl}/api/measures/component" +
                  $"?component={Uri.EscapeDataString(projectKey)}" +
                  $"&metricKeys={metricsParam}";

        try
        {
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                return SonarResult.Failed($"Failed to fetch metrics (HTTP {response.StatusCode}): {body}");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            var measures = json.GetProperty("component").GetProperty("measures");

            var metrics = new Dictionary<string, string>();
            foreach (var measure in measures.EnumerateArray())
            {
                var key = measure.GetProperty("metric").GetString()!;
                var value = measure.GetProperty("value").GetString()!;
                metrics[key] = value;
            }

            return new SonarResult
            {
                Success = true,
                ProjectKey = projectKey,
                CodeSmells = GetIntMetric(metrics, "code_smells"),
                CognitiveComplexity = GetIntMetric(metrics, "cognitive_complexity"),
                DuplicatedLinesDensity = GetDoubleMetric(metrics, "duplicated_lines_density"),
                TechnicalDebtMinutes = GetIntMetric(metrics, "sqale_index"),
                MaintainabilityRating = GetRatingLabel(GetIntMetric(metrics, "sqale_rating")),
                LinesOfCode = GetIntMetric(metrics, "ncloc"),
                CyclomaticComplexity = GetIntMetric(metrics, "complexity"),
                Bugs = GetIntMetric(metrics, "bugs"),
                Vulnerabilities = GetIntMetric(metrics, "vulnerabilities"),
                SecurityRating = GetRatingLabel(GetIntMetric(metrics, "security_rating")),
                ReliabilityRating = GetRatingLabel(GetIntMetric(metrics, "reliability_rating")),
                RawMetrics = metrics
            };
        }
        catch (Exception ex)
        {
            return SonarResult.Failed($"Error fetching metrics: {ex.Message}");
        }
    }

    private static int GetIntMetric(Dictionary<string, string> m, string key) =>
        m.TryGetValue(key, out var v) && int.TryParse(v, out var i) ? i : 0;

    private static double GetDoubleMetric(Dictionary<string, string> m, string key) =>
        m.TryGetValue(key, out var v) && double.TryParse(v, out var d) ? d : 0.0;

    private static string GetRatingLabel(int rating) => rating switch
    {
        1 => "A",
        2 => "B",
        3 => "C",
        4 => "D",
        5 => "E",
        _ => "Unknown"
    };
}
