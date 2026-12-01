using System.Diagnostics;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Thin seam over <see cref="Process.Start(ProcessStartInfo)"/> so <see cref="ClementineLauncherGateway"/>
/// can be tested without launching Clementine.
/// </summary>
internal interface IProcessLauncher
{
    /// <summary>Starts the process described by <paramref name="startInfo"/> without waiting for it.</summary>
    /// <exception cref="System.ComponentModel.Win32Exception">The executable could not be started.</exception>
    void Start(ProcessStartInfo startInfo);
}
