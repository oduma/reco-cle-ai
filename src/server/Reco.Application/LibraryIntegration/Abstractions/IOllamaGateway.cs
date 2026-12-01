namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// The local Ollama ("Inner Voice") <see cref="ILlmGateway"/>. A marker interface so handlers can
/// inject the local provider explicitly; callers pass <c>OLLAMA_WHISPER_MODEL</c> or
/// <c>OLLAMA_SHOUT_MODEL</c> as the <c>model</c> argument. Implemented by Phase 3B (#3).
/// </summary>
public interface IOllamaGateway : ILlmGateway;
