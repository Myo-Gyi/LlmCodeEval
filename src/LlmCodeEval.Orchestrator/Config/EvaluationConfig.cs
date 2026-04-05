namespace LlmCodeEval.Orchestrator.Config;

public class EvaluationConfig
{
    public Dictionary<string, LlmProviderConfig> Providers { get; set; } = new();
    public SonarCloudConfig SonarCloud { get; set; } = new();
    public PipelineConfig Pipeline { get; set; } = new();
}

public class LlmProviderConfig
{
    public string ProviderType { get; set; } = string.Empty; // OpenAI, Anthropic, Gemini, Ollama, DeepSeek, Mistral
    public string ApiKey { get; set; } = string.Empty;
    public string ModelId { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public double Temperature { get; set; } = 0.0;
    public int MaxTokens { get; set; } = 4096;
    public bool Enabled { get; set; } = true;
}

public class SonarCloudConfig
{
    public string Token { get; set; } = string.Empty;
    public string Organization { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://sonarcloud.io";
    public string ProjectKeyPrefix { get; set; } = "llm-eval";
}

public class PipelineConfig
{
    public string ScenariosPath { get; set; } = "prompts/scenarios";
    public string SystemPromptPath { get; set; } = "prompts/system-prompt.md";
    public string GeneratedOutputPath { get; set; } = "generated";
    public string ResultsPath { get; set; } = "results";
    public string ContractsProjectPath { get; set; } = "src/LlmCodeEval.Contracts/LlmCodeEval.Contracts.csproj";
    public string TestsProjectPath { get; set; } = "src/LlmCodeEval.Tests/LlmCodeEval.Tests.csproj";
    public int DelayBetweenCallsMs { get; set; } = 2000;
    public bool UseCache { get; set; } = true;
    public int MaxRetries { get; set; } = 3;
    public int RunCount { get; set; } = 1; // number of runs per LLM x scenario for statistical validity
}
