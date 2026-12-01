namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// The Google Gemini ("Cosmic Voice") <see cref="ILlmGateway"/>. A marker interface so handlers can
/// inject the cloud provider explicitly; the default model is <c>GEMINI_MODEL</c>.
/// Implemented by Phase 3B (#3).
/// </summary>
public interface IGeminiGateway : ILlmGateway;
