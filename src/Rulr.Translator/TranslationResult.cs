namespace Rulr.Translator;

/// <summary>
/// Proposed artifacts for a PR. None of this is executed until a human merges
/// the C# into the runtime project.
/// </summary>
public sealed record TranslationResult(
    string ProposedRuleSource,
    string ProposedTestSource,
    PullRequestDescription PullRequest);
