using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S06_ShoppingCart;

public record CartItemRequest(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity
);

public record CartItemDto(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal
);

public record CartDto(
    Guid CartId,
    Guid CustomerId,
    List<CartItemDto> Items,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal Total,
    string? AppliedPromoCode,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record PromoCodeResult(
    string Code,
    bool IsValid,
    string? Description,
    decimal DiscountAmount
);

public interface IShoppingCartService
{
    /// <summary>
    /// Gets the cart for a customer. Creates an empty cart if none exists.
    /// </summary>
    CartDto GetCart(Guid customerId);

    /// <summary>
    /// Adds an item to the cart. If the product already exists, increments the quantity.
    /// </summary>
    Result<CartDto> AddItem(Guid customerId, CartItemRequest item);

    /// <summary>
    /// Updates the quantity of an item in the cart. Removes the item if quantity is 0.
    /// </summary>
    Result<CartDto> UpdateItemQuantity(Guid customerId, Guid productId, int newQuantity);

    /// <summary>
    /// Removes an item from the cart entirely.
    /// </summary>
    Result<CartDto> RemoveItem(Guid customerId, Guid productId);

    /// <summary>
    /// Clears all items from the cart.
    /// </summary>
    Result<CartDto> ClearCart(Guid customerId);

    /// <summary>
    /// Applies a promo code. Valid codes: "WELCOME10" = 10% off, "SUMMER25" = 25% off,
    /// "FREESHIP" = $0 discount (free shipping flag), "VIP50" = $50 off.
    /// Only one promo code can be active at a time. Tax rate is 8% on discounted subtotal.
    /// </summary>
    Result<PromoCodeResult> ApplyPromoCode(Guid customerId, string promoCode);

    /// <summary>
    /// Removes the currently applied promo code.
    /// </summary>
    Result<CartDto> RemovePromoCode(Guid customerId);
}
