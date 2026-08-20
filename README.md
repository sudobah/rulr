# rulr

A .NET business-rules compiler. Authors write rules in natural language.
rulr turns that into C#. A pull request is the approval gate. After merge,
production runs **only compiled C#**.

```
natural language  -->  translator (authoring time)  -->  C# + tests + PR text
                                                              |
                                                         human review
                                                              |
                                                         merge
                                                              |
production  -->  RuleRunner  -->  compiled IRule<TContext> classes
```

Production **never** evaluates English and **never** calls an LLM.

## Pipeline

1. Write a rule in plain language against a typed context (for example `Order`).
2. Run a translator. Today that is `StubRuleTranslator`, a deterministic fake.
   It emits:
   - proposed C# for an `IRule<TContext>` class (match + decide),
   - a proposed xUnit test,
   - a PR-shaped description (original sentence, interpretation, tests, conflict note).
3. Open a pull request. Humans read the C#, not the prompt.
4. After merge, `RuleRunner<TContext>` executes the compiled classes in **declared
   list order**. It does not interpret the original sentence.

## Conflict policy

`RuleRunner` evaluates **every** rule's `Matches` in the order you passed them in.
It does **not** stop at the first hit and it does **not** silently pick a winner.

| Matching rules | Result |
| --- | --- |
| 0 | `RuleRunStatus.NoMatch` |
| 1 | `RuleRunStatus.Applied` with that rule's `Decide` |
| 2+ | `RuleRunStatus.Conflict` listing every matching rule name |

Two discounts that both apply to the same order is a review problem, not a
runtime lottery. Overlapping rules should be split, ordered into separate
pipelines, or rewritten so only one matches.

## Projects

| Project | Role |
| --- | --- |
| `Rulr.Core` | Runtime: `IRule<T>`, `RuleRunner<T>`, sample `Order` + example rules |
| `Rulr.Translator` | Authoring-time NL → C# behind `IRuleTranslator`. Stub only. |
| `Rulr.Tests` | xUnit: runner order, sample rule, stub mapping, conflict |

## Build and test

Requires the .NET 9 SDK.

```bash
dotnet test Rulr.sln
```

Or from this directory:

```bash
dotnet test
```

## What is stubbed

`StubRuleTranslator` does **not** call OpenAI, Anthropic, or any network LLM.
A few hardcoded phrases map to known example rules (`SeniorDiscountRule`,
`LargeOrderDiscountRule`). Anything else still emits a **valid** `IRule` class
marked with `TODO` that never matches, plus a test that documents the gap.

Known stub phrases (case-insensitive):

- "seniors get 10% off" (and close variants mentioning seniors + 10%)
- "orders over 100 get 5% off" (and close variants mentioning over 100 + 5%)

## Adding a real translator later

Implement `IRuleTranslator` in `Rulr.Translator` (or a new project that
references it). Keep the same `TranslationRequest` / `TranslationResult` shape
so the PR description, C# source, and test source still go through review.

Do **not** call the translator from `RuleRunner` or from production hosts.
The runtime project has no translator dependency for that reason.

## Example

```csharp
var rules = new IRule<Order>[]
{
    new SeniorDiscountRule(),
    new LargeOrderDiscountRule(),
};

var runner = new RuleRunner<Order>(rules);

var seniorSmall = new Order
{
    Id = "o-1",
    Customer = "Ada",
    Subtotal = 40m,
    CustomerAge = 70,
};

var applied = runner.Run(seniorSmall);
// Applied: SeniorDiscount, 10%

var seniorLarge = new Order
{
    Id = "o-2",
    Customer = "Ada",
    Subtotal = 200m,
    CustomerAge = 70,
};

var conflict = runner.Run(seniorLarge);
// Conflict: SeniorDiscount and LargeOrderDiscount both matched
```
