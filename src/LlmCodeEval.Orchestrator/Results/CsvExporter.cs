using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace LlmCodeEval.Orchestrator.Results;

public static class CsvExporter
{
    public static async Task ExportAsync(List<EvaluationResult> results, string outputPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        await using var writer = new StreamWriter(outputPath);
        await using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

        csv.WriteRecords(results);
    }

    public static async Task ExportSummaryAsync(List<EvaluationResult> results, string outputPath)
    {
        var summary = results
            .GroupBy(r => r.LlmName)
            .Select(g => new
            {
                LlmName = g.Key,
                ScenariosEvaluated = g.Select(r => r.ScenarioId).Distinct().Count(),
                AvgPassRate = Math.Round(g.Average(r => r.PassRate), 2),
                AvgCompilationSuccess = Math.Round(g.Average(r => r.CompilationScore), 2),
                AvgCodeSmells = Math.Round(g.Average(r => (double)r.CodeSmells), 2),
                AvgCognitiveComplexity = Math.Round(g.Average(r => (double)r.CognitiveComplexity), 2),
                AvgDuplicatedLines = Math.Round(g.Average(r => r.DuplicatedLinesDensity), 2),
                AvgTechnicalDebtMin = Math.Round(g.Average(r => (double)r.TechnicalDebtMinutes), 2),
                AvgMaintainabilityScore = Math.Round(g.Average(r => r.MaintainabilityScore), 2),
                AvgOverallScore = Math.Round(g.Average(r => r.OverallScore), 2),
                AvgResponseTimeMs = Math.Round(g.Average(r => (double)r.ResponseTimeMs), 0),
                AvgLinesOfCode = Math.Round(g.Average(r => (double)r.LinesOfCode), 0),

                // By complexity tier
                SimplePassRate = Math.Round(g.Where(r => r.ScenarioComplexity == "Simple")
                    .DefaultIfEmpty().Average(r => r?.PassRate ?? 0), 2),
                MediumPassRate = Math.Round(g.Where(r => r.ScenarioComplexity == "Medium")
                    .DefaultIfEmpty().Average(r => r?.PassRate ?? 0), 2),
                ComplexPassRate = Math.Round(g.Where(r => r.ScenarioComplexity == "Complex")
                    .DefaultIfEmpty().Average(r => r?.PassRate ?? 0), 2),
            })
            .OrderByDescending(s => s.AvgOverallScore)
            .ToList();

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        await using var writer = new StreamWriter(outputPath);
        await using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

        csv.WriteRecords(summary);
    }
}
