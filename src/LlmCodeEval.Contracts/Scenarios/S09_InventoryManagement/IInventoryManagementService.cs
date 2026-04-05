using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S09_InventoryManagement;

public record StockItem(
    Guid ProductId,
    string ProductName,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderThreshold,
    DateTime LastUpdated
);

public record StockAdjustmentRequest(
    Guid ProductId,
    int QuantityChange,  // positive = add stock, negative = remove
    string Reason
);

public record ReservationDto(
    Guid ReservationId,
    Guid ProductId,
    int Quantity,
    Guid OrderId,
    DateTime ReservedAt,
    DateTime ExpiresAt,
    bool IsActive
);

public record AuditEntry(
    Guid Id,
    Guid ProductId,
    string Action,
    int QuantityBefore,
    int QuantityAfter,
    string Reason,
    DateTime Timestamp
);

public interface IInventoryManagementService
{
    /// <summary>
    /// Adds a new product to inventory with initial stock.
    /// </summary>
    Result<StockItem> AddProduct(Guid productId, string productName, int initialQuantity, int reorderThreshold);

    /// <summary>
    /// Gets the current stock information for a product.
    /// </summary>
    Result<StockItem> GetStock(Guid productId);

    /// <summary>
    /// Adjusts stock quantity (add or remove). Quantity cannot go below reserved amount.
    /// Creates an audit trail entry.
    /// </summary>
    Result<StockItem> AdjustStock(StockAdjustmentRequest request);

    /// <summary>
    /// Reserves stock for an order. Reserved stock reduces available quantity.
    /// Reservation expires after 30 minutes. Cannot reserve more than available.
    /// </summary>
    Result<ReservationDto> ReserveStock(Guid productId, int quantity, Guid orderId);

    /// <summary>
    /// Confirms a reservation, permanently deducting the stock. Reservation must be active.
    /// </summary>
    Result<StockItem> ConfirmReservation(Guid reservationId);

    /// <summary>
    /// Cancels a reservation, releasing the reserved stock back to available.
    /// </summary>
    Result<StockItem> CancelReservation(Guid reservationId);

    /// <summary>
    /// Returns all products whose available quantity is at or below their reorder threshold.
    /// </summary>
    List<StockItem> GetLowStockProducts();

    /// <summary>
    /// Gets the audit trail for a specific product.
    /// </summary>
    List<AuditEntry> GetAuditTrail(Guid productId);
}
