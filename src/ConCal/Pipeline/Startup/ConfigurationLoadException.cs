namespace ConCal.Pipeline.Startup;

/// <summary>
/// A configuration file could not be loaded. The message is safe to print: it names the file but never its content.
/// </summary>
internal sealed class ConfigurationLoadException(string message) : Exception(message)
{
    /// <summary>The process exit code for a configuration load failure.</summary>
    public const int ExitCode = 2;
}
