namespace ConCal.Configuration;

/// <summary>Reads variables from the process environment. Abstracted so the API-key guard is testable.</summary>
public interface IEnvironmentVariableProvider
{
    /// <summary>Returns the value of the named environment variable, or <see langword="null"/> when it is not set.</summary>
    string? GetEnvironmentVariable(string name);
}
