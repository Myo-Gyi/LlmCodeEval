# User Story: Order Processing Service

**As a** customer,  
**I want to** place and manage orders,  
**So that** I can purchase products and track my order status.

## Acceptance Criteria

1. **Create Order**: Orders are created with a customer ID, list of items, optional discount code, and shipping address. Each order gets a unique ID, `CreatedAt` timestamp, and starts in `Pending` status.

2. **Item Validation**: Orders must have at least one item. Each item must have a positive quantity and non-negative price.

3. **Price Calculation**: 
   - `Subtotal` = sum of all `(UnitPrice × Quantity)` for each item.
   - `LineTotal` for each item = `UnitPrice × Quantity`.
   - `Tax` = 10% of the discounted subtotal (`Subtotal - DiscountAmount`).
   - `Total` = `Subtotal - DiscountAmount + Tax`.

4. **Discount Codes**:
   - `"SAVE10"` = 10% off subtotal.
   - `"SAVE20"` = 20% off subtotal.
   - `"FLAT50"` = $50 flat discount off subtotal.
   - Invalid codes return an error.

5. **Order Status Workflow**: Orders follow a linear status flow: `Pending → Confirmed → Processing → Shipped → Delivered`. The `AdvanceOrderStatus` method moves the order to the next step.

6. **Cancellation**: Only `Pending` or `Confirmed` orders can be cancelled. Attempting to cancel `Shipped` or `Delivered` orders fails.

7. **Order Retrieval**: Orders can be retrieved by ID. Non-existent IDs return an error.

8. **Customer Orders**: The `GetOrdersByCustomer` method returns all orders for a given customer ID.

9. **Shipping Address**: The shipping address is required and must not be empty.

10. **Discount Application**: The `ApplyDiscount` method can be called after order creation to apply or change a discount code. It recalculates all totals.
