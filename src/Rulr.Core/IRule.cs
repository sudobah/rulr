namespace Rulr.Core;

/// <summary>
/// A compiled business rule against a typed context. Production only ever
/// executes these; natural language never reaches this interface.
/// </summary>
public interface IRule<in TContext>
{
    /// <summary>Stable name used in decisions and conflict reports.</summary>
    string Name { get; }

    /// <summary>
    /// Whether this rule applies to <paramref name="context"/>.
    /// <see cref="RuleRunner{TContext}"/> calls this for every rule in
    /// declared order; a true result is not a silent win if another rule
    /// also returns true.
    /// </summary>
    bool Matches(TContext context);

    /// <summary>
    /// Produce the decision. Only called when this is the single matching rule.
    /// </summary>
    RuleDecision Decide(TContext context);
}
