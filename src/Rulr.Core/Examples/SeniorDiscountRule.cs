namespace Rulr.Core.Examples;

/// <summary>
/// Sample compiled rule: customers aged 65+ receive 10% off.
/// This is ordinary C#, the shape a translator is expected to emit.
/// </summary>
public sealed class SeniorDiscountRule : IRule<Order>
{
    public string Name => "SeniorDiscount";

    public bool Matches(Order context) => context.CustomerAge >= 65;

    public RuleDecision Decide(Order context) =>
        new(Name, "10% senior discount", DiscountPercent: 10m);
}
