using Microsoft.EntityFrameworkCore;

namespace OrdersApi;

public sealed class OrderRepository(OrderDbContext db) : IOrderRepository
{
    public Task<CustomerEntity?> FindCustomerByEmailAsync(
        string email,
        CancellationToken cancellationToken) =>
        db.Customers.FirstOrDefaultAsync(
            customer => customer.Email == email,
            cancellationToken);

    public Task<List<ProductEntity>> GetProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken) =>
        db.Products
            .Where(product => productIds.Contains(product.Id))
            .ToListAsync(cancellationToken);

    public Task<DiscountCodeEntity?> FindDiscountCodeAsync(
        string code,
        CancellationToken cancellationToken) =>
        db.DiscountCodes.FirstOrDefaultAsync(
            discount => discount.Code == code,
            cancellationToken);

    public async Task PersistOrderAsync(
        OrderEntity order,
        CustomerEntity customer,
        bool isNewCustomer,
        bool sendConfirmation,
        string email,
        string? remoteAddress,
        string correlationId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (isNewCustomer)
        {
            db.Customers.Add(customer);
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        if (sendConfirmation)
        {
            db.OrderNotifications.Add(new OrderNotificationEntity
            {
                OrderId = order.Id,
                Email = email,
                CreatedAt = DateTime.UtcNow,
                IsSent = false
            });
        }

        db.OrderAudits.Add(new OrderAuditEntity
        {
            OrderId = order.Id,
            Action = "Created",
            Details = $"Created from {remoteAddress ?? "unknown"}",
            CorrelationId = correlationId,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        customer.OrderCount = await db.Orders
            .Where(existingOrder => existingOrder.CustomerId == customer.Id)
            .CountAsync(cancellationToken);
        customer.TotalSpent += order.Total;
        customer.LastSeenAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<DiscountCodeEntity> DiscountCodes => Set<DiscountCodeEntity>();
    public DbSet<OrderNotificationEntity> OrderNotifications => Set<OrderNotificationEntity>();
    public DbSet<OrderAuditEntity> OrderAudits => Set<OrderAuditEntity>();
}

public sealed class CustomerEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
}

public sealed class ProductEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Weight { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class OrderEntity
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public CustomerEntity? Customer { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "";
    public string PaymentStatus { get; set; } = "";
    public string? PaymentReference { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Shipping { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string? CustomerNote { get; set; }
    public string? RemoteAddress { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<OrderLineEntity> Lines { get; set; } = new();
}

public sealed class OrderLineEntity
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public ProductEntity? Product { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public int LineNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class DiscountCodeEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public bool IsActive { get; set; }
    public decimal PercentOff { get; set; }
    public decimal MinimumSpend { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public sealed class OrderNotificationEntity
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Email { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsSent { get; set; }
}

public sealed class OrderAuditEntity
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Action { get; set; } = "";
    public string Details { get; set; } = "";
    public string CorrelationId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
