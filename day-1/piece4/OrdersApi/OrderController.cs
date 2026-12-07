using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace OrdersApi;

public static class OrderController
{
    public static IEndpointRouteBuilder MapOrderController(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/orders", async Task<Results<
            JsonHttpResult<OrderResponse>,
            BadRequest<OrderErrorResponse>,
            Conflict<OrderErrorResponse>,
            UnprocessableEntity<OrderErrorResponse>>> (
            OrderRequest request,
            HttpContext httpContext,
            OrderService service,
            CancellationToken cancellationToken) =>
        {
            var startedAt = DateTime.UtcNow;
            var correlationId = httpContext.TraceIdentifier;
            var remoteAddress = httpContext.Connection.RemoteIpAddress?.ToString();
            var result = await service.CreateOrderAsync(
                request,
                remoteAddress,
                correlationId,
                cancellationToken);

            if (result.Kind == OrderResultKind.Created)
            {
                var response = new OrderResponse(
                    true,
                    result.OrderId,
                    result.Number,
                    result.Status,
                    result.Currency,
                    result.Subtotal,
                    result.Discount,
                    result.Shipping,
                    result.Tax,
                    result.Total,
                    result.LineCount,
                    result.Warnings,
                    correlationId,
                    (DateTime.UtcNow - startedAt).TotalMilliseconds);

                return TypedResults.Json(response, statusCode: StatusCodes.Status201Created);
            }

            var errorResponse = new OrderErrorResponse(
                false,
                result.Kind == OrderResultKind.ValidationFailure
                    ? "Request validation failed."
                    : result.Error ?? "The order could not be created.",
                result.Errors,
                correlationId,
                result.ProductId,
                result.Available,
                result.Requested,
                result.Amount,
                result.Warnings);

            switch (result.Kind)
            {
                case OrderResultKind.ValidationFailure:
                case OrderResultKind.ProductsNotFound:
                    return TypedResults.BadRequest(errorResponse);
                case OrderResultKind.ProductUnavailable:
                case OrderResultKind.InsufficientStock:
                    return TypedResults.Conflict(errorResponse);
                case OrderResultKind.InvoiceLimit:
                    return TypedResults.UnprocessableEntity(errorResponse);
                default:
                    throw new InvalidOperationException($"Unknown order result: {result.Kind}");
            }
        })
        .WithName("CreateOrder")
        .WithSummary("Create an order")
        .Produces<OrderResponse>(StatusCodes.Status201Created)
        .Produces<OrderErrorResponse>(StatusCodes.Status400BadRequest)
        .Produces<OrderErrorResponse>(StatusCodes.Status409Conflict)
        .Produces<OrderErrorResponse>(StatusCodes.Status422UnprocessableEntity);

        return endpoints;
    }
}

public sealed record OrderResponse(
    bool Success,
    int Id,
    string Number,
    string Status,
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    int LineCount,
    IReadOnlyList<string> Warnings,
    string CorrelationId,
    double ElapsedMilliseconds);

public sealed record OrderErrorResponse(
    bool Success,
    string Error,
    IReadOnlyList<string> Errors,
    string CorrelationId,
    int? ProductId,
    int? Available,
    int? Requested,
    decimal? Amount,
    IReadOnlyList<string> Warnings);

public sealed class OrderRequest
{
    public CustomerInput? Customer { get; set; }
    public List<OrderItemInput?>? Items { get; set; }
    public string? Currency { get; set; } = "USD";
    public string? Note { get; set; }
    public string? DiscountCode { get; set; }
    public string? ShippingMethod { get; set; }
    public string? PaymentMethod { get; set; }
    public bool SendConfirmation { get; set; } = true;
    public AddressInput? Address { get; set; }
}

public sealed class CustomerInput
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public sealed class OrderItemInput
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class AddressInput
{
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
}
