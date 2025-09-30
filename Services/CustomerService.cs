using EcommerceAPI.Models;
using EcommerceAPI.DTOs;
using Raven.Client.Documents;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EcommerceAPI.Services;

public interface ICustomerService
{
    Task<AuthResponseDto?> RegisterAsync(RegisterCustomerDto registerDto);
    Task<AuthResponseDto?> LoginAsync(LoginDto loginDto);
    Task<CustomerDto?> GetCustomerByIdAsync(string id);
    Task<CustomerDto?> UpdateCustomerAsync(string id, CustomerDto customerDto);
}

public class CustomerService : ICustomerService
{
    private readonly IDocumentStore _documentStore;
    private readonly IConfiguration _configuration;

    public CustomerService(IDocumentStore documentStore, IConfiguration configuration)
    {
        _documentStore = documentStore;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto?> RegisterAsync(RegisterCustomerDto registerDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        
        // Check if email already exists
        var existingCustomer = await session.Query<Customer>()
            .FirstOrDefaultAsync(c => c.Email == registerDto.Email);

        if (existingCustomer != null)
            return null;

        var customer = new Customer
        {
            FirstName = registerDto.FirstName,
            LastName = registerDto.LastName,
            Email = registerDto.Email,
            PasswordHash = HashPassword(registerDto.Password),
            PhoneNumber = registerDto.PhoneNumber,
            DateOfBirth = registerDto.DateOfBirth,
            CreatedAt = DateTime.UtcNow
        };

        await session.StoreAsync(customer);
        await session.SaveChangesAsync();

        var token = GenerateJwtToken(customer);
        
        return new AuthResponseDto
        {
            Token = token,
            Customer = MapToDto(customer)
        };
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        
        var customer = await session.Query<Customer>()
            .FirstOrDefaultAsync(c => c.Email == loginDto.Email && c.IsActive);

        if (customer == null || !VerifyPassword(loginDto.Password, customer.PasswordHash))
            return null;

        customer.LastLoginAt = DateTime.UtcNow;
        await session.SaveChangesAsync();

        var token = GenerateJwtToken(customer);
        
        return new AuthResponseDto
        {
            Token = token,
            Customer = MapToDto(customer)
        };
    }

    public async Task<CustomerDto?> GetCustomerByIdAsync(string id)
    {
        using var session = _documentStore.OpenAsyncSession();
        var customer = await session.LoadAsync<Customer>(id);
        
        return customer?.IsActive == true ? MapToDto(customer) : null;
    }

    public async Task<CustomerDto?> UpdateCustomerAsync(string id, CustomerDto customerDto)
    {
        using var session = _documentStore.OpenAsyncSession();
        var customer = await session.LoadAsync<Customer>(id);

        if (customer == null || !customer.IsActive)
            return null;

        customer.FirstName = customerDto.FirstName;
        customer.LastName = customerDto.LastName;
        customer.PhoneNumber = customerDto.PhoneNumber;
        customer.DateOfBirth = customerDto.DateOfBirth;
        
        if (customerDto.BillingAddress != null)
        {
            customer.BillingAddress = new Address
            {
                Street = customerDto.BillingAddress.Street,
                City = customerDto.BillingAddress.City,
                State = customerDto.BillingAddress.State,
                PostalCode = customerDto.BillingAddress.PostalCode,
                Country = customerDto.BillingAddress.Country
            };
        }

        if (customerDto.ShippingAddress != null)
        {
            customer.ShippingAddress = new Address
            {
                Street = customerDto.ShippingAddress.Street,
                City = customerDto.ShippingAddress.City,
                State = customerDto.ShippingAddress.State,
                PostalCode = customerDto.ShippingAddress.PostalCode,
                Country = customerDto.ShippingAddress.Country
            };
        }

        await session.SaveChangesAsync();
        return MapToDto(customer);
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var salt = _configuration["Authentication:Salt"] ?? "DefaultSalt";
        var saltedPassword = password + salt;
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
        return Convert.ToBase64String(hashedBytes);
    }

    private bool VerifyPassword(string password, string hash)
    {
        return HashPassword(password) == hash;
    }

    private string GenerateJwtToken(Customer customer)
    {
        var jwtSettings = _configuration.GetSection("Authentication");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["SecretKey"] ?? "DefaultSecretKey"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, customer.Id),
            new Claim(ClaimTypes.Email, customer.Email),
            new Claim(ClaimTypes.Name, $"{customer.FirstName} {customer.LastName}")
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(7),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static CustomerDto MapToDto(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email,
            PhoneNumber = customer.PhoneNumber,
            DateOfBirth = customer.DateOfBirth,
            BillingAddress = customer.BillingAddress != null ? new AddressDto
            {
                Street = customer.BillingAddress.Street,
                City = customer.BillingAddress.City,
                State = customer.BillingAddress.State,
                PostalCode = customer.BillingAddress.PostalCode,
                Country = customer.BillingAddress.Country
            } : null,
            ShippingAddress = customer.ShippingAddress != null ? new AddressDto
            {
                Street = customer.ShippingAddress.Street,
                City = customer.ShippingAddress.City,
                State = customer.ShippingAddress.State,
                PostalCode = customer.ShippingAddress.PostalCode,
                Country = customer.ShippingAddress.Country
            } : null
        };
    }
}