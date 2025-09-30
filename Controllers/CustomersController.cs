using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EcommerceAPI.Services;
using EcommerceAPI.DTOs;
using System.Security.Claims;

namespace EcommerceAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    /// <summary>
    /// Get customer profile
    /// </summary>
    [HttpGet("profile")]
    public async Task<ActionResult<CustomerDto>> GetProfile()
    {
        var customerId = GetCustomerId();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        
        if (customer == null)
            return NotFound();

        return Ok(customer);
    }

    /// <summary>
    /// Update customer profile
    /// </summary>
    [HttpPut("profile")]
    public async Task<ActionResult<CustomerDto>> UpdateProfile(CustomerDto customerDto)
    {
        try
        {
            var customerId = GetCustomerId();
            var customer = await _customerService.UpdateCustomerAsync(customerId, customerDto);
            
            if (customer == null)
                return NotFound();

            return Ok(customer);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private string GetCustomerId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
    }
}