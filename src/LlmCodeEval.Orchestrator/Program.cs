using LlmCodeEval.Orchestrator.Config;
using LlmCodeEval.Orchestrator.Pipeline;
using LlmCodeEval.Orchestrator.Results;
using Microsoft.Extensions.Configuration;

namespace LlmCodeEval.Orchestrator;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.WriteLine("╔══════════════════════════════════════════╗");
        Console.WriteLine("║   LLM C# Code Evaluation Pipeline      ║");
        Console.WriteLine("║   Dissertation Research Tool             ║");
        Console.WriteLine("╚══════════════════════════════════════════╝");
        Console.WriteLine();

        // Load configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(FindSolutionRoot())
            .AddJsonFile(Path.Combine("src", "LlmCodeEval.Orchestrator", "appsettings.json"), optional: false)
            .AddUserSecrets<Program>(optional: true)
            .Build();

        var config = new EvaluationConfig();
        configuration.Bind(config);

        var basePath = FindSolutionRoot();

        // Parse CLI arguments
        string[]? scenarioFilter = null;
        string[]? llmFilter = null;
        bool exportOnly = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scenarios" or "-s" when i + 1 < args.Length:
                    scenarioFilter = args[++i].Split(',');
                    break;
                case "--llms" or "-l" when i + 1 < args.Length:
                    llmFilter = args[++i].Split(',');
                    break;
                case "--runs" or "-r" when i + 1 < args.Length:
                    if (int.TryParse(args[++i], out var runs))
                        config.Pipeline.RunCount = runs;
                    break;
                case "--no-cache":
                    config.Pipeline.UseCache = false;
                    break;
                case "--export-only":
                    exportOnly = true;
                    break;
                case "--help" or "-h":
                    PrintUsage();
                    return 0;
            }
        }

        if (exportOnly)
        {
            Console.WriteLine("Export-only mode: re-generating reports from existing results...");
            // TODO: Load existing results and re-export
            return 0;
        }

        // Validate providers
        var enabledProviders = config.Providers
            .Where(p => p.Value.Enabled)
            .Where(p => llmFilter == null || llmFilter.Contains(p.Key, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (enabledProviders.Count == 0)
        {
            Console.WriteLine("ERROR: No LLM providers are enabled. Configure API keys in appsettings.json or user-secrets.");
            return 1;
        }

        Console.WriteLine($"Enabled LLMs: {string.Join(", ", enabledProviders.Select(p => p.Key))}");
        Console.WriteLine($"Base path: {basePath}");
        Console.WriteLine();

        // Run the pipeline
        var orchestrator = new PipelineOrchestrator(config, basePath);
        var results = await orchestrator.RunFullEvaluationAsync(scenarioFilter, llmFilter);

        if (results.Count == 0)
        {
            Console.WriteLine("\nNo results generated. Check that scenarios exist in prompts/scenarios/ with user-story.md files.");
            return 1;
        }

        // Export results
        var runTimestamp = DateTime.UtcNow.ToString("yyyy-MM-dd_HHmmss");
        var resultsDir = Path.Combine(basePath, config.Pipeline.ResultsPath, "raw", $"run-{runTimestamp}");

        Console.WriteLine($"\n=== Exporting Results to {resultsDir} ===");

        await CsvExporter.ExportAsync(results,
            Path.Combine(resultsDir, "combined-results.csv"));

        await CsvExporter.ExportSummaryAsync(results,
            Path.Combine(resultsDir, "summary-by-llm.csv"));

        Console.WriteLine($"  combined-results.csv  ({results.Count} rows)");
        Console.WriteLine($"  summary-by-llm.csv");

        // Print final summary table
        PrintSummaryTable(results);

        Console.WriteLine($"\nDone. Run 'python scripts/generate-reports.py {resultsDir}' to generate visualizations.");
        return 0;
    }

    private static void PrintSummaryTable(List<EvaluationResult> results)
    {
        Console.WriteLine("\n╔══════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                      EVALUATION SUMMARY                             ║");
        Console.WriteLine("╠═══════════════════╦══════════╦══════════╦══════════╦════════════════╣");
        Console.WriteLine("║ LLM               ║ Pass %   ║ Build %  ║ Maint.   ║ Overall Score  ║");
        Console.WriteLine("╠═══════════════════╬══════════╬══════════╬══════════╬════════════════╣");

        var grouped = results.GroupBy(r => r.LlmName)
            .OrderByDescending(g => g.Average(r => r.OverallScore));

        foreach (var g in grouped)
        {
            var name = g.Key.PadRight(17);
            var pass = g.Average(r => r.PassRate).ToString("F1").PadLeft(6);
            var build = g.Average(r => r.CompilationScore).ToString("F1").PadLeft(6);
            var maint = g.Average(r => r.MaintainabilityScore).ToString("F1").PadLeft(6);
            var overall = g.Average(r => r.OverallScore).ToString("F1").PadLeft(10);
            Console.WriteLine($"║ {name} ║ {pass}%  ║ {build}%  ║ {maint}   ║ {overall}     ║");
        }

        Console.WriteLine("╚═══════════════════╩══════════╩══════════╩══════════╩════════════════╝");
    }

    private static string FindSolutionRoot()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir, "Dissertation.sln")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName;
        }

        // Fallback to current directory
        dir = Directory.GetCurrentDirectory();
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir, "Dissertation.sln")))
                return dir;
            dir = Directory.GetParent(dir)?.FullName;
        }

        return Directory.GetCurrentDirectory();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            Usage: LlmCodeEval.Orchestrator [options]

            Options:
              --scenarios, -s <ids>    Comma-separated scenario IDs (e.g., S01_UserRegistration,S02_ProductCatalog)
              --llms, -l <names>       Comma-separated LLM names (e.g., gpt-4o,claude-sonnet)
              --runs, -r <count>       Number of runs per LLM/scenario combination (default: 1)
              --no-cache               Disable response caching (force fresh LLM calls)
              --export-only            Re-export reports from existing cached results
              --help, -h               Show this help message
            
            Examples:
              # Run all scenarios on all enabled LLMs
              dotnet run
            
              # Run specific scenario on specific LLM
              dotnet run -- -s S01_UserRegistration -l gpt-4o
            
              # Run 3 times for statistical validity
              dotnet run -- -r 3
            
              # Full evaluation with specific LLMs
              dotnet run -- -l gpt-4o,claude-sonnet,deepseek-coder -r 3
            """);
    }
}
