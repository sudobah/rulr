namespace Rulr.Core;

/// <summary>
/// Result of one <see cref="RuleRunner{TContext}"/> pass.
/// Multiple matches are reported as <see cref="Conflict"/>, never chosen at random.
/// </summary>
public enum RuleRunStatus
{
    NoMatch,
    Applied,
    Conflict
}
