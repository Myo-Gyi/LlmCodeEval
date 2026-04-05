namespace LlmCodeEval.Orchestrator.Results;

public class EvaluationResult
{
    // Identifiers
    public string LlmName { get; set; } = string.Empty;
    public string ScenarioId { get; set; } = string.Empty;
    public string ScenarioComplexity { get; set; } = string.Empty; // Simple, Medium, Complex
    public int RunIndex { get; set; }

    // LLM Response
    public long ResponseTimeMs { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }

    // Compilation
    public bool CompilationSuccess { get; set; }
    public string? CompilationErrors { get; set; }
    public long BuildTimeMs { get; set; }

    // Test Results
    public int TotalTests { get; set; }
    public int TestsPassed { get; set; }
    public int TestsFailed { get; set; }
    public double PassRate { get; set; }
    public long TestTimeMs { get; set; }

    // SonarCloud Metrics
    public int CodeSmells { get; set; }
    public int CognitiveComplexity { get; set; }
    public double DuplicatedLinesDensity { get; set; }
    public int TechnicalDebtMinutes { get; set; }
    public string MaintainabilityRating { get; set; } = string.Empty;
    public int LinesOfCode { get; set; }
    public int CyclomaticComplexity { get; set; }
    public int Bugs { get; set; }
    public int Vulnerabilities { get; set; }
    public string SecurityRating { get; set; } = string.Empty;
    public string ReliabilityRating { get; set; } = string.Empty;

    // Computed Scores
    public double FunctionalScore => PassRate;
    public double CompilationScore => CompilationSuccess ? 100.0 : 0.0;
    public double MaintainabilityScore => ComputeMaintainabilityScore();
    public double OverallScore => 0.50 * FunctionalScore + 0.10 * CompilationScore + 0.40 * MaintainabilityScore;

    public DateTime EvaluatedAt { get; set; } = DateTime.UtcNow;

    private double ComputeMaintainabilityScore()
    {
        // Convert letter rating to score: A=100, B=80, C=60, D=40, E=20
        var ratingScore = MaintainabilityRating switch
        {
            "A" => 100.0,
            "B" => 80.0,
            "C" => 60.0,
            "D" => 40.0,
            "E" => 20.0,
            _ => 0.0
        };

        // Duplication penalty: 0% dup = 100, 100% dup = 0
        var dupScore = Math.Max(0, 100.0 - DuplicatedLinesDensity);

        // Cognitive complexity per LOC (lower is better). Cap at 1.0
        var ccPerLoc = LinesOfCode > 0 ? Math.Min(1.0, (double)CognitiveComplexity / LinesOfCode) : 0;
        var ccScore = (1.0 - ccPerLoc) * 100.0;

        // Weighted combination
        return 0.50 * ratingScore + 0.25 * dupScore + 0.25 * ccScore;
    }
}

public class CompilationResult
{
    public bool Success { get; set; }
    public string? DllPath { get; set; }
    public string? Errors { get; set; }
    public string? Output { get; set; }
    public long BuildTimeMs { get; set; }
}

public class TestResult
{
    public int TotalTests { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Errors { get; set; }
    public double PassRate { get; set; }
    public long TestTimeMs { get; set; }
    public string? Output { get; set; }
    public List<IndividualTestResult> IndividualResults { get; set; } = [];
}

public class IndividualTestResult
{
    public string TestName { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public string? StackTrace { get; set; }
}

public class SonarResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string ProjectKey { get; set; } = string.Empty;

    public int CodeSmells { get; set; }
    public int CognitiveComplexity { get; set; }
    public double DuplicatedLinesDensity { get; set; }
    public int TechnicalDebtMinutes { get; set; }
    public string MaintainabilityRating { get; set; } = string.Empty;
    public int LinesOfCode { get; set; }
    public int CyclomaticComplexity { get; set; }
    public int Bugs { get; set; }
    public int Vulnerabilities { get; set; }
    public string SecurityRating { get; set; } = string.Empty;
    public string ReliabilityRating { get; set; } = string.Empty;

    public Dictionary<string, string> RawMetrics { get; set; } = new();

    public static SonarResult Failed(string error) => new() { Success = false, ErrorMessage = error };
}
