namespace OrdersApi;

public interface IOrderRepository
{
    Task<CustomerEntity?> FindCustomerByEmailAsync(string email, CancellationToken cancellationToken);
    Task<List<ProductEntity>> GetProductsByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken);
    Task<DiscountCodeEntity?> FindDiscountCodeAsync(string code, CancellationToken cancellationToken);
    Task PersistOrderAsync(
        OrderEntity order,
        CustomerEntity customer,
        bool isNewCustomer,
        bool sendConfirmation,
        string email,
        string? remoteAddress,
        string correlationId,
        CancellationToken cancellationToken);
}
