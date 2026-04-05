using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S05_Authentication;

public record LoginRequest(string Email, string Password);

public record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    List<string> Roles
);

public record RegisterRequest(
    string Email,
    string Password,
    string DisplayName,
    List<string>? Roles = null
);

public record UserInfo(
    Guid UserId,
    string Email,
    string DisplayName,
    List<string> Roles,
    DateTime CreatedAt
);

public interface IAuthenticationService
{
    /// <summary>
    /// Registers a new user with email and password. Default role is "User".
    /// Password must be at least 8 characters with uppercase, lowercase, digit, and special char.
    /// </summary>
    Result<UserInfo> Register(RegisterRequest request);

    /// <summary>
    /// Authenticates a user and returns JWT access token + refresh token.
    /// Access token expires in 15 minutes. Refresh token expires in 7 days.
    /// </summary>
    Result<TokenResponse> Login(LoginRequest request);

    /// <summary>
    /// Generates a new access token using a valid refresh token.
    /// The old refresh token is invalidated (rotation).
    /// </summary>
    Result<TokenResponse> RefreshToken(string refreshToken);

    /// <summary>
    /// Invalidates a refresh token (logout).
    /// </summary>
    Result RevokeToken(string refreshToken);

    /// <summary>
    /// Validates an access token and returns the associated user info.
    /// </summary>
    Result<UserInfo> ValidateToken(string accessToken);

    /// <summary>
    /// Assigns a role to a user. Valid roles: "User", "Admin", "Manager".
    /// </summary>
    Result AssignRole(Guid userId, string role);
}
