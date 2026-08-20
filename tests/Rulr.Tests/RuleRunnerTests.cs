using Rulr.Core;
using Rulr.Core.Examples;

namespace Rulr.Tests;

public sealed class RuleRunnerTests
{
    private static Order Order(
        decimal subtotal,
        int age,
        string id = "o-1",
        string customer = "Ada") =>
        new()
        {
            Id = id,
            Customer = customer,
            Subtotal = subtotal,
            CustomerAge = age,
        };

    [Fact]
    public void Evaluates_Matches_in_declared_list_order()
    {
        var log = new List<string>();
        var first = new RecordingRule("first", matches: false, log);
        var second = new RecordingRule("second", matches: true, log);
        var third = new RecordingRule("third", matches: false, log);
        var runner = new RuleRunner<Order>([first, second, third]);

        var result = runner.Run(Order(subtotal: 10m, age: 30));

        Assert.Equal(["first", "second", "third"], log);
        Assert.Equal(RuleRunStatus.Applied, result.Status);
        Assert.Equal("second", result.Decision!.RuleName);
    }

    [Fact]
    public void Does_not_short_circuit_after_the_first_match()
    {
        var log = new List<string>();
        var early = new RecordingRule("early", matches: true, log);
        var late = new RecordingRule("late", matches: false, log);
        var runner = new RuleRunner<Order>([early, late]);

        runner.Run(Order(subtotal: 10m, age: 30));

        Assert.Equal(["early", "late"], log);
    }

    [Fact]
    public void Senior_discount_applies_to_an_older_customer()
    {
        var runner = new RuleRunner<Order>([new SeniorDiscountRule()]);

        var result = runner.Run(Order(subtotal: 40m, age: 70));

        Assert.Equal(RuleRunStatus.Applied, result.Status);
        Assert.Equal("SeniorDiscount", result.Decision!.RuleName);
        Assert.Equal(10m, result.Decision.DiscountPercent);
        Assert.Equal(["SeniorDiscount"], result.MatchedRuleNames);
    }

    [Fact]
    public void Senior_discount_does_not_match_a_younger_customer()
    {
        var runner = new RuleRunner<Order>([new SeniorDiscountRule()]);

        var result = runner.Run(Order(subtotal: 40m, age: 40));

        Assert.Equal(RuleRunStatus.NoMatch, result.Status);
        Assert.Null(result.Decision);
        Assert.Empty(result.MatchedRuleNames);
    }

    [Fact]
    public void Two_matching_rules_are_a_conflict_not_a_silent_winner()
    {
        var runner = new RuleRunner<Order>(
        [
            new SeniorDiscountRule(),
            new LargeOrderDiscountRule(),
        ]);

        var result = runner.Run(Order(subtotal: 200m, age: 70));

        Assert.Equal(RuleRunStatus.Conflict, result.Status);
        Assert.Null(result.Decision);
        Assert.Equal(["SeniorDiscount", "LargeOrderDiscount"], result.MatchedRuleNames);
    }

    [Fact]
    public void Conflict_preserves_declared_order_of_matching_names()
    {
        var runner = new RuleRunner<Order>(
        [
            new LargeOrderDiscountRule(),
            new SeniorDiscountRule(),
        ]);

        var result = runner.Run(Order(subtotal: 200m, age: 70));

        Assert.Equal(RuleRunStatus.Conflict, result.Status);
        Assert.Equal(["LargeOrderDiscount", "SeniorDiscount"], result.MatchedRuleNames);
    }

    [Fact]
    public void No_conflict_when_only_one_of_two_registered_rules_matches()
    {
        var runner = new RuleRunner<Order>(
        [
            new SeniorDiscountRule(),
            new LargeOrderDiscountRule(),
        ]);

        var result = runner.Run(Order(subtotal: 40m, age: 70));

        Assert.Equal(RuleRunStatus.Applied, result.Status);
        Assert.Equal("SeniorDiscount", result.Decision!.RuleName);
    }

    private sealed class RecordingRule : IRule<Order>
    {
        private readonly bool _matches;
        private readonly List<string> _log;

        public RecordingRule(string name, bool matches, List<string> log)
        {
            Name = name;
            _matches = matches;
            _log = log;
        }

        public string Name { get; }

        public bool Matches(Order context)
        {
            _log.Add(Name);
            return _matches;
        }

        public RuleDecision Decide(Order context) => new(Name, "recorded");
    }
}
