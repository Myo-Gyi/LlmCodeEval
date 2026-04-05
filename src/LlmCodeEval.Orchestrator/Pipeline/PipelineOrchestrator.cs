using System.Diagnostics;
using LlmCodeEval.Orchestrator.Caching;
using LlmCodeEval.Orchestrator.Config;
using LlmCodeEval.Orchestrator.Providers;
using LlmCodeEval.Orchestrator.Results;
using Microsoft.Extensions.AI;

namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Coordinates the full evaluation matrix: for each LLM × Scenario × Run,
/// generates code, builds, tests, and runs SonarCloud analysis.
/// </summary>
public class PipelineOrchestrator
{
    private readonly EvaluationConfig _config;
    private readonly PromptAssembler _promptAssembler;
    private readonly ProjectBuilder _projectBuilder;
    private readonly TestRunner _testRunner;
    private readonly SonarAnalyzer _sonarAnalyzer;
    private readonly ResponseCache _cache;
    private readonly string _basePath;

    public PipelineOrchestrator(EvaluationConfig config, string basePath)
    {
        _config = config;
        _basePath = basePath;

        _promptAssembler = new PromptAssembler(
            Path.Combine(basePath, config.Pipeline.SystemPromptPath));

        _projectBuilder = new ProjectBuilder(
            Path.Combine(basePath, config.Pipeline.ContractsProjectPath));

        _testRunner = new TestRunner(
            Path.Combine(basePath, config.Pipeline.TestsProjectPath));

        _sonarAnalyzer = new SonarAnalyzer(config.SonarCloud);

        _cache = new ResponseCache(
            Path.Combine(basePath, config.Pipeline.GeneratedOutputPath),
            config.Pipeline.UseCache);
    }

    public async Task<List<EvaluationResult>> RunFullEvaluationAsync(
        string[]? scenarioFilter = null,
        string[]? llmFilter = null)
    {
        var scenarios = DiscoverScenarios(scenarioFilter);
        var providers = GetEnabledProviders(llmFilter);
        var allResults = new List<EvaluationResult>();

        Console.WriteLine($"=== LLM Code Evaluation Pipeline ===");
        Console.WriteLine($"Scenarios: {scenarios.Count} | LLMs: {providers.Count} | Runs per combo: {_config.Pipeline.RunCount}");
        Console.WriteLine($"Total evaluations: {scenarios.Count * providers.Count * _config.Pipeline.RunCount}");
        Console.WriteLine();

        // Build the test project once upfront
        Console.WriteLine("Building test project...");
        var (testBuildExit, _, testBuildErr) = await ProjectBuilder.RunProcessAsync(
            "dotnet", $"build \"{Path.Combine(_basePath, _config.Pipeline.TestsProjectPath)}\" -c Release",
            _basePath);

        if (testBuildExit != 0)
        {
            Console.WriteLine($"ERROR: Test project build failed: {testBuildErr}");
            return allResults;
        }

        foreach (var (llmName, llmConfig) in providers)
        {
            Console.WriteLine($"\n--- LLM: {llmName} ({llmConfig.ModelId}) ---");

            IChatClient? chatClient = null;
            try
            {
                chatClient = LlmProviderFactory.Create(llmName, llmConfig);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ERROR creating client: {ex.Message}");
                continue;
            }

            foreach (var scenario in scenarios)
            {
                for (int run = 0; run < _config.Pipeline.RunCount; run++)
                {
                    var result = await EvaluateSingleAsync(
                        chatClient, llmName, llmConfig, scenario, run);
                    allResults.Add(result);

                    PrintResultSummary(result);

                    // Delay between API calls to respect rate limits
                    if (_config.Pipeline.DelayBetweenCallsMs > 0)
                        await Task.Delay(_config.Pipeline.DelayBetweenCallsMs);
                }
            }

            chatClient.Dispose();
        }

        return allResults;
    }

    private async Task<EvaluationResult> EvaluateSingleAsync(
        IChatClient chatClient,
        string llmName,
        LlmProviderConfig llmConfig,
        ScenarioInfo scenario,
        int runIndex)
    {
        Console.WriteLine($"  [{scenario.Id}] Run {runIndex + 1}/{_config.Pipeline.RunCount}...");

        var result = new EvaluationResult
        {
            LlmName = llmName,
            ScenarioId = scenario.Id,
            ScenarioComplexity = scenario.Complexity,
            RunIndex = runIndex,
            EvaluatedAt = DateTime.UtcNow
        };

        // Step 1: Get or generate code
        string extractedCode;
        if (_cache.TryGetCachedResponse(llmName, scenario.Id, runIndex, out var cached))
        {
            Console.WriteLine($"    Using cached response");
            extractedCode = cached!.ExtractedCode;
            result.ResponseTimeMs = cached.ResponseTimeMs;
            result.InputTokens = cached.InputTokens;
            result.OutputTokens = cached.OutputTokens;
        }
        else
        {
            var (code, responseTimeMs, inputTokens, outputTokens, rawResponse) =
                await GenerateCodeAsync(chatClient, llmConfig, scenario);
            extractedCode = code;
            result.ResponseTimeMs = responseTimeMs;
            result.InputTokens = inputTokens;
            result.OutputTokens = outputTokens;

            // Cache the response
            await _cache.SaveResponseAsync(llmName, scenario.Id, runIndex, new CachedResponse
            {
                LlmName = llmName,
                ScenarioId = scenario.Id,
                RunIndex = runIndex,
                RawResponse = rawResponse,
                ExtractedCode = extractedCode,
                Prompt = $"[system+user prompt for {scenario.Id}]",
                Timestamp = DateTime.UtcNow,
                ResponseTimeMs = responseTimeMs,
                InputTokens = inputTokens,
                OutputTokens = outputTokens
            });
        }

        if (string.IsNullOrWhiteSpace(extractedCode))
        {
            Console.WriteLine($"    ERROR: No code extracted from response");
            return result;
        }

        // Step 2: Write code file and build
        var workDir = _cache.GetCachePath(llmName, scenario.Id, runIndex);
        Directory.CreateDirectory(workDir);
        var codePath = Path.Combine(workDir, "implementation.cs");
        await File.WriteAllTextAsync(codePath, extractedCode);

        Console.WriteLine($"    Building...");
        var buildResult = await _projectBuilder.BuildAsync(codePath, workDir);
        result.CompilationSuccess = buildResult.Success;
        result.CompilationErrors = buildResult.Errors;
        result.BuildTimeMs = buildResult.BuildTimeMs;

        if (!buildResult.Success || buildResult.DllPath == null)
        {
            Console.WriteLine($"    BUILD FAILED");
            return result;
        }

        // Step 3: Run tests
        Console.WriteLine($"    Running tests...");
        var testResult = await _testRunner.RunTestsAsync(scenario.Id, buildResult.DllPath);
        result.TotalTests = testResult.TotalTests;
        result.TestsPassed = testResult.Passed;
        result.TestsFailed = testResult.Failed;
        result.PassRate = testResult.PassRate;
        result.TestTimeMs = testResult.TestTimeMs;

        // Step 4: SonarCloud analysis (if configured)
        if (!string.IsNullOrEmpty(_config.SonarCloud.Token))
        {
            Console.WriteLine($"    Running SonarCloud analysis...");
            var sonarProjectKey = $"{llmName}_{scenario.Id}_run{runIndex}";
            var csprojPath = Path.Combine(workDir, "build", "GeneratedImpl.csproj");

            if (File.Exists(csprojPath))
            {
                var sonarResult = await _sonarAnalyzer.AnalyzeAsync(
                    sonarProjectKey, csprojPath, Path.Combine(workDir, "build"));

                if (sonarResult.Success)
                {
                    result.CodeSmells = sonarResult.CodeSmells;
                    result.CognitiveComplexity = sonarResult.CognitiveComplexity;
                    result.DuplicatedLinesDensity = sonarResult.DuplicatedLinesDensity;
                    result.TechnicalDebtMinutes = sonarResult.TechnicalDebtMinutes;
                    result.MaintainabilityRating = sonarResult.MaintainabilityRating;
                    result.LinesOfCode = sonarResult.LinesOfCode;
                    result.CyclomaticComplexity = sonarResult.CyclomaticComplexity;
                    result.Bugs = sonarResult.Bugs;
                    result.Vulnerabilities = sonarResult.Vulnerabilities;
                    result.SecurityRating = sonarResult.SecurityRating;
                    result.ReliabilityRating = sonarResult.ReliabilityRating;
                }
                else
                {
                    Console.WriteLine($"    SONAR FAILED: {sonarResult.ErrorMessage}");
                }
            }
        }

        return result;
    }

    private async Task<(string Code, long ResponseTimeMs, long? InputTokens, long? OutputTokens, string RawResponse)>
        GenerateCodeAsync(IChatClient chatClient, LlmProviderConfig config, ScenarioInfo scenario)
    {
        var (systemPrompt, userPrompt) = _promptAssembler.AssemblePrompt(
            scenario.Id, scenario.UserStoryPath, scenario.InterfacePath);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, userPrompt)
        };

        var options = new ChatOptions
        {
            ModelId = config.ModelId,
            Temperature = (float)config.Temperature,
            MaxOutputTokens = config.MaxTokens
        };

        var sw = Stopwatch.StartNew();
        var response = await chatClient.GetResponseAsync(messages, options);
        sw.Stop();

        var rawResponse = response.Text ?? string.Empty;
        var extractedCode = CodeExtractor.ExtractCode(rawResponse);

        return (
            extractedCode,
            sw.ElapsedMilliseconds,
            response.Usage?.InputTokenCount,
            response.Usage?.OutputTokenCount,
            rawResponse
        );
    }

    private List<ScenarioInfo> DiscoverScenarios(string[]? filter)
    {
        var scenariosDir = Path.Combine(_basePath, _config.Pipeline.ScenariosPath);
        var contractsDir = Path.Combine(_basePath, "src", "LlmCodeEval.Contracts", "Scenarios");

        var scenarios = new List<ScenarioInfo>();

        if (!Directory.Exists(scenariosDir)) return scenarios;

        foreach (var scenarioDir in Directory.GetDirectories(scenariosDir).OrderBy(d => d))
        {
            var scenarioId = Path.GetFileName(scenarioDir);

            if (filter != null && !filter.Contains(scenarioId, StringComparer.OrdinalIgnoreCase))
                continue;

            var userStoryPath = Path.Combine(scenarioDir, "user-story.md");
            if (!File.Exists(userStoryPath)) continue;

            // Find the matching interface file in Contracts
            var contractDir = Path.Combine(contractsDir, scenarioId);
            var interfaceFiles = Directory.Exists(contractDir)
                ? Directory.GetFiles(contractDir, "I*.cs")
                : [];

            if (interfaceFiles.Length == 0) continue;

            var complexity = GetComplexity(scenarioId);

            scenarios.Add(new ScenarioInfo
            {
                Id = scenarioId,
                Complexity = complexity,
                UserStoryPath = userStoryPath,
                InterfacePath = interfaceFiles[0]
            });
        }

        return scenarios;
    }

    private static string GetComplexity(string scenarioId) => scenarioId switch
    {
        var s when s.StartsWith("S01") || s.StartsWith("S02") || s.StartsWith("S03") => "Simple",
        var s when s.StartsWith("S04") || s.StartsWith("S05") || s.StartsWith("S06") || s.StartsWith("S07") => "Medium",
        _ => "Complex"
    };

    private Dictionary<string, LlmProviderConfig> GetEnabledProviders(string[]? filter)
    {
        return _config.Providers
            .Where(p => p.Value.Enabled)
            .Where(p => filter == null || filter.Contains(p.Key, StringComparer.OrdinalIgnoreCase))
            .ToDictionary(p => p.Key, p => p.Value);
    }

    private static void PrintResultSummary(EvaluationResult r)
    {
        var status = r.CompilationSuccess
            ? $"BUILD OK | Tests: {r.TestsPassed}/{r.TotalTests} ({r.PassRate}%) | Overall: {r.OverallScore:F1}"
            : "BUILD FAILED";
        Console.WriteLine($"    => {status} [{r.ResponseTimeMs}ms]");
    }
}

public class ScenarioInfo
{
    public string Id { get; set; } = string.Empty;
    public string Complexity { get; set; } = string.Empty;
    public string UserStoryPath { get; set; } = string.Empty;
    public string InterfacePath { get; set; } = string.Empty;
}
