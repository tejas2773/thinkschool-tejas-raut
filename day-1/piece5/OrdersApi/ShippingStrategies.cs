namespace OrdersApi;

public interface IShippingStrategy
{
    string Method { get; }
    decimal CalculateBaseCost(decimal subtotal);
}

public sealed class StandardShippingStrategy : IShippingStrategy
{
    public const string MethodName = "standard";
    private const decimal FreeShippingSubtotal = 60m;
    private const decimal Cost = 6m;

    public string Method => MethodName;

    public decimal CalculateBaseCost(decimal subtotal) =>
        subtotal >= FreeShippingSubtotal ? 0m : Cost;
}

public sealed class ExpressShippingStrategy : IShippingStrategy
{
    private const decimal Cost = 15m;

    public string Method => "express";

    public decimal CalculateBaseCost(decimal subtotal) => Cost;
}

public sealed class ShippingCalculator
{
    private const decimal HeavyShipmentWeightLimit = 20m;
    private const decimal HeavyShipmentCostPerWeightUnit = 0.25m;

    private readonly Dictionary<string, IShippingStrategy> strategies;
    private readonly IShippingStrategy fallback;

    public ShippingCalculator(IEnumerable<IShippingStrategy> strategies)
    {
        this.strategies = strategies.ToDictionary(s => s.Method, StringComparer.Ordinal);
        fallback = this.strategies.GetValueOrDefault(StandardShippingStrategy.MethodName)
            ?? throw new InvalidOperationException("A standard shipping strategy must be registered.");
    }

    public decimal Calculate(string? shippingMethod, decimal subtotal, decimal totalWeight)
    {
        var strategy = shippingMethod != null && strategies.TryGetValue(shippingMethod, out var match)
            ? match
            : fallback;

        var shipping = strategy.CalculateBaseCost(subtotal);

        if (totalWeight > HeavyShipmentWeightLimit)
        {
            shipping += decimal.Round(
                (totalWeight - HeavyShipmentWeightLimit) * HeavyShipmentCostPerWeightUnit,
                2,
                MidpointRounding.AwayFromZero);
        }

        return shipping;
    }
}
