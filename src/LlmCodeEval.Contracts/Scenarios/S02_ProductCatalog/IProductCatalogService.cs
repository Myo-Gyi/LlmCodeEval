using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S02_ProductCatalog;

public record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    string Category,
    int StockQuantity,
    List<string> Tags
);

public record UpdateProductRequest(
    string? Name,
    string? Description,
    decimal? Price,
    string? Category,
    int? StockQuantity,
    List<string>? Tags
);

public record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    string Category,
    int StockQuantity,
    List<string> Tags,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record ProductFilterRequest(
    string? SearchTerm,
    string? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? InStockOnly,
    string SortBy = "Name",
    bool SortDescending = false,
    int Page = 1,
    int PageSize = 10
);

public interface IProductCatalogService
{
    /// <summary>
    /// Creates a new product. Validates input and returns the created product.
    /// </summary>
    Result<ProductDto> CreateProduct(CreateProductRequest request);

    /// <summary>
    /// Retrieves a product by its unique identifier.
    /// </summary>
    Result<ProductDto> GetProductById(Guid productId);

    /// <summary>
    /// Updates an existing product. Only non-null fields are updated.
    /// </summary>
    Result<ProductDto> UpdateProduct(Guid productId, UpdateProductRequest request);

    /// <summary>
    /// Deletes a product by its unique identifier.
    /// </summary>
    Result DeleteProduct(Guid productId);

    /// <summary>
    /// Searches and filters products with pagination support.
    /// </summary>
    PagedResult<ProductDto> GetProducts(ProductFilterRequest filter);

    /// <summary>
    /// Returns all distinct product categories.
    /// </summary>
    List<string> GetCategories();
}
