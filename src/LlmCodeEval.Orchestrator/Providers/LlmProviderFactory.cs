using LlmCodeEval.Orchestrator.Config;
using Microsoft.Extensions.AI;
using OpenAI;
using OllamaSharp;
using System.ClientModel;

namespace LlmCodeEval.Orchestrator.Providers;

public static class LlmProviderFactory
{
    public static IChatClient Create(string providerName, LlmProviderConfig config)
    {
        return config.ProviderType.ToLowerInvariant() switch
        {
            "openai" => CreateOpenAiClient(config),
            "deepseek" => CreateOpenAiCompatibleClient(config),
            "anthropic" => CreateAnthropicClient(config),
            "gemini" => CreateGeminiClient(config),
            "ollama" => CreateOllamaClient(config),
            "mistral" => CreateMistralClient(config),
            _ => throw new NotSupportedException($"Provider type '{config.ProviderType}' is not supported.")
        };
    }

    private static IChatClient CreateOpenAiClient(LlmProviderConfig config)
    {
        var client = new OpenAIClient(new ApiKeyCredential(config.ApiKey));
        return client.GetChatClient(config.ModelId).AsIChatClient();
    }

    private static IChatClient CreateOpenAiCompatibleClient(LlmProviderConfig config)
    {
        var options = new OpenAIClientOptions();
        if (!string.IsNullOrEmpty(config.Endpoint))
        {
            options.Endpoint = new Uri(config.Endpoint);
        }

        var client = new OpenAIClient(new ApiKeyCredential(config.ApiKey), options);
        return client.GetChatClient(config.ModelId).AsIChatClient();
    }

    private static IChatClient CreateAnthropicClient(LlmProviderConfig config)
    {
        // Anthropic.SDK natively implements IChatClient via .Messages
        return new Anthropic.SDK.AnthropicClient(config.ApiKey).Messages;
    }

    private static IChatClient CreateGeminiClient(LlmProviderConfig config)
    {
        return new Mscc.GenerativeAI.Microsoft.GeminiChatClient(
            config.ApiKey, config.ModelId, (Microsoft.Extensions.Logging.ILogger?)null);
    }

    private static IChatClient CreateOllamaClient(LlmProviderConfig config)
    {
        var uri = new Uri(config.Endpoint ?? "http://localhost:11434");
        return new OllamaApiClient(uri, config.ModelId);
    }

    private static IChatClient CreateMistralClient(LlmProviderConfig config)
    {
        // Mistral.SDK natively implements IChatClient via .Completions
        return new Mistral.SDK.MistralClient(config.ApiKey).Completions;
    }
}
