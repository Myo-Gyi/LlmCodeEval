using LlmCodeEval.Contracts.Scenarios.S05_Authentication;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S05_Authentication;

[Scenario("S05_Authentication")]
public class AuthenticationTests
{
    private readonly IAuthenticationService? _service;

    public AuthenticationTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IAuthenticationService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private RegisterRequest ValidRegister() => new(
        Email: "user@example.com",
        Password: "Str0ng!Pass",
        DisplayName: "Test User"
    );

    [Fact]
    public void Register_ValidInput_ReturnsUserInfo()
    {
        EnsureService();
        var result = _service!.Register(ValidRegister());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("user@example.com", result.Data!.Email);
        Assert.Contains("User", result.Data.Roles);
    }

    [Fact]
    public void Register_DuplicateEmail_Fails()
    {
        EnsureService();
        _service!.Register(ValidRegister());
        var result = _service.Register(ValidRegister());
        Assert.False(result.Success);
    }

    [Fact]
    public void Register_WeakPassword_Fails()
    {
        EnsureService();
        var request = ValidRegister() with { Password = "weak" };
        var result = _service!.Register(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void Register_InvalidEmail_Fails()
    {
        EnsureService();
        var request = ValidRegister() with { Email = "not-email" };
        var result = _service!.Register(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void Login_ValidCredentials_ReturnsTokens()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "login@example.com" };
        _service!.Register(reg);

        var result = _service.Login(new LoginRequest("login@example.com", "Str0ng!Pass"));

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.False(string.IsNullOrEmpty(result.Data!.AccessToken));
        Assert.False(string.IsNullOrEmpty(result.Data.RefreshToken));
        Assert.True(result.Data.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void Login_WrongPassword_Fails()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "wrong@example.com" };
        _service!.Register(reg);

        var result = _service.Login(new LoginRequest("wrong@example.com", "WrongPass1!"));
        Assert.False(result.Success);
    }

    [Fact]
    public void Login_NonExistentUser_Fails()
    {
        EnsureService();
        var result = _service!.Login(new LoginRequest("nobody@example.com", "Str0ng!Pass"));
        Assert.False(result.Success);
    }

    [Fact]
    public void RefreshToken_ValidToken_ReturnsNewTokens()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "refresh@example.com" };
        _service!.Register(reg);
        var loginResult = _service.Login(new LoginRequest("refresh@example.com", "Str0ng!Pass"));

        var result = _service.RefreshToken(loginResult.Data!.RefreshToken);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotEqual(loginResult.Data.RefreshToken, result.Data!.RefreshToken);
    }

    [Fact]
    public void RefreshToken_InvalidToken_Fails()
    {
        EnsureService();
        var result = _service!.RefreshToken("invalid-token");
        Assert.False(result.Success);
    }

    [Fact]
    public void RevokeToken_ValidToken_Succeeds()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "revoke@example.com" };
        _service!.Register(reg);
        var loginResult = _service.Login(new LoginRequest("revoke@example.com", "Str0ng!Pass"));

        var revokeResult = _service.RevokeToken(loginResult.Data!.RefreshToken);
        Assert.True(revokeResult.Success);

        var refreshResult = _service.RefreshToken(loginResult.Data.RefreshToken);
        Assert.False(refreshResult.Success);
    }

    [Fact]
    public void ValidateToken_ValidAccessToken_ReturnsUserInfo()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "validate@example.com" };
        _service!.Register(reg);
        var loginResult = _service.Login(new LoginRequest("validate@example.com", "Str0ng!Pass"));

        var result = _service.ValidateToken(loginResult.Data!.AccessToken);

        Assert.True(result.Success);
        Assert.Equal("validate@example.com", result.Data!.Email);
    }

    [Fact]
    public void ValidateToken_InvalidToken_Fails()
    {
        EnsureService();
        var result = _service!.ValidateToken("garbage-token");
        Assert.False(result.Success);
    }

    [Fact]
    public void AssignRole_ValidRole_Succeeds()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "role@example.com" };
        var userResult = _service!.Register(reg);

        var result = _service.AssignRole(userResult.Data!.UserId, "Admin");
        Assert.True(result.Success);

        var loginResult = _service.Login(new LoginRequest("role@example.com", "Str0ng!Pass"));
        Assert.Contains("Admin", loginResult.Data!.Roles);
    }

    [Fact]
    public void AssignRole_InvalidRole_Fails()
    {
        EnsureService();
        var reg = ValidRegister() with { Email = "badrole@example.com" };
        var userResult = _service!.Register(reg);

        var result = _service.AssignRole(userResult.Data!.UserId, "SuperAdmin");
        Assert.False(result.Success);
    }
}
