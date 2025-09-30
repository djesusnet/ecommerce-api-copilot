using EcommerceAPI.Models;
using EcommerceAPI.DTOs;
using Raven.Client.Documents;

namespace EcommerceAPI.Services;

public interface IOrderService
{
    Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderDto createOrderDto);
    Task<OrderDto?> GetOrderByIdAsync(string id);
    Task<IEnumerable<OrderDto>> GetOrdersByCustomerIdAsync(string customerId);
    Task<OrderDto?> UpdateOrderStatusAsync(string id, OrderStatus status);
    Task<OrderDto?> UpdatePaymentStatusAsync(string id, PaymentStatus paymentStatus);
}

public class OrderService : IOrderService
{
    private readonly IDocumentStore _documentStore;
    private readonly IProductService _productService;
    private readonly IShoppingCartService _cartService;

    public OrderService(IDocumentStore documentStore, IProductService productService, IShoppingCartService cartService)
    {
        _documentStore = documentStore;
        _productService = productService;
        _cartService = cartService;
    }

    public async Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderDto createOrderDto)
    {
        using var session = _documentStore.OpenAsyncSession();

        var orderItems = new List<OrderItem>();
        decimal subTotal = 0;

        foreach (var item in createOrderDto.Items)
        {
            var product = await _productService.GetProductByIdAsync(item.ProductId);
            if (product == null)
                throw new ArgumentException($"Product {item.ProductId} not found");

            if (product.StockQuantity < item.Quantity)
                throw new ArgumentException($"Insufficient stock for product {product.Name}");

            var orderItem = new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = product.Price,
                TotalPrice = item.Quantity * product.Price
            };

            orderItems.Add(orderItem);
            subTotal += orderItem.TotalPrice;

            // Update product stock
            var productToUpdate = new UpdateProductDto { StockQuantity = product.StockQuantity - item.Quantity };
            await _productService.UpdateProductAsync(item.ProductId, productToUpdate);
        }

        var taxAmount = subTotal * 0.1m; // 10% tax
        var shippingCost = subTotal > 100 ? 0 : 10; // Free shipping over $100
        var totalAmount = subTotal + taxAmount + shippingCost;

        var order = new Order
        {
            CustomerId = customerId,
            Items = orderItems,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            ShippingCost = shippingCost,
            TotalAmount = totalAmount,
            Status = OrderStatus.Pending,
            PaymentStatus = PaymentStatus.Pending,
            ShippingAddress = new Address
            {
                Street = createOrderDto.ShippingAddress.Street,
                City = createOrderDto.ShippingAddress.City,
                State = createOrderDto.ShippingAddress.State,
                PostalCode = createOrderDto.ShippingAddress.PostalCode,
                Country = createOrderDto.ShippingAddress.Country
            },
            BillingAddress = new Address
            {
                Street = createOrderDto.BillingAddress.Street,
                City = createOrderDto.BillingAddress.City,
                State = createOrderDto.BillingAddress.State,
                PostalCode = createOrderDto.BillingAddress.PostalCode,
                Country = createOrderDto.BillingAddress.Country
            },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await session.StoreAsync(order);
        await session.SaveChangesAsync();

        // Clear the shopping cart after order creation
        await _cartService.ClearCartAsync(customerId);

        return MapToDto(order);
    }

    public async Task<OrderDto?> GetOrderByIdAsync(string id)
    {
        using var session = _documentStore.OpenAsyncSession();
        var order = await session.LoadAsync<Order>(id);
        
        return order != null ? MapToDto(order) : null;
    }

    public async Task<IEnumerable<OrderDto>> GetOrdersByCustomerIdAsync(string customerId)
    {
        using var session = _documentStore.OpenAsyncSession();
        var orders = await session.Query<Order>()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return orders.Select(MapToDto);
    }

    public async Task<OrderDto?> UpdateOrderStatusAsync(string id, OrderStatus status)
    {
        using var session = _documentStore.OpenAsyncSession();
        var order = await session.LoadAsync<Order>(id);

        if (order == null)
            return null;

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        if (status == OrderStatus.Shipped && string.IsNullOrEmpty(order.TrackingNumber))
        {
            order.TrackingNumber = GenerateTrackingNumber();
            order.ShippedAt = DateTime.UtcNow;
        }

        if (status == OrderStatus.Delivered)
        {
            order.DeliveredAt = DateTime.UtcNow;
        }

        await session.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<OrderDto?> UpdatePaymentStatusAsync(string id, PaymentStatus paymentStatus)
    {
        using var session = _documentStore.OpenAsyncSession();
        var order = await session.LoadAsync<Order>(id);

        if (order == null)
            return null;

        order.PaymentStatus = paymentStatus;
        order.UpdatedAt = DateTime.UtcNow;

        if (paymentStatus == PaymentStatus.Paid && order.Status == OrderStatus.Pending)
        {
            order.Status = OrderStatus.Confirmed;
        }

        await session.SaveChangesAsync();
        return MapToDto(order);
    }

    private string GenerateTrackingNumber()
    {
        return $"TRK{DateTime.UtcNow:yyyyMMdd}{Random.Shared.Next(100000, 999999)}";
    }

    private static OrderDto MapToDto(Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Items = order.Items.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity
            }).ToList(),
            SubTotal = order.SubTotal,
            TaxAmount = order.TaxAmount,
            ShippingCost = order.ShippingCost,
            TotalAmount = order.TotalAmount,
            Status = order.Status,
            PaymentStatus = order.PaymentStatus,
            ShippingAddress = new AddressDto
            {
                Street = order.ShippingAddress.Street,
                City = order.ShippingAddress.City,
                State = order.ShippingAddress.State,
                PostalCode = order.ShippingAddress.PostalCode,
                Country = order.ShippingAddress.Country
            },
            BillingAddress = new AddressDto
            {
                Street = order.BillingAddress.Street,
                City = order.BillingAddress.City,
                State = order.BillingAddress.State,
                PostalCode = order.BillingAddress.PostalCode,
                Country = order.BillingAddress.Country
            },
            CreatedAt = order.CreatedAt,
            TrackingNumber = order.TrackingNumber
        };
    }
}