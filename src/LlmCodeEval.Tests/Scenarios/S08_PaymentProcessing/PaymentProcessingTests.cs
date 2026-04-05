using LlmCodeEval.Contracts.Scenarios.S08_PaymentProcessing;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S08_PaymentProcessing;

[Scenario("S08_PaymentProcessing")]
public class PaymentProcessingTests
{
    private readonly IPaymentProcessingService? _service;

    public PaymentProcessingTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IPaymentProcessingService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private PaymentRequest ValidPayment(PaymentProvider provider = PaymentProvider.Stripe) => new(
        OrderId: Guid.NewGuid(),
        Amount: 99.99m,
        Currency: "USD",
        Provider: provider,
        PaymentMethodToken: "tok_valid_123"
    );

    [Fact]
    public void ProcessPayment_ValidStripe_ReturnsSuccess()
    {
        EnsureService();
        var result = _service!.ProcessPayment(ValidPayment());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(99.99m, result.Data!.Amount);
        Assert.Equal("USD", result.Data.Currency);
        Assert.NotEqual(Guid.Empty, result.Data.PaymentId);
    }

    [Fact]
    public void ProcessPayment_ZeroAmount_Fails()
    {
        EnsureService();
        var request = ValidPayment() with { Amount = 0m };
        var result = _service!.ProcessPayment(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void ProcessPayment_NegativeAmount_Fails()
    {
        EnsureService();
        var request = ValidPayment() with { Amount = -10m };
        var result = _service!.ProcessPayment(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void ProcessPayment_InvalidCurrency_Fails()
    {
        EnsureService();
        var request = ValidPayment() with { Currency = "XYZ" };
        var result = _service!.ProcessPayment(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void ProcessPayment_Idempotency_ReturnsSamePayment()
    {
        EnsureService();
        var orderId = Guid.NewGuid();
        var request = ValidPayment() with { OrderId = orderId };

        var result1 = _service!.ProcessPayment(request);
        var result2 = _service.ProcessPayment(request);

        Assert.True(result1.Success);
        Assert.True(result2.Success);
        Assert.Equal(result1.Data!.PaymentId, result2.Data!.PaymentId);
    }

    [Fact]
    public void ProcessPayment_PayPal_ReturnsSuccess()
    {
        EnsureService();
        var result = _service!.ProcessPayment(ValidPayment(PaymentProvider.PayPal));
        Assert.True(result.Success);
    }

    [Fact]
    public void GetPaymentById_Existing_ReturnsPayment()
    {
        EnsureService();
        var created = _service!.ProcessPayment(ValidPayment());
        var result = _service.GetPaymentById(created.Data!.PaymentId);

        Assert.True(result.Success);
        Assert.Equal(created.Data.PaymentId, result.Data!.PaymentId);
    }

    [Fact]
    public void GetPaymentById_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.GetPaymentById(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void RefundPayment_FullRefund_Succeeds()
    {
        EnsureService();
        var payment = _service!.ProcessPayment(ValidPayment());
        var refundRequest = new RefundRequest(payment.Data!.PaymentId, null, "Customer request");
        var result = _service.RefundPayment(refundRequest);

        Assert.True(result.Success);
        Assert.Equal(PaymentStatus.Refunded, result.Data!.Status);
    }

    [Fact]
    public void RefundPayment_PartialRefund_Succeeds()
    {
        EnsureService();
        var payment = _service!.ProcessPayment(ValidPayment());
        var refundRequest = new RefundRequest(payment.Data!.PaymentId, 30m, "Partial refund");
        var result = _service.RefundPayment(refundRequest);

        Assert.True(result.Success);
        Assert.Equal(PaymentStatus.PartiallyRefunded, result.Data!.Status);
    }

    [Fact]
    public void RefundPayment_ExceedsOriginal_Fails()
    {
        EnsureService();
        var payment = _service!.ProcessPayment(ValidPayment());
        var refundRequest = new RefundRequest(payment.Data!.PaymentId, 999m, "Too much");
        var result = _service.RefundPayment(refundRequest);
        Assert.False(result.Success);
    }

    [Fact]
    public void RefundPayment_NonCaptured_Fails()
    {
        EnsureService();
        // Try to refund a non-existent payment
        var result = _service!.RefundPayment(new RefundRequest(Guid.NewGuid(), null, "Reason"));
        Assert.False(result.Success);
    }

    [Fact]
    public void GetPaymentsByOrder_ReturnsRelatedPayments()
    {
        EnsureService();
        var orderId = Guid.NewGuid();
        _service!.ProcessPayment(ValidPayment() with { OrderId = orderId });

        var payments = _service.GetPaymentsByOrder(orderId);
        Assert.NotEmpty(payments);
        Assert.All(payments, p => Assert.Equal(orderId, p.OrderId));
    }

    [Fact]
    public void IsProviderAvailable_Stripe_AlwaysTrue()
    {
        EnsureService();
        Assert.True(_service!.IsProviderAvailable(PaymentProvider.Stripe));
    }

    [Fact]
    public void IsProviderAvailable_PayPal_AlwaysTrue()
    {
        EnsureService();
        Assert.True(_service!.IsProviderAvailable(PaymentProvider.PayPal));
    }
}
