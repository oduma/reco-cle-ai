// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #53, Epic #3 FR-4.5) - SystemProcessLauncher : IProcessLauncher.
//
//   Start(startInfo) starts a real OS process (fire-and-forget; the Process handle is released) and
//   lets start failures (e.g. an unknown executable) propagate to the caller.
// ─────────────────────────────────────────────────────────────────────────────

using System.ComponentModel;
using System.Diagnostics;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class SystemProcessLauncherTests
{
    [Fact]
    public void Start_LaunchesAHarmlessProcess()
    {
        var marker = Path.Combine(Path.GetTempPath(), $"reco-launcher-{Guid.NewGuid():N}.txt");
        var startInfo = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "echo started>" + marker } }
            : new ProcessStartInfo("/bin/sh") { ArgumentList = { "-c", $"echo started > '{marker}'" } };
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;

        try
        {
            new SystemProcessLauncher().Start(startInfo);

            SpinWait.SpinUntil(() => File.Exists(marker) && new FileInfo(marker).Length > 0, TimeSpan.FromSeconds(30))
                .Should().BeTrue("the launched process writes the marker file");
        }
        finally
        {
            SpinWait.SpinUntil(() =>
            {
                try
                {
                    File.Delete(marker);
                    return true;
                }
                catch (IOException)
                {
                    return false;
                }
            }, TimeSpan.FromSeconds(10));
        }
    }

    [Fact]
    public void Start_UnknownExecutable_Throws()
    {
        var startInfo = new ProcessStartInfo($"reco-no-such-exe-{Guid.NewGuid():N}")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        var act = () => new SystemProcessLauncher().Start(startInfo);

        act.Should().Throw<Win32Exception>();
    }
}
