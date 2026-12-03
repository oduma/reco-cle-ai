namespace ConCal.Configuration;

/// <summary>Production <see cref="IEnvironmentVariableProvider"/> backed by the real process environment.</summary>
public sealed class SystemEnvironmentVariableProvider : IEnvironmentVariableProvider
{
    /// <inheritdoc />
    public string? GetEnvironmentVariable(string name) => Environment.GetEnvironmentVariable(name);
}
