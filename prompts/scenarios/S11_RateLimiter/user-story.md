# User Story: Rate Limiter Service

**As a** system,  
**I want to** enforce rate limits on API clients using configurable policies,  
**So that** I can prevent abuse and ensure fair resource usage.

## Acceptance Criteria

1. **Register Policy**: Rate limit policies are registered with a name, algorithm, max requests, and time window. Policy names must be unique.

2. **Fixed Window**: In `FixedWindow` mode, requests are counted within fixed time intervals. When the window resets, the count resets to zero.

3. **Sliding Window**: In `SlidingWindow` mode, requests are counted within a rolling window. Old requests that fall outside the window are no longer counted.

4. **Token Bucket**: In `TokenBucket` mode, tokens are replenished over time. `BurstCapacity` determines the maximum tokens available at once. Each request consumes one token.

5. **Check Rate Limit**: The `CheckRateLimit` method checks if a request from a client is allowed under a specific policy. If allowed, the request is recorded and `IsAllowed = true`. If denied, `IsAllowed = false` with `RetryAfter` indicating when to try again.

6. **Remaining Requests**: The result includes the number of remaining requests allowed in the current window.

7. **Statistics**: The `GetStatistics` method returns the total, allowed, and denied request counts for a client under a policy.

8. **Reset Client**: The `ResetLimit` method clears all request records for a specific client under a policy.

9. **Reset Policy**: The `ResetPolicy` method clears all client data for a given policy.

10. **Remove Policy**: The `RemovePolicy` method removes a policy and all associated data. Checking a removed policy returns a not-found error.

11. **Non-Existent Policy**: Checking rate limits against a non-existent policy returns an error.
