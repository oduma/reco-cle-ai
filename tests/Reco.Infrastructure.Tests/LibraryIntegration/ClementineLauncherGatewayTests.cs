// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #53, Epic #3 FR-4.5 / AC-10) - ClementineLauncherGateway : IClementineLauncherGateway.
//
//   * each path: file:// URIs are decoded to local paths ("Invalid file URI: <uri>" when unparsable);
//     the local file must exist ("File not found: <path>")
//   * no paths → "No valid file paths provided."
//   * CLEMENTINE_EXE_PATH via IAppSettingsReader (fallback SettingDefaults.ClementineExePath); a rooted
//     executable must exist ("Clementine not found at: <exe>"); a bare command name is resolved via PATH
//   * IProcessLauncher.Start(UseShellExecute = false, CreateNoWindow = true, ArgumentList = -a <path> ...)
//   * a launcher exception → Failure(exception message); otherwise Success
// ─────────────────────────────────────────────────────────────────────────────

using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class ClementineLauncherGatewayTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("reco-launcher-").FullName;
    private readonly IProcessLauncher _launcher = Substitute.For<IProcessLauncher>();
    private readonly CapturingLogger<ClementineLauncherGateway> _logger = new();
    private readonly FakeSettingsReader _settings = new FakeSettingsReader()
        .Set(AppSettingKeys.ClementineExePath, "clementine");
    private ProcessStartInfo? _started;

    public ClementineLauncherGatewayTests() =>
        _launcher.When(l => l.Start(Arg.Any<ProcessStartInfo>())).Do(c => _started = c.Arg<ProcessStartInfo>());

    public void Dispose()
    {
        foreach (var file in Directory.GetFiles(_dir))
        {
            File.Delete(file);
        }

        Directory.Delete(_dir);
    }

    private ClementineLauncherGateway CreateSut() => new(_launcher, _settings, _logger);

    private string NewFile(string name)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, "audio");
        return path;
    }

    [Fact]
    public async Task ExistingFiles_AreLaunchedWithOneDashAPairEach()
    {
        var one = NewFile("one.mp3");
        var two = NewFile("two words.flac");

        var result = await CreateSut().AddToPlaylistAsync([one, two]);

        result.Should().Be(ClementineLaunchResult.Success);
        _launcher.Received(1).Start(Arg.Any<ProcessStartInfo>());
        _started!.FileName.Should().Be("clementine", "a bare command name is accepted and resolved via PATH");
        _started.UseShellExecute.Should().BeFalse();
        _started.CreateNoWindow.Should().BeTrue();
        _started.ArgumentList.Should().Equal("-a", one, "-a", two);
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Information && e.Text.Contains('2'));
    }

    [Fact]
    public async Task FileUris_AreDecodedToLocalPaths()
    {
        var path = NewFile("Space Oddity (2015).mp3");
        var uri = new Uri(path).AbsoluteUri;
        uri.Should().StartWith("file://").And.Contain("%20");

        var result = await CreateSut().AddToPlaylistAsync([uri.Replace("file://", "FILE://")]);

        result.IsSuccess.Should().BeTrue();
        _started!.ArgumentList.Should().Equal("-a", path);
    }

    [Fact]
    public async Task InvalidFileUri_FailsWithoutLaunching()
    {
        const string bad = "file://[::1/broken.mp3";

        var result = await CreateSut().AddToPlaylistAsync([NewFile("ok.mp3"), bad]);

        result.Error.Should().Be($"Invalid file URI: {bad}");
        _launcher.DidNotReceiveWithAnyArgs().Start(default!);
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task MissingFile_FailsWithTheDecodedPath()
    {
        var missing = Path.Combine(_dir, "missing track.mp3");

        var result = await CreateSut().AddToPlaylistAsync([new Uri(missing).AbsoluteUri]);

        result.Error.Should().Be($"File not found: {missing}");
        _launcher.DidNotReceiveWithAnyArgs().Start(default!);
    }

    [Fact]
    public async Task EmptyList_Fails()
    {
        var result = await CreateSut().AddToPlaylistAsync([]);

        result.Error.Should().Be("No valid file paths provided.");
        _launcher.DidNotReceiveWithAnyArgs().Start(default!);
    }

    [Fact]
    public async Task MissingRootedExecutable_Fails()
    {
        var exe = Path.Combine(_dir, "no-such-clementine.exe");
        _settings.Set(AppSettingKeys.ClementineExePath, exe);

        var result = await CreateSut().AddToPlaylistAsync([NewFile("a.mp3")]);

        result.Error.Should().Be($"Clementine not found at: {exe}");
        _launcher.DidNotReceiveWithAnyArgs().Start(default!);
    }

    [Fact]
    public async Task ExistingRootedExecutable_IsLaunched()
    {
        var exe = NewFile("clementine.exe");
        _settings.Set(AppSettingKeys.ClementineExePath, exe);

        var result = await CreateSut().AddToPlaylistAsync([NewFile("a.mp3")]);

        result.IsSuccess.Should().BeTrue();
        _started!.FileName.Should().Be(exe);
    }

    [Fact]
    public async Task ExecutablePath_FallsBackToThePlatformDefault()
    {
        var settings = new FakeSettingsReader();
        var sut = new ClementineLauncherGateway(_launcher, settings, _logger);

        await sut.AddToPlaylistAsync([NewFile("a.mp3")]);

        settings.StringReads.Should().Equal((AppSettingKeys.ClementineExePath, SettingDefaults.ClementineExePath));
    }

    [Fact]
    public async Task LauncherException_BecomesAFailure()
    {
        _launcher.When(l => l.Start(Arg.Any<ProcessStartInfo>()))
            .Do(_ => throw new InvalidOperationException("The system cannot find the file specified."));

        var result = await CreateSut().AddToPlaylistAsync([NewFile("a.mp3")]);

        result.Error.Should().Be("The system cannot find the file specified.");
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Error);
    }

    [Fact]
    public async Task LauncherExceptionWithoutAMessage_StillBecomesAFailure()
    {
        _launcher.When(l => l.Start(Arg.Any<ProcessStartInfo>())).Do(_ => throw new Exception(" "));

        var result = await CreateSut().AddToPlaylistAsync([NewFile("a.mp3")]);

        result.Error.Should().Be("Failed to launch Clementine.");
    }

    [Fact]
    public async Task NullPaths_Throw()
    {
        var act = () => CreateSut().AddToPlaylistAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("filePaths");
    }
}
