namespace Rulr.Core;

/// <summary>
/// Outcome of evaluating a rule set against one context.
/// When <see cref="Status"/> is <see cref="RuleRunStatus.Conflict"/>,
/// <see cref="MatchedRuleNames"/> lists every matching rule in declared order
/// and <see cref="Decision"/> is null.
/// </summary>
public sealed class RuleRunResult
{
    private RuleRunResult(
        RuleRunStatus status,
        RuleDecision? decision,
        IReadOnlyList<string> matchedRuleNames)
    {
        Status = status;
        Decision = decision;
        MatchedRuleNames = matchedRuleNames;
    }

    public RuleRunStatus Status { get; }

    public RuleDecision? Decision { get; }

    /// <summary>Matching rule names in the order the runner evaluated them.</summary>
    public IReadOnlyList<string> MatchedRuleNames { get; }

    public static RuleRunResult NoMatch() =>
        new(RuleRunStatus.NoMatch, decision: null, matchedRuleNames: []);

    public static RuleRunResult Applied(RuleDecision decision) =>
        new(RuleRunStatus.Applied, decision, [decision.RuleName]);

    public static RuleRunResult Conflict(IReadOnlyList<string> matchedRuleNames)
    {
        if (matchedRuleNames.Count < 2)
        {
            throw new ArgumentException(
                "A conflict requires at least two matching rules.",
                nameof(matchedRuleNames));
        }

        return new(RuleRunStatus.Conflict, decision: null, matchedRuleNames);
    }
}
