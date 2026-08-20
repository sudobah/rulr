namespace Rulr.Translator;

/// <summary>
/// Text meant to land in a pull request so humans approve compiled C#,
/// not a prompt.
/// </summary>
public sealed record PullRequestDescription(
    string OriginalSentence,
    string Interpretation,
    string TestsSummary,
    string ConflictNote);
