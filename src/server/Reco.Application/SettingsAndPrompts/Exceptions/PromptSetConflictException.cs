namespace Reco.Application.SettingsAndPrompts.Exceptions;

/// <summary>
/// Thrown when a prompt set name is already used by another set (names are unique, ignoring case).
/// The API maps it to HTTP 409 Conflict.
/// </summary>
public sealed class PromptSetConflictException : Exception
{
    /// <summary>Initializes a new instance for the clashing name.</summary>
    /// <param name="name">The name that is already taken.</param>
    public PromptSetConflictException(string name)
        : base($"A prompt set named '{name}' already exists.")
    {
    }
}
