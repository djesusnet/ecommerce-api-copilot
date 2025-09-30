using EcommerceAPI.Models;
using EcommerceAPI.DTOs;
using Raven.Client.Documents;

namespace EcommerceAPI.Services;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllProductsAsync();
    Task<ProductDto?> GetProductByIdAsync(string id);
    Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto);
    Task<ProductDto?> UpdateProductAsync(string id, UpdateProductDto updateProductDto);
    Task<bool> DeleteProductAsync(string id);
    Task<IEnumerable<ProductDto>> GetProductsByCategoryAsync(string categoryId);
    Task<IEnumerable<ProductDto>> SearchProductsAsync(string searchTerm);
}

public class ProductService : IProductService
{
    private readonly IDocumentStore _documentStore;

    public ProductService(IDocumentStore documentStore)
    {
        _documentStore = documentStore;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        using var session = _documentStore.OpenAsyncSession();
        var products = await session.Query<Product>()
            .Where(p => p.IsActive)
            .ToListAsync();

        return products.Select(MapToDto);
    }

    public async Task<ProductDto?> GetProductByIdAsync(string id)
    {
        using var session = _documentStore.OpenAsyncSession();
        var product = await session.LoadAsync<Product>(id);
        
        return product?.IsActive == true ? MapToDto(product) : null;
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        
        var product = new Product
        {
            Name = createProductDto.Name,
            Description = createProductDto.Description,
            Price = createProductDto.Price,
            StockQuantity = createProductDto.StockQuantity,
            CategoryId = createProductDto.CategoryId,
            Brand = createProductDto.Brand,
            ImageUrl = createProductDto.ImageUrl,
            Tags = createProductDto.Tags,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await session.StoreAsync(product);
        await session.SaveChangesAsync();

        return MapToDto(product);
    }

    public async Task<ProductDto?> UpdateProductAsync(string id, UpdateProductDto updateProductDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        var product = await session.LoadAsync<Product>(id);

        if (product == null || !product.IsActive)
            return null;

        if (!string.IsNullOrEmpty(updateProductDto.Name))
            product.Name = updateProductDto.Name;
        if (!string.IsNullOrEmpty(updateProductDto.Description))
            product.Description = updateProductDto.Description;
        if (updateProductDto.Price.HasValue)
            product.Price = updateProductDto.Price.Value;
        if (updateProductDto.StockQuantity.HasValue)
            product.StockQuantity = updateProductDto.StockQuantity.Value;
        if (!string.IsNullOrEmpty(updateProductDto.CategoryId))
            product.CategoryId = updateProductDto.CategoryId;
        if (!string.IsNullOrEmpty(updateProductDto.Brand))
            product.Brand = updateProductDto.Brand;
        if (!string.IsNullOrEmpty(updateProductDto.ImageUrl))
            product.ImageUrl = updateProductDto.ImageUrl;
        if (updateProductDto.Tags != null)
            product.Tags = updateProductDto.Tags;

        product.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return MapToDto(product);
    }

    public async Task<bool> DeleteProductAsync(string id)
    {
        using var session = _documentStore.OpenAsyncSession();
        var product = await session.LoadAsync<Product>(id);

        if (product == null)
            return false;

        product.IsActive = false;
        product.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<ProductDto>> GetProductsByCategoryAsync(string categoryId)
    {
        using var session = _documentStore.OpenAsyncSession();
        var products = await session.Query<Product>()
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .ToListAsync();

        return products.Select(MapToDto);
    }

    public async Task<IEnumerable<ProductDto>> SearchProductsAsync(string searchTerm)
    {
        using var session = _documentStore.OpenAsyncSession();
        var products = await session.Query<Product>()
            .Where(p => p.IsActive && 
                       (p.Name.Contains(searchTerm) || 
                        p.Description.Contains(searchTerm) || 
                        p.Brand.Contains(searchTerm)))
            .ToListAsync();

        return products.Select(MapToDto);
    }

    private static ProductDto MapToDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            Brand = product.Brand,
            ImageUrl = product.ImageUrl,
            Tags = product.Tags
        };
    }
}