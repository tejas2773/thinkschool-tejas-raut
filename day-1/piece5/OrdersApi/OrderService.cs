namespace OrdersApi;

public sealed class OrderService(IOrderRepository repository)
{
    private const decimal FreeShippingSubtotal = 60m;
    private const decimal ExpressShippingCost = 15m;
    private const decimal StandardShippingCost = 6m;
    private const decimal HeavyShipmentWeightLimit = 20m;
    private const decimal HeavyShipmentCostPerWeightUnit = 0.25m;
    private const decimal SalesTaxRate = 0.08m;
    private const decimal InvoiceOrderLimit = 500m;

    public async Task<OrderResult> CreateOrderAsync(
        OrderRequest request,
        string? remoteAddress,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var warnings = new List<string>();
        var errors = new List<string>();

        if (request.Customer == null)
        {
            errors.Add("Customer information is required.");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            errors.Add("Order items are required.");
        }

        if (request.Currency == null)
        {
            request.Currency = "USD";
        }

        request.Currency = request.Currency.Trim().ToUpperInvariant();
        if (request.Currency.Length != 3)
        {
            errors.Add("Currency must be three characters.");
        }

        if (request.Customer != null)
        {
            if (string.IsNullOrWhiteSpace(request.Customer.Name))
            {
                errors.Add("Customer name is required.");
            }

            if (request.Customer.Name != null && request.Customer.Name.Length > 100)
            {
                errors.Add("Customer name is too long.");
            }

            if (string.IsNullOrWhiteSpace(request.Customer.Email))
            {
                errors.Add("Customer email is required.");
            }
            else if (!request.Customer.Email.Contains('@'))
            {
                errors.Add("Customer email is invalid.");
            }

            if (request.Customer.Phone != null && request.Customer.Phone.Length > 30)
            {
                errors.Add("Customer phone is too long.");
            }
        }

        if (request.Items != null)
        {
            if (request.Items.Count > 50)
            {
                errors.Add("An order may contain at most 50 items.");
            }

            for (var i = 0; i < request.Items.Count; i++)
            {
                var item = request.Items[i];
                if (item == null)
                {
                    errors.Add($"Item {i + 1} is missing.");
                    continue;
                }

                if (item.ProductId < 1)
                {
                    errors.Add($"Item {i + 1} has an invalid product.");
                }

                if (item.Quantity < 1)
                {
                    errors.Add($"Item {i + 1} quantity must be positive.");
                }

                if (item.Quantity > 200)
                {
                    errors.Add($"Item {i + 1} quantity is too large.");
                }

                if (item.UnitPrice < 0)
                {
                    errors.Add($"Item {i + 1} price cannot be negative.");
                }
            }
        }

        if (request.Address != null)
        {
            if (string.IsNullOrWhiteSpace(request.Address.Line1))
            {
                errors.Add("Shipping address is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Address.City))
            {
                errors.Add("Shipping city is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Address.PostalCode))
            {
                errors.Add("Shipping postal code is required.");
            }
        }

        if (errors.Count > 0)
        {
            return new OrderResult(OrderResultKind.ValidationFailure) { Errors = errors };
        }

        var email = request.Customer!.Email!.Trim().ToLowerInvariant();
        var name = request.Customer.Name!.Trim();
        var requestedItems = request.Items!.Select(item => item!).ToList();
        var productIds = requestedItems.Select(item => item.ProductId).ToList();
        var products = await repository.GetProductsByIdsAsync(productIds, cancellationToken);

        if (products.Count != productIds.Distinct().Count())
        {
            return new OrderResult(OrderResultKind.ProductsNotFound)
            {
                Error = "One or more products were not found."
            };
        }

        var productsById = products.ToDictionary(product => product.Id);
        var requestedQuantities = requestedItems
            .GroupBy(item => item.ProductId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity));
        var checkedProducts = new HashSet<int>();

        foreach (var requested in requestedItems)
        {
            if (!checkedProducts.Add(requested.ProductId))
            {
                continue;
            }

            var product = productsById[requested.ProductId];
            var requestedQuantity = requestedQuantities[product.Id];

            if (!product.IsAvailable)
            {
                return new OrderResult(OrderResultKind.ProductUnavailable)
                {
                    Error = $"{product.Name} is unavailable.",
                    ProductId = product.Id
                };
            }

            if (product.StockQuantity < requestedQuantity)
            {
                return new OrderResult(OrderResultKind.InsufficientStock)
                {
                    Error = $"Insufficient stock for {product.Name}.",
                    Available = product.StockQuantity,
                    Requested = requestedQuantity
                };
            }
        }

        var order = new OrderEntity
        {
            Currency = request.Currency,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CustomerNote = request.Note,
            RemoteAddress = remoteAddress,
            Lines = new List<OrderLineEntity>()
        };
        decimal subtotal = 0;
        decimal totalWeight = 0;
        var lineNumber = 1;

        foreach (var requested in requestedItems)
        {
            var product = productsById[requested.ProductId];
            var price = product.Price;
            var lineTotal = decimal.Round(
                price * requested.Quantity,
                2,
                MidpointRounding.AwayFromZero);
            order.Lines.Add(new OrderLineEntity
            {
                ProductId = product.Id,
                Product = product,
                ProductName = product.Name,
                Quantity = requested.Quantity,
                UnitPrice = price,
                LineTotal = lineTotal,
                LineNumber = lineNumber,
                CreatedAt = DateTime.UtcNow
            });
            subtotal += lineTotal;
            totalWeight += product.Weight * requested.Quantity;
            lineNumber++;
        }

        var discountAmount = 0m;
        if (!string.IsNullOrWhiteSpace(request.DiscountCode))
        {
            var discount = await repository.FindDiscountCodeAsync(
                request.DiscountCode,
                cancellationToken);

            if (discount == null || !discount.IsActive)
            {
                warnings.Add("Discount code was not applied.");
            }
            else if (discount.ExpiresAt.HasValue && discount.ExpiresAt.Value < DateTime.UtcNow)
            {
                warnings.Add("Discount code has expired.");
            }
            else if (subtotal >= discount.MinimumSpend)
            {
                discountAmount = decimal.Round(
                    subtotal * discount.PercentOff / 100m,
                    2,
                    MidpointRounding.AwayFromZero);
            }
        }

        if (discountAmount > subtotal)
        {
            discountAmount = subtotal;
        }

        var shipping = request.ShippingMethod == "express"
            ? ExpressShippingCost
            : subtotal >= FreeShippingSubtotal ? 0m : StandardShippingCost;

        if (totalWeight > HeavyShipmentWeightLimit)
        {
            shipping += decimal.Round(
                (totalWeight - HeavyShipmentWeightLimit) * HeavyShipmentCostPerWeightUnit,
                2,
                MidpointRounding.AwayFromZero);
        }

        var taxable = subtotal - discountAmount;
        var tax = decimal.Round(taxable * SalesTaxRate, 2);
        var total = taxable + shipping + tax;
        order.Subtotal = subtotal;
        order.Discount = discountAmount;
        order.Shipping = shipping;
        order.Tax = tax;
        order.Total = total;

        if (request.Address != null)
        {
            order.AddressLine1 = request.Address.Line1;
            order.AddressLine2 = request.Address.Line2;
            order.City = request.Address.City;
            order.PostalCode = request.Address.PostalCode;
        }

        if (request.PaymentMethod == "invoice" && total > InvoiceOrderLimit)
        {
            return new OrderResult(OrderResultKind.InvoiceLimit)
            {
                Error = $"Invoice orders cannot exceed {InvoiceOrderLimit}.",
                Amount = total
            };
        }

        if (request.PaymentMethod == "card")
        {
            order.PaymentStatus = "Authorized";
            order.PaymentReference = Guid.NewGuid().ToString("N");
        }
        else if (request.PaymentMethod == "invoice")
        {
            order.PaymentStatus = "AwaitingInvoice";
        }
        else
        {
            order.PaymentStatus = "Unpaid";
            warnings.Add("Payment method was not recognized.");
        }

        var customer = await repository.FindCustomerByEmailAsync(email, cancellationToken);
        var isNewCustomer = customer == null;
        if (customer == null)
        {
            customer = new CustomerEntity
            {
                Name = name,
                Email = email,
                Phone = request.Customer.Phone,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastSeenAt = DateTime.UtcNow
            };
        }
        else
        {
            customer.Name = name;
            customer.Phone = request.Customer.Phone;
            customer.LastSeenAt = DateTime.UtcNow;

            if (!customer.IsActive)
            {
                customer.IsActive = true;
                warnings.Add("Customer was reactivated.");
            }
        }

        order.CustomerId = customer.Id;
        order.Customer = customer;
        order.OrderNumber = "ORD-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" +
            Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();

        foreach (var requestedQuantity in requestedQuantities)
        {
            var product = productsById[requestedQuantity.Key];
            product.StockQuantity -= requestedQuantity.Value;
            product.UpdatedAt = DateTime.UtcNow;
        }

        await repository.PersistOrderAsync(
            order,
            customer,
            isNewCustomer,
            request.SendConfirmation,
            email,
            remoteAddress,
            correlationId,
            cancellationToken);

        return new OrderResult(OrderResultKind.Created)
        {
            OrderId = order.Id,
            Number = order.OrderNumber,
            Status = order.Status,
            Currency = order.Currency,
            Subtotal = order.Subtotal,
            Discount = order.Discount,
            Shipping = order.Shipping,
            Tax = order.Tax,
            Total = order.Total,
            LineCount = order.Lines.Count,
            Warnings = warnings
        };
    }
}

public enum OrderResultKind
{
    ValidationFailure,
    ProductsNotFound,
    ProductUnavailable,
    InsufficientStock,
    InvoiceLimit,
    Created
}

public sealed class OrderResult(OrderResultKind kind)
{
    public OrderResultKind Kind { get; } = kind;
    public List<string> Errors { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
    public string? Error { get; init; }
    public int? ProductId { get; init; }
    public int? Available { get; init; }
    public int? Requested { get; init; }
    public decimal? Amount { get; init; }
    public int OrderId { get; init; }
    public string Number { get; init; } = "";
    public string Status { get; init; } = "";
    public string Currency { get; init; } = "";
    public decimal Subtotal { get; init; }
    public decimal Discount { get; init; }
    public decimal Shipping { get; init; }
    public decimal Tax { get; init; }
    public decimal Total { get; init; }
    public int LineCount { get; init; }
}
