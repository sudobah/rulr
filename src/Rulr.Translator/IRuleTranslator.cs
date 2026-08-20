namespace Rulr.Translator;

/// <summary>
/// Authoring-time translation of natural language into proposed C#.
/// Implementations may call an LLM later; the runtime never should.
/// </summary>
public interface IRuleTranslator
{
    TranslationResult Translate(TranslationRequest request);
}
