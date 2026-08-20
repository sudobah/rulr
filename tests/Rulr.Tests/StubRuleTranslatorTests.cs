using Rulr.Translator;

namespace Rulr.Tests;

public sealed class StubRuleTranslatorTests
{
    private readonly StubRuleTranslator _translator = new();

    private static TranslationRequest Request(string sentence, string context = "Order") =>
        new(sentence, context, ContextShape: "Id, Customer, Subtotal, CustomerAge");

    [Fact]
    public void Maps_senior_phrase_to_senior_discount_source()
    {
        var result = _translator.Translate(Request("Seniors get 10% off"));

        Assert.Contains("class SeniorDiscountRule", result.ProposedRuleSource);
        Assert.Contains("IRule<Order>", result.ProposedRuleSource);
        Assert.Contains("CustomerAge >= 65", result.ProposedRuleSource);
        Assert.Contains("10m", result.ProposedRuleSource);
        Assert.Contains("SeniorDiscountRuleTests", result.ProposedTestSource);
        Assert.Equal("Seniors get 10% off", result.PullRequest.OriginalSentence);
        Assert.Contains("65", result.PullRequest.Interpretation);
        Assert.Contains("Conflict", result.PullRequest.ConflictNote);
    }

    [Fact]
    public void Maps_close_senior_variant()
    {
        var result = _translator.Translate(Request("Give senior customers a 10 percent discount"));

        Assert.Contains("SeniorDiscountRule", result.ProposedRuleSource);
        Assert.DoesNotContain("TODO", result.ProposedRuleSource);
    }

    [Fact]
    public void Maps_large_order_phrase_to_large_order_source()
    {
        var result = _translator.Translate(Request("Orders over 100 get 5% off"));

        Assert.Contains("class LargeOrderDiscountRule", result.ProposedRuleSource);
        Assert.Contains("Subtotal >= 100m", result.ProposedRuleSource);
        Assert.Contains("5m", result.ProposedRuleSource);
        Assert.Contains("LargeOrderDiscountRuleTests", result.ProposedTestSource);
        Assert.Contains("Conflict", result.PullRequest.TestsSummary);
    }

    [Fact]
    public void Unknown_sentence_emits_valid_todo_rule_not_an_llm_call()
    {
        var sentence = "Refund pineapple toppings on Tuesdays";
        var result = _translator.Translate(Request(sentence));

        Assert.Contains("class UntranslatedRule", result.ProposedRuleSource);
        Assert.Contains("TODO", result.ProposedRuleSource);
        Assert.Contains(sentence, result.ProposedRuleSource);
        Assert.Contains("Matches(Order context) => false", result.ProposedRuleSource);
        Assert.Contains("Stub_does_not_match_until_translated", result.ProposedTestSource);
        Assert.Contains("Unrecognized", result.PullRequest.Interpretation);
        Assert.Contains("never matches", result.PullRequest.Interpretation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Implements_the_translator_interface()
    {
        IRuleTranslator translator = _translator;
        var result = translator.Translate(Request("Seniors get 10% off"));

        Assert.False(string.IsNullOrWhiteSpace(result.ProposedRuleSource));
        Assert.False(string.IsNullOrWhiteSpace(result.ProposedTestSource));
    }

    [Fact]
    public void Rejects_empty_natural_language()
    {
        Assert.Throws<ArgumentException>(() => _translator.Translate(Request("  ")));
    }
}
