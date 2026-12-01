using System.Diagnostics;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Starts real OS processes (fire-and-forget). Only the local <see cref="Process"/> handle is released;
/// the started process keeps running. Stateless, so registered as a Singleton.
/// </summary>
internal sealed class SystemProcessLauncher : IProcessLauncher
{
    public void Start(ProcessStartInfo startInfo)
    {
        var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        finally
        {
            process.Dispose();
        }
    }
}
