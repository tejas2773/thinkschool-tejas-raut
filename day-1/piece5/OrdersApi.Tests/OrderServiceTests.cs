using OrdersApi;
using Xunit;

namespace OrdersApi.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task MissingCustomerEmailReturnsValidationErrorWithoutSaving()
    {
        var repository = new FakeOrderRepository(new ProductEntity { Id = 1, Price = 10m, StockQuantity = 4, IsAvailable = true });
        var service = new OrderService(repository, CreateShippingCalculator());
        var request = CreateRequest(new OrderItemInput { ProductId = 1, Quantity = 1 });
        request.Customer!.Email = null;

        var result = await service.CreateOrderAsync(request, null, "test-correlation", CancellationToken.None);

        Assert.Equal(OrderResultKind.ValidationFailure, result.Kind);
        Assert.Contains("Customer email is required.", result.Errors);
        Assert.Null(repository.SavedOrder);
    }

    [Fact]
    public async Task OrderTotalIncludesEveryItemIncludingTheLast()
    {
        var repository = new FakeOrderRepository(
            new ProductEntity { Id = 1, Name = "First", Price = 10m, StockQuantity = 4, IsAvailable = true },
            new ProductEntity { Id = 2, Name = "Last", Price = 20m, StockQuantity = 4, IsAvailable = true });
        var service = new OrderService(repository, CreateShippingCalculator());
        var request = CreateRequest(
            new OrderItemInput { ProductId = 1, Quantity = 1 },
            new OrderItemInput { ProductId = 2, Quantity = 1 });

        var result = await service.CreateOrderAsync(request, null, "test-correlation", CancellationToken.None);

        Assert.Equal(OrderResultKind.Created, result.Kind);
        Assert.Equal(30m, result.Subtotal);
        Assert.Equal(38.4m, result.Total);
        Assert.Equal(2, result.LineCount);
    }

    [Fact]
    public async Task RepeatedProductQuantitiesAreCombinedBeforeStockCheck()
    {
        var product = new ProductEntity { Id = 1, Name = "Limited", Price = 10m, StockQuantity = 3, IsAvailable = true };
        var repository = new FakeOrderRepository(product);
        var service = new OrderService(repository, CreateShippingCalculator());
        var request = CreateRequest(
            new OrderItemInput { ProductId = 1, Quantity = 2 },
            new OrderItemInput { ProductId = 1, Quantity = 2 });

        var result = await service.CreateOrderAsync(request, null, "test-correlation", CancellationToken.None);

        Assert.Equal(OrderResultKind.InsufficientStock, result.Kind);
        Assert.Equal(3, result.Available);
        Assert.Equal(4, result.Requested);
        Assert.Null(repository.SavedOrder);
        Assert.Equal(3, product.StockQuantity);
    }

    private static OrderRequest CreateRequest(params OrderItemInput?[] items) => new()
    {
        Customer = new CustomerInput { Name = "Test Customer", Email = "customer@example.com" },
        Items = items.ToList(),
        SendConfirmation = false
    };

    private static ShippingCalculator CreateShippingCalculator() =>
        new([new StandardShippingStrategy(), new ExpressShippingStrategy()]);

    private sealed class FakeOrderRepository(params ProductEntity[] products) : IOrderRepository
    {
        public OrderEntity? SavedOrder { get; private set; }

        public Task<CustomerEntity?> FindCustomerByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult<CustomerEntity?>(null);

        public Task<List<ProductEntity>> GetProductsByIdsAsync(
            IReadOnlyCollection<int> productIds,
            CancellationToken cancellationToken) =>
            Task.FromResult(products.Where(product => productIds.Contains(product.Id)).ToList());

        public Task<DiscountCodeEntity?> FindDiscountCodeAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult<DiscountCodeEntity?>(null);

        public Task PersistOrderAsync(
            OrderEntity order,
            CustomerEntity customer,
            bool isNewCustomer,
            bool sendConfirmation,
            string email,
            string? remoteAddress,
            string correlationId,
            CancellationToken cancellationToken)
        {
            customer.Id = 100;
            order.Id = 200;
            order.CustomerId = customer.Id;
            SavedOrder = order;
            return Task.CompletedTask;
        }
    }
}
