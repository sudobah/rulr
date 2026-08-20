namespace Rulr.Core;

/// <summary>Example domain context used by sample rules and tests.</summary>
public sealed class Order
{
    public required string Id { get; init; }

    public required string Customer { get; init; }

    public decimal Subtotal { get; init; }

    public int CustomerAge { get; init; }
}
