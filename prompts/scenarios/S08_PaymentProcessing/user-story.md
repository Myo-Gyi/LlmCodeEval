# User Story: Payment Processing Service

**As a** system,  
**I want to** process payments through multiple providers with retry and refund support,  
**So that** customers can pay securely and reliably.

## Acceptance Criteria

1. **Process Payment**: Payments are processed with an order ID, amount, currency, provider, and payment method token. Returns `PaymentDto` with a unique payment ID, transaction ID, and `CreatedAt` timestamp.

2. **Provider Strategy**: The service internally uses different strategies for each provider (Stripe, PayPal, BankTransfer). Each provider generates a unique transaction ID with its prefix (e.g., `"stripe_txn_..."`, `"paypal_txn_..."`, `"bank_txn_..."`).

3. **Amount Validation**: Amount must be greater than zero. Zero or negative amounts are rejected.

4. **Currency Validation**: Only `"USD"`, `"EUR"`, and `"GBP"` are accepted. Other currencies are rejected.

5. **Idempotency**: If a payment with the same `OrderId` and `Provider` already exists and was successful (Captured status), return the existing payment instead of creating a duplicate.

6. **Payment Status**: New payments start as `Captured` on success. If a provider is unavailable, the payment is `Failed`.

7. **Refund**: Only `Captured` payments can be refunded. A `null` amount means full refund. A partial refund amount must not exceed the original amount. After a full refund, status becomes `Refunded`. After partial, status becomes `PartiallyRefunded`.

8. **Retry**: Failed payments can be retried up to 3 total attempts. After 3 failures, retry is no longer allowed.

9. **Provider Availability**: `BankTransfer` is unavailable on weekends (Saturday/Sunday based on `DateTime.UtcNow.DayOfWeek`). Other providers are always available.

10. **Payment Retrieval**: Payments can be retrieved by ID or listed by order ID.

11. **Reason Required**: Refund requests must include a non-empty reason.
