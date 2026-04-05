# User Story: Inventory Management Service

**As a** warehouse manager,  
**I want to** track stock levels, reserve inventory for orders, and audit changes,  
**So that** I can prevent overselling and maintain accurate records.

## Acceptance Criteria

1. **Add Product**: Products are added to inventory with a product ID, name, initial quantity, and reorder threshold. Returns a `StockItem` with `QuantityOnHand`, `QuantityReserved = 0`, and `QuantityAvailable = QuantityOnHand`.

2. **Get Stock**: Stock information can be retrieved by product ID. Non-existent products return an error.

3. **Adjust Stock**: Stock can be increased (positive change) or decreased (negative change). The quantity on hand cannot go below the currently reserved amount. Each adjustment creates an audit trail entry.

4. **Reserve Stock**: Stock can be reserved for an order. The reserved amount reduces `QuantityAvailable` (`QuantityOnHand - QuantityReserved`). Cannot reserve more than available. Reservations expire after 30 minutes and have a unique reservation ID.

5. **Confirm Reservation**: Confirming a reservation permanently deducts the reserved quantity from `QuantityOnHand` and reduces `QuantityReserved`. The reservation must be active (not expired or already confirmed/cancelled).

6. **Cancel Reservation**: Cancelling a reservation releases the reserved stock back to available. Reduces `QuantityReserved`.

7. **Low Stock Alert**: The `GetLowStockProducts` method returns all products whose `QuantityAvailable` is at or below their `ReorderThreshold`.

8. **Audit Trail**: Every stock adjustment records: product ID, action description, quantity before, quantity after, reason, and timestamp.

9. **Multiple Reservations**: A product can have multiple active reservations from different orders. Reserved quantities accumulate.

10. **Non-existent Product**: Adjusting, reserving, or querying a non-existent product returns an error.
