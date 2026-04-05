using LlmCodeEval.Contracts.Scenarios.S06_ShoppingCart;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S06_ShoppingCart;

[Scenario("S06_ShoppingCart")]
public class ShoppingCartTests
{
    private readonly IShoppingCartService? _service;

    public ShoppingCartTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IShoppingCartService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private readonly Guid _customerId = Guid.NewGuid();

    private CartItemRequest SampleItem(string name = "Widget", decimal price = 25m, int qty = 2) =>
        new(Guid.NewGuid(), name, price, qty);

    [Fact]
    public void GetCart_NewCustomer_ReturnsEmptyCart()
    {
        EnsureService();
        var cart = _service!.GetCart(_customerId);

        Assert.NotNull(cart);
        Assert.Equal(_customerId, cart.CustomerId);
        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public void AddItem_ValidItem_IncreasesCart()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var result = _service!.AddItem(cid, SampleItem());

        Assert.True(result.Success);
        Assert.Single(result.Data!.Items);
        Assert.True(result.Data.Subtotal > 0);
    }

    [Fact]
    public void AddItem_SameProduct_IncrementsQuantity()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var item1 = new CartItemRequest(productId, "Widget", 25m, 2);
        var item2 = new CartItemRequest(productId, "Widget", 25m, 3);

        _service!.AddItem(cid, item1);
        var result = _service.AddItem(cid, item2);

        Assert.True(result.Success);
        var cartItem = Assert.Single(result.Data!.Items);
        Assert.Equal(5, cartItem.Quantity);
    }

    [Fact]
    public void UpdateItemQuantity_SetToZero_RemovesItem()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(productId, "Widget", 25m, 2));

        var result = _service.UpdateItemQuantity(cid, productId, 0);

        Assert.True(result.Success);
        Assert.Empty(result.Data!.Items);
    }

    [Fact]
    public void UpdateItemQuantity_ValidQuantity_Updates()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(productId, "Widget", 25m, 2));

        var result = _service.UpdateItemQuantity(cid, productId, 5);

        Assert.True(result.Success);
        Assert.Equal(5, result.Data!.Items.First().Quantity);
    }

    [Fact]
    public void RemoveItem_ExistingItem_Succeeds()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(productId, "Widget", 25m, 2));

        var result = _service.RemoveItem(cid, productId);

        Assert.True(result.Success);
        Assert.Empty(result.Data!.Items);
    }

    [Fact]
    public void RemoveItem_NonExistentProduct_Fails()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        var result = _service!.RemoveItem(cid, Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void ClearCart_WithItems_EmptiesCart()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, SampleItem());

        var result = _service.ClearCart(cid);

        Assert.True(result.Success);
        Assert.Empty(result.Data!.Items);
        Assert.Equal(0m, result.Data.Subtotal);
    }

    [Fact]
    public void ApplyPromoCode_WELCOME10_Gives10PercentOff()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(Guid.NewGuid(), "Item", 100m, 1));

        var result = _service.ApplyPromoCode(cid, "WELCOME10");

        Assert.True(result.Success);
        Assert.True(result.Data!.IsValid);
        Assert.Equal(10m, result.Data.DiscountAmount);

        var cart = _service.GetCart(cid);
        Assert.Equal("WELCOME10", cart.AppliedPromoCode);
        Assert.Equal(10m, cart.DiscountAmount);
    }

    [Fact]
    public void ApplyPromoCode_VIP50_Gives50DollarsOff()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(Guid.NewGuid(), "Item", 200m, 1));

        var result = _service.ApplyPromoCode(cid, "VIP50");

        Assert.True(result.Success);
        Assert.True(result.Data!.IsValid);
        Assert.Equal(50m, result.Data.DiscountAmount);
    }

    [Fact]
    public void ApplyPromoCode_Invalid_Fails()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, SampleItem());

        var result = _service.ApplyPromoCode(cid, "FAKECODE");

        Assert.True(result.Success); // returns result, but IsValid is false
        Assert.False(result.Data!.IsValid);
    }

    [Fact]
    public void Cart_TaxCalculation_Is8Percent()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(Guid.NewGuid(), "Item", 100m, 1));

        var cart = _service.GetCart(cid);
        Assert.Equal(8m, cart.TaxAmount);
        Assert.Equal(108m, cart.Total);
    }

    [Fact]
    public void Cart_TaxOnDiscountedSubtotal()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(Guid.NewGuid(), "Item", 100m, 1));
        _service.ApplyPromoCode(cid, "WELCOME10"); // 10% = $10 off

        var cart = _service.GetCart(cid);
        // Subtotal 100, discount 10, taxable = 90, tax = 90*0.08 = 7.20
        Assert.Equal(90m * 0.08m, cart.TaxAmount);
    }

    [Fact]
    public void RemovePromoCode_RemovesDiscount()
    {
        EnsureService();
        var cid = Guid.NewGuid();
        _service!.AddItem(cid, new CartItemRequest(Guid.NewGuid(), "Item", 100m, 1));
        _service.ApplyPromoCode(cid, "WELCOME10");
        var result = _service.RemovePromoCode(cid);

        Assert.True(result.Success);
        Assert.Null(result.Data!.AppliedPromoCode);
        Assert.Equal(0m, result.Data.DiscountAmount);
    }
}
