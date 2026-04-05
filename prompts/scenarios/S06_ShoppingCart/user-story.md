# User Story: Shopping Cart Service

**As a** customer,  
**I want to** manage a shopping cart with items and promo codes,  
**So that** I can review and adjust my purchases before checkout.

## Acceptance Criteria

1. **Get Cart**: Each customer has one cart. If no cart exists, an empty cart is created automatically with a new `CartId`, `CreatedAt`, and `UpdatedAt` timestamps.

2. **Add Item**: Items are added with product ID, name, unit price, and quantity. If the same product already exists in the cart, the quantity is incremented (not duplicated).

3. **Update Quantity**: The quantity of an item can be updated. If set to 0, the item is removed from the cart.

4. **Remove Item**: A specific item can be removed from the cart by product ID. Removing a non-existent item returns an error.

5. **Clear Cart**: All items are removed from the cart. The cart still exists but is empty.

6. **Price Calculation**:
   - `LineTotal` = `UnitPrice × Quantity` for each item.
   - `Subtotal` = sum of all line totals.
   - `DiscountAmount` depends on the applied promo code.
   - `TaxAmount` = 8% of `(Subtotal - DiscountAmount)`.
   - `Total` = `Subtotal - DiscountAmount + TaxAmount`.

7. **Promo Codes**:
   - `"WELCOME10"` = 10% off subtotal.
   - `"SUMMER25"` = 25% off subtotal.
   - `"FREESHIP"` = $0 discount (represents free shipping, no price reduction).
   - `"VIP50"` = $50 flat discount off subtotal.
   - Invalid codes return an error.
   - Only one promo code at a time. Applying a new one replaces the old one.

8. **Remove Promo**: The applied promo code can be removed, resetting the discount to zero.

9. **Negative Quantity**: Setting a negative quantity returns an error.

10. **Cart Totals Update**: All totals (subtotal, discount, tax, total) are recalculated after every cart modification.
