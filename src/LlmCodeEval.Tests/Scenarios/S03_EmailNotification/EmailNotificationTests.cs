using LlmCodeEval.Contracts.Scenarios.S03_EmailNotification;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S03_EmailNotification;

[Scenario("S03_EmailNotification")]
public class EmailNotificationTests
{
    private readonly IEmailNotificationService? _service;

    public EmailNotificationTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IEmailNotificationService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    [Fact]
    public void SendEmail_ValidRequest_ReturnsSuccess()
    {
        EnsureService();
        var request = new EmailRequest("user@example.com", "Test Subject", "Test body");
        var result = _service!.SendEmail(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("user@example.com", result.Data!.To);
        Assert.NotEqual(Guid.Empty, result.Data.MessageId);
    }

    [Fact]
    public void SendEmail_InvalidTo_Fails()
    {
        EnsureService();
        var request = new EmailRequest("not-an-email", "Subject", "Body");
        var result = _service!.SendEmail(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void SendEmail_EmptySubject_Fails()
    {
        EnsureService();
        var request = new EmailRequest("user@example.com", "", "Body");
        var result = _service!.SendEmail(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void SendEmail_EmptyBody_Fails()
    {
        EnsureService();
        var request = new EmailRequest("user@example.com", "Subject", "");
        var result = _service!.SendEmail(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void SendEmail_WithCc_ReturnsSuccess()
    {
        EnsureService();
        var request = new EmailRequest("user@example.com", "Subject", "Body",
            CcRecipients: ["cc@example.com"]);
        var result = _service!.SendEmail(request);
        Assert.True(result.Success);
    }

    [Fact]
    public void SendEmail_InvalidCc_Fails()
    {
        EnsureService();
        var request = new EmailRequest("user@example.com", "Subject", "Body",
            CcRecipients: ["bad-email"]);
        var result = _service!.SendEmail(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void SendTemplatedEmail_Welcome_ReturnsSuccess()
    {
        EnsureService();
        var request = new TemplatedEmailRequest("user@example.com", EmailTemplate.Welcome,
            new Dictionary<string, string> { { "Name", "John" } });
        var result = _service!.SendTemplatedEmail(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
    }

    [Fact]
    public void SendTemplatedEmail_InvalidEmail_Fails()
    {
        EnsureService();
        var request = new TemplatedEmailRequest("invalid", EmailTemplate.Welcome,
            new Dictionary<string, string> { { "Name", "John" } });
        var result = _service!.SendTemplatedEmail(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void RenderTemplate_Welcome_ContainsPlaceholderValues()
    {
        EnsureService();
        var placeholders = new Dictionary<string, string> { { "Name", "Alice" } };
        var result = _service!.RenderTemplate(EmailTemplate.Welcome, placeholders);

        Assert.True(result.Success);
        Assert.Contains("Alice", result.Data!);
    }

    [Fact]
    public void RenderTemplate_PasswordReset_ContainsPlaceholderValues()
    {
        EnsureService();
        var placeholders = new Dictionary<string, string> { { "ResetLink", "https://example.com/reset" } };
        var result = _service!.RenderTemplate(EmailTemplate.PasswordReset, placeholders);

        Assert.True(result.Success);
        Assert.Contains("https://example.com/reset", result.Data!);
    }

    [Fact]
    public void IsValidEmail_ValidEmail_ReturnsTrue()
    {
        EnsureService();
        Assert.True(_service!.IsValidEmail("test@example.com"));
    }

    [Fact]
    public void IsValidEmail_InvalidEmail_ReturnsFalse()
    {
        EnsureService();
        Assert.False(_service!.IsValidEmail("not-an-email"));
        Assert.False(_service.IsValidEmail(""));
        Assert.False(_service.IsValidEmail("@example.com"));
    }
}
