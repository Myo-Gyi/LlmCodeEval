# User Story: Email Notification Service

**As a** system,  
**I want to** send email notifications using templates and direct content,  
**So that** users receive timely and properly formatted communications.

## Acceptance Criteria

1. **Send Email**: The system can send emails with a recipient, subject, and body (plain text or HTML). A unique `MessageId` and `SentAt` timestamp are assigned.

2. **Email Validation**: The `To` address and any CC/BCC addresses must be valid email format. Invalid addresses cause the send to fail with a validation error.

3. **Subject & Body Required**: Subject and body must not be empty.

4. **CC & BCC Support**: Optional CC and BCC recipients are supported. All addresses are validated.

5. **Templated Emails**: The system supports predefined email templates (`Welcome`, `PasswordReset`, `OrderConfirmation`, `AccountDeactivation`). Templates use `{{placeholder}}` syntax for variable substitution.

6. **Template Rendering**: The `RenderTemplate` method returns the rendered email body with all placeholders replaced. Missing placeholders are left as-is or cause an error.

7. **Template Content**: 
   - `Welcome`: "Welcome, {{Name}}! Your account has been created successfully."
   - `PasswordReset`: "Hi {{Name}}, click here to reset your password: {{ResetLink}}"
   - `OrderConfirmation`: "Order {{OrderId}} confirmed. Total: {{Total}}"
   - `AccountDeactivation`: "Your account {{Email}} has been deactivated."

8. **Email Format Validation**: The `IsValidEmail` method validates email format (must contain `@` followed by a domain with at least one dot).

9. **Queue Simulation**: All sent emails are marked as `IsQueued = true` (simulating async send).
