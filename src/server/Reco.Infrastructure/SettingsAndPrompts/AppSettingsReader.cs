using System.Globalization;
using Microsoft.Extensions.Configuration;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.SettingsAndPrompts;

/// <summary>
/// Resolves effective setting values: the non-blank <c>app_settings</c> value; else, for secret keys only,
/// the non-blank <see cref="IConfiguration"/> (environment) value; else the caller's fallback.
/// Non-secret keys never read configuration. Nothing is cached, so Settings modal edits apply on the next call.
/// </summary>
internal sealed class AppSettingsReader : IAppSettingsReader
{
    private readonly IAppSettingsRepository _repository;
    private readonly IConfiguration _configuration;

    public AppSettingsReader(IAppSettingsRepository repository, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(configuration);
        _repository = repository;
        _configuration = configuration;
    }

    public async Task<string> GetStringAsync(SettingKey key, string fallback, CancellationToken cancellationToken = default) =>
        await ResolveAsync(key, cancellationToken) ?? fallback;

    public async Task<int> GetIntAsync(SettingKey key, int fallback, CancellationToken cancellationToken = default) =>
        int.TryParse(await ResolveAsync(key, cancellationToken), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;

    public async Task<double> GetDoubleAsync(SettingKey key, double fallback, CancellationToken cancellationToken = default) =>
        double.TryParse(await ResolveAsync(key, cancellationToken), NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;

    public async Task<bool> GetBoolAsync(SettingKey key, bool fallback, CancellationToken cancellationToken = default) =>
        bool.TryParse((await ResolveAsync(key, cancellationToken))?.Trim(), out var value)
            ? value
            : fallback;

    /// <summary>Returns the effective non-blank value, or <see langword="null"/> when the caller's fallback applies.</summary>
    private async Task<string?> ResolveAsync(SettingKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);

        var stored = (await _repository.GetAsync(key, cancellationToken))?.Value;
        if (!string.IsNullOrWhiteSpace(stored))
        {
            return stored;
        }

        if (!key.IsSecret)
        {
            return null;
        }

        var configured = _configuration[key.Value];
        return string.IsNullOrWhiteSpace(configured) ? null : configured;
    }
}
