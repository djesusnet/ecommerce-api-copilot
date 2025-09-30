using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EcommerceAPI.Services;
using EcommerceAPI.DTOs;
using System.Security.Claims;

namespace EcommerceAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly IShoppingCartService _cartService;

    public CartController(IShoppingCartService cartService)
    {
        _cartService = cartService;
    }

    /// <summary>
    /// Get customer's shopping cart
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ShoppingCartDto>> GetCart()
    {
        var customerId = GetCustomerId();
        var cart = await _cartService.GetCartByCustomerIdAsync(customerId);
        
        if (cart == null)
            return Ok(new ShoppingCartDto { CustomerId = customerId });

        return Ok(cart);
    }

    /// <summary>
    /// Add item to cart
    /// </summary>
    [HttpPost("items")]
    public async Task<ActionResult<ShoppingCartDto>> AddToCart(AddToCartDto addToCartDto)
    {
        try
        {
            var customerId = GetCustomerId();
            var cart = await _cartService.AddToCartAsync(customerId, addToCartDto);
            return Ok(cart);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Update cart item quantity
    /// </summary>
    [HttpPut("items")]
    public async Task<ActionResult<ShoppingCartDto>> UpdateCartItem(UpdateCartItemDto updateCartItemDto)
    {
        try
        {
            var customerId = GetCustomerId();
            var cart = await _cartService.UpdateCartItemAsync(customerId, updateCartItemDto);
            
            if (cart == null)
                return NotFound();

            return Ok(cart);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Remove item from cart
    /// </summary>
    [HttpDelete("items/{productId}")]
    public async Task<IActionResult> RemoveFromCart(string productId)
    {
        var customerId = GetCustomerId();
        var result = await _cartService.RemoveFromCartAsync(customerId, productId);
        
        if (!result)
            return NotFound();

        return NoContent();
    }

    /// <summary>
    /// Clear all items from cart
    /// </summary>
    [HttpDelete]
    public async Task<IActionResult> ClearCart()
    {
        var customerId = GetCustomerId();
        var result = await _cartService.ClearCartAsync(customerId);
        
        if (!result)
            return NotFound();

        return NoContent();
    }

    private string GetCustomerId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
    }
}