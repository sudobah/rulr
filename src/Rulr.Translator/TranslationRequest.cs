namespace Rulr.Translator;

/// <summary>Input to an authoring-time translator. Not used in production.</summary>
public sealed record TranslationRequest(
    string NaturalLanguage,
    string ContextTypeName,
    string? ContextShape = null);
