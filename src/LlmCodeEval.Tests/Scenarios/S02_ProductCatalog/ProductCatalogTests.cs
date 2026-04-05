using LlmCodeEval.Contracts.Scenarios.S02_ProductCatalog;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S02_ProductCatalog;

[Scenario("S02_ProductCatalog")]
public class ProductCatalogTests
{
    private readonly IProductCatalogService? _service;

    public ProductCatalogTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IProductCatalogService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private CreateProductRequest ValidProduct() => new(
        Name: "Test Widget",
        Description: "A useful widget",
        Price: 29.99m,
        Category: "Electronics",
        StockQuantity: 100,
        Tags: ["widget", "electronics"]
    );

    [Fact]
    public void CreateProduct_ValidInput_ReturnsProduct()
    {
        EnsureService();
        var result = _service!.CreateProduct(ValidProduct());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Test Widget", result.Data!.Name);
        Assert.Equal(29.99m, result.Data.Price);
        Assert.NotEqual(Guid.Empty, result.Data.Id);
    }

    [Fact]
    public void CreateProduct_EmptyName_Fails()
    {
        EnsureService();
        var request = ValidProduct() with { Name = "" };
        var result = _service!.CreateProduct(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void CreateProduct_NegativePrice_Fails()
    {
        EnsureService();
        var request = ValidProduct() with { Price = -5m };
        var result = _service!.CreateProduct(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void GetProductById_ExistingProduct_ReturnsProduct()
    {
        EnsureService();
        var created = _service!.CreateProduct(ValidProduct());
        var result = _service.GetProductById(created.Data!.Id);

        Assert.True(result.Success);
        Assert.Equal(created.Data.Id, result.Data!.Id);
    }

    [Fact]
    public void GetProductById_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.GetProductById(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void UpdateProduct_ChangeName_ReturnsUpdated()
    {
        EnsureService();
        var created = _service!.CreateProduct(ValidProduct());
        var result = _service.UpdateProduct(created.Data!.Id, new UpdateProductRequest(Name: "Updated Widget", null, null, null, null, null));

        Assert.True(result.Success);
        Assert.Equal("Updated Widget", result.Data!.Name);
        Assert.Equal(29.99m, result.Data.Price); // unchanged
    }

    [Fact]
    public void UpdateProduct_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.UpdateProduct(Guid.NewGuid(), new UpdateProductRequest(Name: "X", null, null, null, null, null));
        Assert.False(result.Success);
    }

    [Fact]
    public void DeleteProduct_ExistingProduct_Succeeds()
    {
        EnsureService();
        var created = _service!.CreateProduct(ValidProduct());
        var result = _service.DeleteProduct(created.Data!.Id);

        Assert.True(result.Success);
        Assert.False(_service.GetProductById(created.Data.Id).Success);
    }

    [Fact]
    public void DeleteProduct_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.DeleteProduct(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void GetProducts_Pagination_ReturnsPagedResult()
    {
        EnsureService();
        for (int i = 0; i < 15; i++)
            _service!.CreateProduct(ValidProduct() with { Name = $"Product {i}" });

        var page1 = _service!.GetProducts(new ProductFilterRequest(null, null, null, null, null, Page: 1, PageSize: 10));
        Assert.Equal(10, page1.Items.Count);
        Assert.True(page1.TotalCount >= 15);
        Assert.True(page1.HasNextPage);
    }

    [Fact]
    public void GetProducts_CategoryFilter_FiltersCorrectly()
    {
        EnsureService();
        _service!.CreateProduct(ValidProduct() with { Name = "ElecItem", Category = "Electronics" });
        _service.CreateProduct(ValidProduct() with { Name = "BookItem", Category = "Books" });

        var result = _service.GetProducts(new ProductFilterRequest(null, "Books", null, null, null));
        Assert.All(result.Items, p => Assert.Equal("Books", p.Category));
    }

    [Fact]
    public void GetProducts_PriceRangeFilter_FiltersCorrectly()
    {
        EnsureService();
        _service!.CreateProduct(ValidProduct() with { Name = "Cheap", Price = 5m });
        _service.CreateProduct(ValidProduct() with { Name = "Mid", Price = 50m });
        _service.CreateProduct(ValidProduct() with { Name = "Expensive", Price = 500m });

        var result = _service.GetProducts(new ProductFilterRequest(null, null, 10m, 100m, null));
        Assert.All(result.Items, p => Assert.InRange(p.Price, 10m, 100m));
    }

    [Fact]
    public void GetProducts_SearchTerm_FindsMatching()
    {
        EnsureService();
        _service!.CreateProduct(ValidProduct() with { Name = "UniqueSearchTarget" });

        var result = _service.GetProducts(new ProductFilterRequest("UniqueSearch", null, null, null, null));
        Assert.Contains(result.Items, p => p.Name.Contains("UniqueSearch"));
    }

    [Fact]
    public void GetCategories_ReturnsDistinctCategories()
    {
        EnsureService();
        _service!.CreateProduct(ValidProduct() with { Name = "A", Category = "CatA" });
        _service.CreateProduct(ValidProduct() with { Name = "B", Category = "CatB" });
        _service.CreateProduct(ValidProduct() with { Name = "C", Category = "CatA" });

        var categories = _service.GetCategories();
        Assert.Contains("CatA", categories);
        Assert.Contains("CatB", categories);
    }
}
