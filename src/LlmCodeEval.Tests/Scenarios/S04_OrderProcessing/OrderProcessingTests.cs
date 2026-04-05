using LlmCodeEval.Contracts.Scenarios.S04_OrderProcessing;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S04_OrderProcessing;

[Scenario("S04_OrderProcessing")]
public class OrderProcessingTests
{
    private readonly IOrderProcessingService? _service;

    public OrderProcessingTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IOrderProcessingService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private CreateOrderRequest CreateValidOrder() => new(
        CustomerId: Guid.NewGuid(),
        Items:
        [
            new OrderItemRequest(Guid.NewGuid(), "Widget", 25.00m, 2),
            new OrderItemRequest(Guid.NewGuid(), "Gadget", 50.00m, 1)
        ],
        DiscountCode: null,
        ShippingAddress: "123 Main St, City, ST 12345"
    );

    [Fact]
    public void CreateOrder_ValidInput_ReturnsOrder()
    {
        EnsureService();
        var request = CreateValidOrder();

        var result = _service!.CreateOrder(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data!.Items.Count);
        Assert.Equal(OrderStatus.Pending, result.Data.Status);
    }

    [Fact]
    public void CreateOrder_CalculatesSubtotalCorrectly()
    {
        EnsureService();
        var request = CreateValidOrder();

        var result = _service!.CreateOrder(request);

        // 2×$25 + 1×$50 = $100
        Assert.Equal(100.00m, result.Data!.Subtotal);
    }

    [Fact]
    public void CreateOrder_CalculatesTaxAt10Percent()
    {
        EnsureService();
        var request = CreateValidOrder();

        var result = _service!.CreateOrder(request);

        // Tax = 10% of $100 = $10
        Assert.Equal(10.00m, result.Data!.Tax);
        Assert.Equal(110.00m, result.Data.Total);
    }

    [Fact]
    public void CreateOrder_EmptyItems_ReturnsError()
    {
        EnsureService();
        var request = new CreateOrderRequest(Guid.NewGuid(), [], null, "123 Main St");

        var result = _service!.CreateOrder(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void CreateOrder_ZeroQuantity_ReturnsError()
    {
        EnsureService();
        var request = new CreateOrderRequest(
            Guid.NewGuid(),
            [new OrderItemRequest(Guid.NewGuid(), "Widget", 25.00m, 0)],
            null,
            "123 Main St"
        );

        var result = _service!.CreateOrder(request);

        Assert.False(result.Success);
    }

    [Fact]
    public void GetOrderById_ExistingOrder_ReturnsOrder()
    {
        EnsureService();
        var createResult = _service!.CreateOrder(CreateValidOrder());
        var orderId = createResult.Data!.Id;

        var result = _service.GetOrderById(orderId);

        Assert.True(result.Success);
        Assert.Equal(orderId, result.Data!.Id);
    }

    [Fact]
    public void GetOrderById_NonExisting_ReturnsError()
    {
        EnsureService();
        var result = _service!.GetOrderById(Guid.NewGuid());

        Assert.False(result.Success);
    }

    [Fact]
    public void AdvanceOrderStatus_PendingToConfirmed()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        var result = _service.AdvanceOrderStatus(order.Id);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.Confirmed, result.Data!.Status);
    }

    [Fact]
    public void AdvanceOrderStatus_FullWorkflow()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        _service.AdvanceOrderStatus(order.Id); // → Confirmed
        _service.AdvanceOrderStatus(order.Id); // → Processing
        _service.AdvanceOrderStatus(order.Id); // → Shipped
        var result = _service.AdvanceOrderStatus(order.Id); // → Delivered

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.Delivered, result.Data!.Status);
    }

    [Fact]
    public void CancelOrder_PendingOrder_Succeeds()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        var result = _service.CancelOrder(order.Id);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.Cancelled, result.Data!.Status);
    }

    [Fact]
    public void CancelOrder_ShippedOrder_Fails()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;
        _service.AdvanceOrderStatus(order.Id); // Confirmed
        _service.AdvanceOrderStatus(order.Id); // Processing
        _service.AdvanceOrderStatus(order.Id); // Shipped

        var result = _service.CancelOrder(order.Id);

        Assert.False(result.Success);
    }

    [Fact]
    public void ApplyDiscount_Save10_Applies10PercentOff()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        var result = _service.ApplyDiscount(order.Id, "SAVE10");

        Assert.True(result.Success);
        Assert.Equal(10.00m, result.Data!.DiscountAmount); // 10% of $100
        // Total = ($100 - $10) + 10% tax = $90 + $9 = $99
        Assert.Equal(99.00m, result.Data.Total);
    }

    [Fact]
    public void ApplyDiscount_Flat50_Applies50DollarsOff()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        var result = _service.ApplyDiscount(order.Id, "FLAT50");

        Assert.True(result.Success);
        Assert.Equal(50.00m, result.Data!.DiscountAmount);
        // Total = ($100 - $50) + 10% tax = $50 + $5 = $55
        Assert.Equal(55.00m, result.Data.Total);
    }

    [Fact]
    public void ApplyDiscount_InvalidCode_ReturnsError()
    {
        EnsureService();
        var order = _service!.CreateOrder(CreateValidOrder()).Data!;

        var result = _service.ApplyDiscount(order.Id, "INVALID");

        Assert.False(result.Success);
    }

    [Fact]
    public void GetOrdersByCustomer_ReturnsMatchingOrders()
    {
        EnsureService();
        var customerId = Guid.NewGuid();
        var request = CreateValidOrder() with { CustomerId = customerId };

        _service!.CreateOrder(request);
        _service.CreateOrder(request);

        var orders = _service.GetOrdersByCustomer(customerId);

        Assert.Equal(2, orders.Count);
        Assert.All(orders, o => Assert.Equal(customerId, o.CustomerId));
    }

    [Fact]
    public void CreateOrder_LineItemTotals_AreCorrect()
    {
        EnsureService();
        var request = CreateValidOrder();

        var result = _service!.CreateOrder(request);

        Assert.Equal(50.00m, result.Data!.Items[0].LineTotal); // 2 × $25
        Assert.Equal(50.00m, result.Data.Items[1].LineTotal);  // 1 × $50
    }
}
