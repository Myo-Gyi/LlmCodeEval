using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S04_OrderProcessing;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Processing,
    Shipped,
    Delivered,
    Cancelled,
    Refunded
}

public record OrderItemRequest(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity
);

public record CreateOrderRequest(
    Guid CustomerId,
    List<OrderItemRequest> Items,
    string? DiscountCode,
    string ShippingAddress
);

public record OrderItemDto(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal
);

public record OrderDto(
    Guid Id,
    Guid CustomerId,
    List<OrderItemDto> Items,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal Tax,
    decimal Total,
    OrderStatus Status,
    string ShippingAddress,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public interface IOrderProcessingService
{
    /// <summary>
    /// Creates a new order. Validates items, checks inventory availability,
    /// calculates subtotal/discount/tax/total, and sets status to Pending.
    /// Tax rate is 10% on the discounted subtotal.
    /// </summary>
    Result<OrderDto> CreateOrder(CreateOrderRequest request);

    /// <summary>
    /// Retrieves an order by its unique identifier.
    /// </summary>
    Result<OrderDto> GetOrderById(Guid orderId);

    /// <summary>
    /// Cancels an order. Only Pending or Confirmed orders can be cancelled.
    /// </summary>
    Result<OrderDto> CancelOrder(Guid orderId);

    /// <summary>
    /// Advances the order to the next status in the workflow:
    /// Pending → Confirmed → Processing → Shipped → Delivered.
    /// </summary>
    Result<OrderDto> AdvanceOrderStatus(Guid orderId);

    /// <summary>
    /// Applies a discount code and recalculates order totals.
    /// Valid codes: "SAVE10" = 10% off, "SAVE20" = 20% off, "FLAT50" = $50 off.
    /// </summary>
    Result<OrderDto> ApplyDiscount(Guid orderId, string discountCode);

    /// <summary>
    /// Gets all orders for a specific customer.
    /// </summary>
    List<OrderDto> GetOrdersByCustomer(Guid customerId);
}
