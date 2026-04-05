using LlmCodeEval.Contracts.Scenarios.S09_InventoryManagement;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S09_InventoryManagement;

[Scenario("S09_InventoryManagement")]
public class InventoryManagementTests
{
    private readonly IInventoryManagementService? _service;

    public InventoryManagementTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IInventoryManagementService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    [Fact]
    public void AddProduct_ValidInput_ReturnsStockItem()
    {
        EnsureService();
        var productId = Guid.NewGuid();

        var result = _service!.AddProduct(productId, "Test Widget", 100, 10);

        Assert.True(result.Success);
        Assert.Equal(100, result.Data!.QuantityOnHand);
        Assert.Equal(0, result.Data.QuantityReserved);
        Assert.Equal(100, result.Data.QuantityAvailable);
    }

    [Fact]
    public void AdjustStock_AddStock_IncreasesQuantity()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 50, 10);

        var result = _service.AdjustStock(new StockAdjustmentRequest(productId, 25, "Restock"));

        Assert.True(result.Success);
        Assert.Equal(75, result.Data!.QuantityOnHand);
    }

    [Fact]
    public void AdjustStock_RemoveStock_DecreasesQuantity()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 50, 10);

        var result = _service.AdjustStock(new StockAdjustmentRequest(productId, -20, "Sold"));

        Assert.True(result.Success);
        Assert.Equal(30, result.Data!.QuantityOnHand);
    }

    [Fact]
    public void AdjustStock_BelowReserved_Fails()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 50, 10);
        _service.ReserveStock(productId, 30, Guid.NewGuid());

        // Try to remove more than unreserved (50-30=20 unreserved, try to remove 25)
        var result = _service.AdjustStock(new StockAdjustmentRequest(productId, -25, "Oversell"));

        Assert.False(result.Success);
    }

    [Fact]
    public void ReserveStock_ValidAmount_Reserves()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 100, 10);

        var result = _service.ReserveStock(productId, 30, Guid.NewGuid());

        Assert.True(result.Success);
        Assert.Equal(30, result.Data!.Quantity);
        Assert.True(result.Data.IsActive);
    }

    [Fact]
    public void ReserveStock_ExceedsAvailable_Fails()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 10, 5);

        var result = _service.ReserveStock(productId, 15, Guid.NewGuid());

        Assert.False(result.Success);
    }

    [Fact]
    public void ReserveStock_ReducesAvailableQuantity()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 100, 10);

        _service.ReserveStock(productId, 30, Guid.NewGuid());
        var stock = _service.GetStock(productId);

        Assert.Equal(100, stock.Data!.QuantityOnHand);
        Assert.Equal(30, stock.Data.QuantityReserved);
        Assert.Equal(70, stock.Data.QuantityAvailable);
    }

    [Fact]
    public void ConfirmReservation_DeductsStock()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 100, 10);
        var reservation = _service.ReserveStock(productId, 30, Guid.NewGuid()).Data!;

        var result = _service.ConfirmReservation(reservation.ReservationId);

        Assert.True(result.Success);
        Assert.Equal(70, result.Data!.QuantityOnHand);
        Assert.Equal(0, result.Data.QuantityReserved);
        Assert.Equal(70, result.Data.QuantityAvailable);
    }

    [Fact]
    public void CancelReservation_ReleasesStock()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 100, 10);
        var reservation = _service.ReserveStock(productId, 30, Guid.NewGuid()).Data!;

        var result = _service.CancelReservation(reservation.ReservationId);

        Assert.True(result.Success);
        Assert.Equal(100, result.Data!.QuantityOnHand);
        Assert.Equal(0, result.Data.QuantityReserved);
        Assert.Equal(100, result.Data.QuantityAvailable);
    }

    [Fact]
    public void GetLowStockProducts_BelowThreshold_ReturnsProducts()
    {
        EnsureService();
        var lowId = Guid.NewGuid();
        var highId = Guid.NewGuid();
        _service!.AddProduct(lowId, "Low Widget", 5, 10);   // 5 <= 10 threshold
        _service.AddProduct(highId, "High Widget", 50, 10);  // 50 > 10 threshold

        var lowStock = _service.GetLowStockProducts();

        Assert.Contains(lowStock, s => s.ProductId == lowId);
        Assert.DoesNotContain(lowStock, s => s.ProductId == highId);
    }

    [Fact]
    public void AdjustStock_CreatesAuditEntry()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 50, 10);

        _service.AdjustStock(new StockAdjustmentRequest(productId, 25, "Restock delivery"));

        var audit = _service.GetAuditTrail(productId);
        Assert.NotEmpty(audit);
        Assert.Contains(audit, a => a.Reason == "Restock delivery");
    }

    [Fact]
    public void GetStock_NonExistingProduct_ReturnsError()
    {
        EnsureService();
        var result = _service!.GetStock(Guid.NewGuid());

        Assert.False(result.Success);
    }

    [Fact]
    public void MultipleReservations_TracksSeparately()
    {
        EnsureService();
        var productId = Guid.NewGuid();
        _service!.AddProduct(productId, "Widget", 100, 10);

        var r1 = _service.ReserveStock(productId, 20, Guid.NewGuid());
        var r2 = _service.ReserveStock(productId, 30, Guid.NewGuid());

        Assert.True(r1.Success);
        Assert.True(r2.Success);

        var stock = _service.GetStock(productId);
        Assert.Equal(50, stock.Data!.QuantityReserved);
        Assert.Equal(50, stock.Data.QuantityAvailable);
    }
}
