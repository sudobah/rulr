namespace Rulr.Core;

/// <summary>
/// Evaluates compiled <see cref="IRule{TContext}"/> instances in declared order.
/// </summary>
/// <remarks>
/// Match policy: every rule is asked <c>Matches</c> in the order supplied to
/// the constructor. The runner does not short-circuit on the first hit.
/// If two or more rules match, the result is <see cref="RuleRunStatus.Conflict"/>
/// and no <c>Decide</c> is called. Production must not silently pick a winner.
/// </remarks>
public sealed class RuleRunner<TContext>
{
    private readonly IReadOnlyList<IRule<TContext>> _rules;

    public RuleRunner(IEnumerable<IRule<TContext>> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules as IReadOnlyList<IRule<TContext>> ?? rules.ToList();
    }

    public IReadOnlyList<IRule<TContext>> Rules => _rules;

    public RuleRunResult Run(TContext context)
    {
        var matched = new List<IRule<TContext>>();

        foreach (var rule in _rules)
        {
            if (rule.Matches(context))
            {
                matched.Add(rule);
            }
        }

        if (matched.Count == 0)
        {
            return RuleRunResult.NoMatch();
        }

        if (matched.Count > 1)
        {
            return RuleRunResult.Conflict(matched.Select(rule => rule.Name).ToList());
        }

        var winner = matched[0];
        return RuleRunResult.Applied(winner.Decide(context));
    }
}
