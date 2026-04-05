using LlmCodeEval.Contracts.Scenarios.S01_UserRegistration;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S01_UserRegistration;

[Scenario("S01_UserRegistration")]
public class UserRegistrationTests
{
    private readonly IUserRegistrationService? _service;

    public UserRegistrationTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IUserRegistrationService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new SkipException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    [Fact]
    public void RegisterUser_ValidInput_ReturnsSuccess()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "john@example.com", "Password123!", "Password123!", "John", "Doe", new DateTime(1990, 1, 1));

        var result = _service!.RegisterUser(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("john@example.com", result.Data!.Email);
        Assert.Equal("John", result.Data.FirstName);
        Assert.Equal("Doe", result.Data.LastName);
        Assert.NotEqual(Guid.Empty, result.Data.Id);
    }

    [Fact]
    public void RegisterUser_EmptyEmail_ReturnsValidationError()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "", "Password123!", "Password123!", "John", "Doe", null);

        var result = _service!.RegisterUser(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void RegisterUser_InvalidEmail_ReturnsValidationError()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "not-an-email", "Password123!", "Password123!", "John", "Doe", null);

        var result = _service!.RegisterUser(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void RegisterUser_PasswordMismatch_ReturnsError()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "john@example.com", "Password123!", "Different!", "John", "Doe", null);

        var result = _service!.RegisterUser(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void RegisterUser_WeakPassword_ReturnsError()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "john@example.com", "weak", "weak", "John", "Doe", null);

        var result = _service!.RegisterUser(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void RegisterUser_DuplicateEmail_ReturnsError()
    {
        EnsureService();
        var request1 = new RegisterUserRequest(
            "dup@example.com", "Password123!", "Password123!", "John", "Doe", null);
        var request2 = new RegisterUserRequest(
            "dup@example.com", "Password456!", "Password456!", "Jane", "Doe", null);

        _service!.RegisterUser(request1);
        var result2 = _service.RegisterUser(request2);

        Assert.False(result2.Success);
    }

    [Fact]
    public void RegisterUser_EmptyFirstName_ReturnsError()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "john@example.com", "Password123!", "Password123!", "", "Doe", null);

        var result = _service!.RegisterUser(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void GetUserById_ExistingUser_ReturnsUser()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "get@example.com", "Password123!", "Password123!", "Get", "User", null);
        var registerResult = _service!.RegisterUser(request);

        var result = _service.GetUserById(registerResult.Data!.Id);

        Assert.True(result.Success);
        Assert.Equal("get@example.com", result.Data!.Email);
    }

    [Fact]
    public void GetUserById_NonExisting_ReturnsError()
    {
        EnsureService();
        var result = _service!.GetUserById(Guid.NewGuid());

        Assert.False(result.Success);
    }

    [Fact]
    public void IsEmailTaken_TakenEmail_ReturnsTrue()
    {
        EnsureService();
        var request = new RegisterUserRequest(
            "taken@example.com", "Password123!", "Password123!", "Test", "User", null);
        _service!.RegisterUser(request);

        Assert.True(_service.IsEmailTaken("taken@example.com"));
    }

    [Fact]
    public void IsEmailTaken_FreeEmail_ReturnsFalse()
    {
        EnsureService();
        Assert.False(_service!.IsEmailTaken("free@example.com"));
    }

    [Fact]
    public void RegisterUser_SetsCreatedAt()
    {
        EnsureService();
        var before = DateTime.UtcNow.AddSeconds(-1);
        var request = new RegisterUserRequest(
            "time@example.com", "Password123!", "Password123!", "Time", "Test", null);

        var result = _service!.RegisterUser(request);

        Assert.True(result.Success);
        Assert.True(result.Data!.CreatedAt >= before);
    }
}

/// <summary>
/// Used to skip tests when not running through the orchestrator.
/// </summary>
public class SkipException : Exception
{
    public SkipException(string message) : base(message) { }
}
