using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Api.Services;

/// <summary>
/// Legacy <see cref="IAppSettingsService"/> bridge onto the Phase 3A <see cref="IAppSettingsReader"/>
/// (Epic #2 FR-5.4). Registered as a Singleton, so each call opens its own async scope to resolve the
/// scoped reader (no captive dependency). Precedence rules live in the reader.
/// </summary>
public sealed class AppSettingsService(IServiceScopeFactory scopeFactory) : IAppSettingsService
{
    public Task<string> GetStringAsync(string key, string fallback) =>
        ReadAsync(key, (reader, settingKey) => reader.GetStringAsync(settingKey, fallback));

    public Task<int> GetIntAsync(string key, int fallback) =>
        ReadAsync(key, (reader, settingKey) => reader.GetIntAsync(settingKey, fallback));

    public Task<double> GetDoubleAsync(string key, double fallback) =>
        ReadAsync(key, (reader, settingKey) => reader.GetDoubleAsync(settingKey, fallback));

    // Values are read on every call; there is no cache to invalidate.
    public void Invalidate() { }

    private async Task<T> ReadAsync<T>(string key, Func<IAppSettingsReader, SettingKey, Task<T>> read)
    {
        // Validate before any I/O: a blank key throws DomainException.
        var settingKey = SettingKey.Create(key);

        await using var scope = scopeFactory.CreateAsyncScope();
        var reader = scope.ServiceProvider.GetRequiredService<IAppSettingsReader>();
        return await read(reader, settingKey);
    }
}
