namespace Rulr.Core;

/// <summary>The outcome of a single compiled rule that was applied.</summary>
public sealed record RuleDecision(
    string RuleName,
    string Outcome,
    decimal? DiscountPercent = null);
