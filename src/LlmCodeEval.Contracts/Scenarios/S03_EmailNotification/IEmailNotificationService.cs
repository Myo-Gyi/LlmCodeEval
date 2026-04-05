using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S03_EmailNotification;

public enum EmailTemplate
{
    Welcome,
    PasswordReset,
    OrderConfirmation,
    AccountDeactivation
}

public record EmailRequest(
    string To,
    string Subject,
    string Body,
    bool IsHtml = false,
    List<string>? CcRecipients = null,
    List<string>? BccRecipients = null
);

public record TemplatedEmailRequest(
    string To,
    EmailTemplate Template,
    Dictionary<string, string> Placeholders
);

public record EmailResult(
    Guid MessageId,
    string To,
    string Subject,
    DateTime SentAt,
    bool IsQueued
);

public interface IEmailNotificationService
{
    /// <summary>
    /// Sends a plain or HTML email. Validates email addresses and content.
    /// </summary>
    Result<EmailResult> SendEmail(EmailRequest request);

    /// <summary>
    /// Sends an email using a predefined template with placeholder substitution.
    /// </summary>
    Result<EmailResult> SendTemplatedEmail(TemplatedEmailRequest request);

    /// <summary>
    /// Retrieves the rendered content for a template with given placeholders (preview).
    /// </summary>
    Result<string> RenderTemplate(EmailTemplate template, Dictionary<string, string> placeholders);

    /// <summary>
    /// Validates an email address format.
    /// </summary>
    bool IsValidEmail(string email);
}
