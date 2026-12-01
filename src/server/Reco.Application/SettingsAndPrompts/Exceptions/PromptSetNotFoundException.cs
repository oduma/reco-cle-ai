namespace Reco.Application.SettingsAndPrompts.Exceptions;

/// <summary>
/// Thrown when a requested prompt set does not exist. The API maps it to HTTP 404 Not Found.
/// </summary>
public sealed class PromptSetNotFoundException : Exception
{
    /// <summary>Initializes a new instance for a prompt set looked up by id.</summary>
    /// <param name="id">The id that was not found.</param>
    public PromptSetNotFoundException(int id)
        : base($"Prompt set with id {id} was not found.")
    {
    }

    /// <summary>Initializes a new instance for a prompt set looked up by name.</summary>
    /// <param name="name">The name that was not found.</param>
    public PromptSetNotFoundException(string name)
        : base($"Prompt set '{name}' was not found.")
    {
    }
}
