using EcommerceAPI.Models;
using EcommerceAPI.DTOs;
using Raven.Client.Documents;

namespace EcommerceAPI.Services;

public interface IShoppingCartService
{
    Task<ShoppingCartDto?> GetCartByCustomerIdAsync(string customerId);
    Task<ShoppingCartDto> AddToCartAsync(string customerId, AddToCartDto addToCartDto);
    Task<ShoppingCartDto?> UpdateCartItemAsync(string customerId, UpdateCartItemDto updateCartItemDto);
    Task<bool> RemoveFromCartAsync(string customerId, string productId);
    Task<bool> ClearCartAsync(string customerId);
}

public class ShoppingCartService : IShoppingCartService
{
    private readonly IDocumentStore _documentStore;
    private readonly IProductService _productService;

    public ShoppingCartService(IDocumentStore documentStore, IProductService productService)
    {
        _documentStore = documentStore;
        _productService = productService;
    }

    public async Task<ShoppingCartDto?> GetCartByCustomerIdAsync(string customerId)
    {
        using var session = _documentStore.OpenAsyncSession();
        var cart = await session.Query<ShoppingCart>()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        return cart != null ? MapToDto(cart) : null;
    }

    public async Task<ShoppingCartDto> AddToCartAsync(string customerId, AddToCartDto addToCartDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        
        var product = await _productService.GetProductByIdAsync(addToCartDto.ProductId);
        if (product == null)
            throw new ArgumentException("Product not found");

        var cart = await session.Query<ShoppingCart>()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        if (cart == null)
        {
            cart = new ShoppingCart
            {
                CustomerId = customerId,
                CreatedAt = DateTime.UtcNow
            };
            await session.StoreAsync(cart);
        }

        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == addToCartDto.ProductId);
        
        if (existingItem != null)
        {
            existingItem.Quantity += addToCartDto.Quantity;
            existingItem.TotalPrice = existingItem.Quantity * existingItem.UnitPrice;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                ProductId = addToCartDto.ProductId,
                ProductName = product.Name,
                Quantity = addToCartDto.Quantity,
                UnitPrice = product.Price,
                TotalPrice = addToCartDto.Quantity * product.Price,
                AddedAt = DateTime.UtcNow
            });
        }

        cart.TotalAmount = cart.Items.Sum(i => i.TotalPrice);
        cart.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return MapToDto(cart);
    }

    public async Task<ShoppingCartDto?> UpdateCartItemAsync(string customerId, UpdateCartItemDto updateCartItemDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        var cart = await session.Query<ShoppingCart>()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        if (cart == null)
            return null;

        var item = cart.Items.FirstOrDefault(i => i.ProductId == updateCartItemDto.ProductId);
        if (item == null)
            return null;

        if (updateCartItemDto.Quantity <= 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
            item.Quantity = updateCartItemDto.Quantity;
            item.TotalPrice = item.Quantity * item.UnitPrice;
        }

        cart.TotalAmount = cart.Items.Sum(i => i.TotalPrice);
        cart.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return MapToDto(cart);
    }

    public async Task<bool> RemoveFromCartAsync(string customerId, string productId)
    {
        using var session = _documentStore.OpenAsyncSession();
        var cart = await session.Query<ShoppingCart>()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        if (cart == null)
            return false;

        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item == null)
            return false;

        cart.Items.Remove(item);
        cart.TotalAmount = cart.Items.Sum(i => i.TotalPrice);
        cart.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ClearCartAsync(string customerId)
    {
        using var session = _documentStore.OpenAsyncSession();
        var cart = await session.Query<ShoppingCart>()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);

        if (cart == null)
            return false;

        cart.Items.Clear();
        cart.TotalAmount = 0;
        cart.UpdatedAt = DateTime.UtcNow;

        await session.SaveChangesAsync();
        return true;
    }

    private static ShoppingCartDto MapToDto(ShoppingCart cart)
    {
        return new ShoppingCartDto
        {
            Id = cart.Id,
            CustomerId = cart.CustomerId,
            Items = cart.Items.Select(i => new CartItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.TotalPrice
            }).ToList(),
            TotalAmount = cart.TotalAmount
        };
    }
}