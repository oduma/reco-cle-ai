namespace Reco.Application.LibraryIntegration.Models;

/// <summary>
/// One provider-neutral turn of conversation history sent to an <see cref="Abstractions.ILlmGateway"/>.
/// Each gateway maps <see cref="Role"/> to its own wire vocabulary (e.g. Ollama's <c>assistant</c>).
/// Owned by Phase 3B (#3).
/// </summary>
public sealed record ConversationMessage
{
    /// <summary>The role of a message written by the user.</summary>
    public const string UserRole = "user";

    /// <summary>The role of a message written by the model.</summary>
    public const string ModelRole = "model";

    private ConversationMessage(string role, string content)
    {
        Role = role;
        Content = content;
    }

    /// <summary>Gets <see cref="UserRole"/> or <see cref="ModelRole"/>.</summary>
    public string Role { get; }

    /// <summary>Gets the non-blank message text, unmodified.</summary>
    public string Content { get; }

    /// <summary>
    /// Creates a message.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// <paramref name="role"/> is not exactly <see cref="UserRole"/> or <see cref="ModelRole"/>, or
    /// <paramref name="content"/> is <see langword="null"/>, empty or whitespace.
    /// </exception>
    public static ConversationMessage Create(string role, string content)
    {
        if (role is not (UserRole or ModelRole))
        {
            throw new ArgumentException($"Role must be '{UserRole}' or '{ModelRole}'.", nameof(role));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Content is required.", nameof(content));
        }

        return new ConversationMessage(role, content);
    }
}
