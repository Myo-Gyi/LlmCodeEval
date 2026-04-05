using LlmCodeEval.Contracts.Scenarios.S11_RateLimiter;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S11_RateLimiter;

[Scenario("S11_RateLimiter")]
public class RateLimiterTests
{
    private readonly IRateLimiterService? _service;

    public RateLimiterTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IRateLimiterService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    [Fact]
    public void RegisterPolicy_ValidPolicy_Succeeds()
    {
        EnsureService();
        var policy = new RateLimitPolicy("TestPolicy", RateLimitAlgorithm.FixedWindow, 10, TimeSpan.FromMinutes(1));
        var result = _service!.RegisterPolicy(policy);
        Assert.True(result.Success);
    }

    [Fact]
    public void RegisterPolicy_DuplicateName_Fails()
    {
        EnsureService();
        var policy = new RateLimitPolicy("DupPolicy", RateLimitAlgorithm.FixedWindow, 10, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);
        var result = _service.RegisterPolicy(policy);
        Assert.False(result.Success);
    }

    [Fact]
    public void CheckRateLimit_UnderLimit_AllowsRequest()
    {
        EnsureService();
        var policy = new RateLimitPolicy("AllowPolicy", RateLimitAlgorithm.FixedWindow, 5, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        var result = _service.CheckRateLimit("client1", "AllowPolicy");

        Assert.True(result.IsAllowed);
        Assert.True(result.RemainingRequests >= 0);
    }

    [Fact]
    public void CheckRateLimit_ExceedsLimit_DeniesRequest()
    {
        EnsureService();
        var policy = new RateLimitPolicy("StrictPolicy", RateLimitAlgorithm.FixedWindow, 3, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        for (int i = 0; i < 3; i++)
            _service.CheckRateLimit("client2", "StrictPolicy");

        var result = _service.CheckRateLimit("client2", "StrictPolicy");

        Assert.False(result.IsAllowed);
        Assert.Equal(0, result.RemainingRequests);
        Assert.NotNull(result.RetryAfter);
    }

    [Fact]
    public void CheckRateLimit_DifferentClients_IndependentLimits()
    {
        EnsureService();
        var policy = new RateLimitPolicy("MultiClientPolicy", RateLimitAlgorithm.FixedWindow, 2, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        _service.CheckRateLimit("clientA", "MultiClientPolicy");
        _service.CheckRateLimit("clientA", "MultiClientPolicy");
        var deniedA = _service.CheckRateLimit("clientA", "MultiClientPolicy");

        var allowedB = _service.CheckRateLimit("clientB", "MultiClientPolicy");

        Assert.False(deniedA.IsAllowed);
        Assert.True(allowedB.IsAllowed);
    }

    [Fact]
    public void CheckRateLimit_SlidingWindow_AllowsRequest()
    {
        EnsureService();
        var policy = new RateLimitPolicy("SlidingPolicy", RateLimitAlgorithm.SlidingWindow, 5, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        var result = _service.CheckRateLimit("client3", "SlidingPolicy");
        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void CheckRateLimit_TokenBucket_AllowsBurst()
    {
        EnsureService();
        var policy = new RateLimitPolicy("BucketPolicy", RateLimitAlgorithm.TokenBucket, 5, TimeSpan.FromMinutes(1), BurstCapacity: 10);
        _service!.RegisterPolicy(policy);

        // Should allow burst up to capacity
        bool allAllowed = true;
        for (int i = 0; i < 10; i++)
        {
            var r = _service.CheckRateLimit("client4", "BucketPolicy");
            if (!r.IsAllowed) allAllowed = false;
        }
        Assert.True(allAllowed);

        // Next request should be denied (bucket exhausted)
        var denied = _service.CheckRateLimit("client4", "BucketPolicy");
        Assert.False(denied.IsAllowed);
    }

    [Fact]
    public void GetStatistics_ReturnsCorrectCounts()
    {
        EnsureService();
        var policy = new RateLimitPolicy("StatsPolicy", RateLimitAlgorithm.FixedWindow, 2, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        _service.CheckRateLimit("statsClient", "StatsPolicy"); // allowed
        _service.CheckRateLimit("statsClient", "StatsPolicy"); // allowed
        _service.CheckRateLimit("statsClient", "StatsPolicy"); // denied

        var result = _service.GetStatistics("statsClient", "StatsPolicy");

        Assert.True(result.Success);
        Assert.Equal(3, result.Data!.TotalRequests);
        Assert.Equal(2, result.Data.AllowedRequests);
        Assert.Equal(1, result.Data.DeniedRequests);
    }

    [Fact]
    public void ResetLimit_ClearsCounters()
    {
        EnsureService();
        var policy = new RateLimitPolicy("ResetPolicy", RateLimitAlgorithm.FixedWindow, 2, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        _service.CheckRateLimit("resetClient", "ResetPolicy");
        _service.CheckRateLimit("resetClient", "ResetPolicy");
        _service.CheckRateLimit("resetClient", "ResetPolicy"); // denied

        var resetResult = _service.ResetLimit("resetClient", "ResetPolicy");
        Assert.True(resetResult.Success);

        var afterReset = _service.CheckRateLimit("resetClient", "ResetPolicy");
        Assert.True(afterReset.IsAllowed);
    }

    [Fact]
    public void ResetPolicy_ClearsAllClients()
    {
        EnsureService();
        var policy = new RateLimitPolicy("ResetAllPolicy", RateLimitAlgorithm.FixedWindow, 1, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        _service.CheckRateLimit("x", "ResetAllPolicy");
        _service.CheckRateLimit("y", "ResetAllPolicy");

        var result = _service.ResetPolicy("ResetAllPolicy");
        Assert.True(result.Success);

        Assert.True(_service.CheckRateLimit("x", "ResetAllPolicy").IsAllowed);
        Assert.True(_service.CheckRateLimit("y", "ResetAllPolicy").IsAllowed);
    }

    [Fact]
    public void RemovePolicy_ExistingPolicy_Succeeds()
    {
        EnsureService();
        var policy = new RateLimitPolicy("RemoveMe", RateLimitAlgorithm.FixedWindow, 5, TimeSpan.FromMinutes(1));
        _service!.RegisterPolicy(policy);

        var result = _service.RemovePolicy("RemoveMe");
        Assert.True(result.Success);
    }

    [Fact]
    public void RemovePolicy_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.RemovePolicy("Ghost");
        Assert.False(result.Success);
    }
}
