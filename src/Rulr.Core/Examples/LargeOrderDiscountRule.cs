namespace Rulr.Core.Examples;

/// <summary>
/// Sample compiled rule: orders of 100 or more receive 5% off.
/// Intentionally overlaps seniors with large baskets so conflict tests are obvious.
/// </summary>
public sealed class LargeOrderDiscountRule : IRule<Order>
{
    public string Name => "LargeOrderDiscount";

    public bool Matches(Order context) => context.Subtotal >= 100m;

    public RuleDecision Decide(Order context) =>
        new(Name, "5% large-order discount", DiscountPercent: 5m);
}
