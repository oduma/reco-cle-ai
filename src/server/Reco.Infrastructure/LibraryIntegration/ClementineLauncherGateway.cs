using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Appends local files to the Clementine playlist via <c>CLEMENTINE_EXE_PATH -a &lt;path&gt;...</c>
/// (Epic #3 FR-4.5), ported from the legacy <c>ClementineLauncherService</c>. Expected failures are
/// returned as <see cref="ClementineLaunchResult.Failure"/> values.
/// </summary>
internal sealed class ClementineLauncherGateway(
    IProcessLauncher launcher,
    IAppSettingsReader settings,
    ILogger<ClementineLauncherGateway> logger) : IClementineLauncherGateway
{
    private const string FileUriPrefix = "file://";

    private static readonly SettingKey ExePathKey = SettingKey.Create(AppSettingKeys.ClementineExePath);

    public async Task<ClementineLaunchResult> AddToPlaylistAsync(
        IReadOnlyCollection<string> filePaths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filePaths);

        var localPaths = new List<string>(filePaths.Count);
        foreach (var filePath in filePaths)
        {
            var localPath = filePath;
            if (filePath.StartsWith(FileUriPrefix, StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(filePath, UriKind.Absolute, out var uri))
                {
                    logger.LogWarning("[Clementine] Could not parse file URI: {FilePath}", filePath);
                    return ClementineLaunchResult.Failure($"Invalid file URI: {filePath}");
                }

                localPath = uri.LocalPath;
            }

            if (!File.Exists(localPath))
            {
                logger.LogWarning("[Clementine] Track file not found: {LocalPath}", localPath);
                return ClementineLaunchResult.Failure($"File not found: {localPath}");
            }

            localPaths.Add(localPath);
        }

        if (localPaths.Count == 0)
        {
            return ClementineLaunchResult.Failure("No valid file paths provided.");
        }

        var exePath = await settings.GetStringAsync(ExePathKey, SettingDefaults.ClementineExePath, cancellationToken);

        // A bare command name (e.g. "clementine") is resolved via PATH by the OS, so only rooted paths are checked.
        if (Path.IsPathRooted(exePath) && !File.Exists(exePath))
        {
            logger.LogWarning("[Clementine] Executable not found at: {ExePath}", exePath);
            return ClementineLaunchResult.Failure($"Clementine not found at: {exePath}");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var path in localPaths)
        {
            startInfo.ArgumentList.Add("-a");
            startInfo.ArgumentList.Add(path);
        }

        try
        {
            launcher.Start(startInfo);
            logger.LogInformation("[Clementine] Launched Clementine with {Count} track(s)", localPaths.Count);
            return ClementineLaunchResult.Success;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[Clementine] Failed to launch Clementine");
            return ClementineLaunchResult.Failure(
                string.IsNullOrWhiteSpace(ex.Message) ? "Failed to launch Clementine." : ex.Message);
        }
    }
}
