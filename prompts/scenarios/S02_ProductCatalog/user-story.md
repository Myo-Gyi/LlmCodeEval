# User Story: Product Catalog Service

**As a** store administrator,  
**I want to** manage a product catalog with full CRUD operations,  
**So that** customers can browse and search for products.

## Acceptance Criteria

1. **Create Product**: Products are created with name, description, price, category, stock quantity, and tags. A unique ID and `CreatedAt` timestamp are assigned automatically.

2. **Input Validation**: Product name must not be empty. Price must be greater than zero. Stock quantity must be non-negative. Invalid input returns validation errors.

3. **Get Product**: Products can be retrieved by their unique ID. Non-existent IDs return an error result.

4. **Update Product**: Only non-null fields in the update request are applied. The `UpdatedAt` timestamp is set. Other fields remain unchanged.

5. **Delete Product**: Products can be deleted by ID. Attempting to delete a non-existent product returns an error.

6. **Search & Filter**: Products can be searched by a term (matches name or description, case-insensitive), filtered by category, price range (min/max), and in-stock status.

7. **Sorting**: Results can be sorted by `Name`, `Price`, or `CreatedAt` in ascending or descending order.

8. **Pagination**: Results are paginated with a page number and page size. The response includes total count, total pages, and navigation flags (`HasNextPage`, `HasPreviousPage`).

9. **Categories**: The `GetCategories` method returns all distinct categories across all products.

10. **Tag Support**: Products can have multiple tags. Tags are stored as a list of strings.
