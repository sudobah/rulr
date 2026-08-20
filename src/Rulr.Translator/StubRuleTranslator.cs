namespace Rulr.Translator;

/// <summary>
/// Deterministic fake. Maps a handful of phrases to known example rules.
/// Unknown sentences still produce a valid TODO-marked <c>IRule</c> class.
/// Does not call any network or LLM.
/// </summary>
public sealed class StubRuleTranslator : IRuleTranslator
{
    public const string ConflictNote =
        "RuleRunner evaluates every compiled rule in declared order. " +
        "If two or more rules match the same context, the run is a Conflict " +
        "and no decision is applied. Do not merge overlapping match conditions " +
        "without resolving them in review.";

    public TranslationResult Translate(TranslationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.NaturalLanguage))
        {
            throw new ArgumentException("Natural language text is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.ContextTypeName))
        {
            throw new ArgumentException("A target context type name is required.", nameof(request));
        }

        var key = Normalize(request.NaturalLanguage);

        if (IsSeniorDiscount(key))
        {
            return SeniorDiscount(request);
        }

        if (IsLargeOrderDiscount(key))
        {
            return LargeOrderDiscount(request);
        }

        return Fallback(request);
    }

    private static string Normalize(string text) =>
        text.Trim().ToLowerInvariant();

    private static bool IsSeniorDiscount(string key) =>
        key.Contains("senior", StringComparison.Ordinal) &&
        (key.Contains("10%", StringComparison.Ordinal) ||
         key.Contains("10 percent", StringComparison.Ordinal) ||
         key.Contains("10 per cent", StringComparison.Ordinal));

    private static bool IsLargeOrderDiscount(string key) =>
        (key.Contains("over 100", StringComparison.Ordinal) ||
         key.Contains("over $100", StringComparison.Ordinal) ||
         key.Contains(">= 100", StringComparison.Ordinal)) &&
        (key.Contains("5%", StringComparison.Ordinal) ||
         key.Contains("5 percent", StringComparison.Ordinal) ||
         key.Contains("5 per cent", StringComparison.Ordinal));

    private static TranslationResult SeniorDiscount(TranslationRequest request) =>
        new(
            ProposedRuleSource: RuleSource(
                className: "SeniorDiscountRule",
                contextType: request.ContextTypeName,
                name: "SeniorDiscount",
                matchExpression: "context.CustomerAge >= 65",
                outcome: "10% senior discount",
                discount: "10m"),
            ProposedTestSource: TestSource(
                className: "SeniorDiscountRule",
                contextType: request.ContextTypeName,
                ruleName: "SeniorDiscount",
                arrange: """
                    var order = new Order
                    {
                        Id = "o-senior",
                        Customer = "Ada",
                        Subtotal = 40m,
                        CustomerAge = 70,
                    };
                    """,
                expectedDiscount: "10m"),
            PullRequest: new PullRequestDescription(
                OriginalSentence: request.NaturalLanguage,
                Interpretation:
                    $"Customers aged 65+ on {request.ContextTypeName} receive a 10% discount " +
                    "(compiled SeniorDiscountRule; match is CustomerAge >= 65).",
                TestsSummary:
                    "Applies 10% when CustomerAge is 65 or more; does not match younger customers.",
                ConflictNote: ConflictNote));

    private static TranslationResult LargeOrderDiscount(TranslationRequest request) =>
        new(
            ProposedRuleSource: RuleSource(
                className: "LargeOrderDiscountRule",
                contextType: request.ContextTypeName,
                name: "LargeOrderDiscount",
                matchExpression: "context.Subtotal >= 100m",
                outcome: "5% large-order discount",
                discount: "5m"),
            ProposedTestSource: TestSource(
                className: "LargeOrderDiscountRule",
                contextType: request.ContextTypeName,
                ruleName: "LargeOrderDiscount",
                arrange: """
                    var order = new Order
                    {
                        Id = "o-large",
                        Customer = "Ada",
                        Subtotal = 150m,
                        CustomerAge = 30,
                    };
                    """,
                expectedDiscount: "5m"),
            PullRequest: new PullRequestDescription(
                OriginalSentence: request.NaturalLanguage,
                Interpretation:
                    $"Orders with Subtotal >= 100 on {request.ContextTypeName} receive a 5% discount " +
                    "(compiled LargeOrderDiscountRule).",
                TestsSummary:
                    "Applies 5% when Subtotal is 100 or more; does not match smaller orders. " +
                    "A senior with a large basket will Conflict with SeniorDiscountRule if both are registered.",
                ConflictNote: ConflictNote));

    private static TranslationResult Fallback(TranslationRequest request)
    {
        var className = "UntranslatedRule";
        var contextType = request.ContextTypeName;
        var escaped = request.NaturalLanguage.Replace("\"", "\\\"");

        var ruleSource = $$"""
            using Rulr.Core;

            namespace Rulr.Core.Examples;

            // TODO: translate the natural-language rule into match + decide.
            // Original: {{escaped}}
            // Context: {{contextType}}{{ShapeComment(request)}}
            public sealed class {{className}} : IRule<{{contextType}}>
            {
                public string Name => "{{className}}";

                public bool Matches({{contextType}} context) => false;

                public RuleDecision Decide({{contextType}} context) =>
                    throw new InvalidOperationException(
                        "TODO: StubRuleTranslator could not map this sentence. " +
                        "Replace Matches/Decide before merge.");
            }
            """;

        var testSource = $$"""
            using Rulr.Core;
            using Rulr.Core.Examples;
            using Xunit;

            public sealed class {{className}}Tests
            {
                [Fact]
                public void Stub_does_not_match_until_translated()
                {
                    var rule = new {{className}}();
                    var order = new Order
                    {
                        Id = "o-todo",
                        Customer = "Ada",
                        Subtotal = 10m,
                        CustomerAge = 40,
                    };

                    Assert.False(rule.Matches(order));
                }
            }
            """;

        return new TranslationResult(
            ProposedRuleSource: ruleSource.TrimStart(),
            ProposedTestSource: testSource.TrimStart(),
            PullRequest: new PullRequestDescription(
                OriginalSentence: request.NaturalLanguage,
                Interpretation:
                    "Unrecognized sentence. Stub emitted a valid IRule that never matches. " +
                    "Replace the TODO before merging; do not ship UntranslatedRule to production.",
                TestsSummary:
                    "The generated test only asserts the stub does not match. Add real cases once translated.",
                ConflictNote: ConflictNote));
    }

    private static string ShapeComment(TranslationRequest request) =>
        string.IsNullOrWhiteSpace(request.ContextShape)
            ? ""
            : $"\n// Shape: {request.ContextShape}";

    private static string RuleSource(
        string className,
        string contextType,
        string name,
        string matchExpression,
        string outcome,
        string discount) =>
        $$"""
        using Rulr.Core;

        namespace Rulr.Core.Examples;

        public sealed class {{className}} : IRule<{{contextType}}>
        {
            public string Name => "{{name}}";

            public bool Matches({{contextType}} context) => {{matchExpression}};

            public RuleDecision Decide({{contextType}} context) =>
                new(Name, "{{outcome}}", DiscountPercent: {{discount}});
        }
        """.TrimStart();

    private static string TestSource(
        string className,
        string contextType,
        string ruleName,
        string arrange,
        string expectedDiscount) =>
        $$"""
        using Rulr.Core;
        using Rulr.Core.Examples;
        using Xunit;

        public sealed class {{className}}Tests
        {
            [Fact]
            public void Applies_when_the_compiled_match_is_true()
            {
                {{arrange.Trim()}}
                var runner = new RuleRunner<{{contextType}}>([new {{className}}()]);

                var result = runner.Run(order);

                Assert.Equal(RuleRunStatus.Applied, result.Status);
                Assert.Equal("{{ruleName}}", result.Decision!.RuleName);
                Assert.Equal({{expectedDiscount}}, result.Decision.DiscountPercent);
            }
        }
        """.TrimStart();
}
