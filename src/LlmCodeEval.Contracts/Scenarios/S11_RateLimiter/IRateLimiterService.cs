using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S11_RateLimiter;

public enum RateLimitAlgorithm
{
    FixedWindow,
    SlidingWindow,
    TokenBucket
}

public record RateLimitPolicy(
    string PolicyName,
    RateLimitAlgorithm Algorithm,
    int MaxRequests,
    TimeSpan Window,
    int? BurstCapacity = null  // Only for TokenBucket
);

public record RateLimitResult(
    bool IsAllowed,
    int RemainingRequests,
    TimeSpan? RetryAfter,
    string PolicyName
);

public record RateLimitStatistics(
    string ClientId,
    string PolicyName,
    int TotalRequests,
    int AllowedRequests,
    int DeniedRequests,
    DateTime WindowStart,
    DateTime WindowEnd
);

public interface IRateLimiterService
{
    /// <summary>
    /// Registers a rate limit policy. Policy names must be unique.
    /// </summary>
    Result RegisterPolicy(RateLimitPolicy policy);

    /// <summary>
    /// Checks if a request from the given client is allowed under the specified policy.
    /// Records the request attempt.
    /// </summary>
    RateLimitResult CheckRateLimit(string clientId, string policyName);

    /// <summary>
    /// Gets the current rate limit statistics for a client under a specific policy.
    /// </summary>
    Result<RateLimitStatistics> GetStatistics(string clientId, string policyName);

    /// <summary>
    /// Resets the rate limit counters for a specific client and policy.
    /// </summary>
    Result ResetLimit(string clientId, string policyName);

    /// <summary>
    /// Resets all rate limit counters for all clients under a policy.
    /// </summary>
    Result ResetPolicy(string policyName);

    /// <summary>
    /// Removes a registered policy and all associated data.
    /// </summary>
    Result RemovePolicy(string policyName);
}
