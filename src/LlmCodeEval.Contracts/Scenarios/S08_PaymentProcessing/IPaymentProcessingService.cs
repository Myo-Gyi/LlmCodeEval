using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S08_PaymentProcessing;

public enum PaymentProvider
{
    Stripe,
    PayPal,
    BankTransfer
}

public enum PaymentStatus
{
    Pending,
    Authorized,
    Captured,
    Failed,
    Refunded,
    PartiallyRefunded
}

public record PaymentRequest(
    Guid OrderId,
    decimal Amount,
    string Currency,
    PaymentProvider Provider,
    string PaymentMethodToken,
    Dictionary<string, string>? Metadata = null
);

public record PaymentDto(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    PaymentProvider Provider,
    PaymentStatus Status,
    string? TransactionId,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    Dictionary<string, string> Metadata
);

public record RefundRequest(
    Guid PaymentId,
    decimal? Amount, // null = full refund
    string Reason
);

public interface IPaymentProcessingService
{
    /// <summary>
    /// Processes a payment through the specified provider.
    /// Uses strategy pattern internally. Validates amount > 0 and valid currency (USD, EUR, GBP).
    /// Implements idempotency: duplicate OrderId+Provider returns existing payment.
    /// </summary>
    Result<PaymentDto> ProcessPayment(PaymentRequest request);

    /// <summary>
    /// Retrieves payment details by payment ID.
    /// </summary>
    Result<PaymentDto> GetPaymentById(Guid paymentId);

    /// <summary>
    /// Processes a full or partial refund. Only Captured payments can be refunded.
    /// Partial refund amount must not exceed the original amount.
    /// </summary>
    Result<PaymentDto> RefundPayment(RefundRequest request);

    /// <summary>
    /// Gets all payments for a specific order.
    /// </summary>
    List<PaymentDto> GetPaymentsByOrder(Guid orderId);

    /// <summary>
    /// Retries a failed payment (up to 3 attempts total).
    /// </summary>
    Result<PaymentDto> RetryPayment(Guid paymentId);

    /// <summary>
    /// Checks if a payment provider is currently available.
    /// Simulated: BankTransfer is unavailable on weekends (Saturday/Sunday).
    /// </summary>
    bool IsProviderAvailable(PaymentProvider provider);
}
