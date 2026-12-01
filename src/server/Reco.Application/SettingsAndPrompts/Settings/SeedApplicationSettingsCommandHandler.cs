using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>Handles <see cref="SeedApplicationSettingsCommand"/>.</summary>
public sealed class SeedApplicationSettingsCommandHandler(IAppSettingsRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SeedApplicationSettingsCommand>
{
    /// <exception cref="ArgumentNullException">
    /// <see cref="SeedApplicationSettingsCommand.EnvironmentOverrides"/> is <see langword="null"/>.
    /// </exception>
    public async Task Handle(SeedApplicationSettingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.EnvironmentOverrides, nameof(request.EnvironmentOverrides));

        var defaults = ToSettingKeys(SettingDefaults.All.Concat(PromptDefaults.All));
        var overrides = ToSettingKeys(request.EnvironmentOverrides
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Value))
            .Select(entry => KeyValuePair.Create(entry.Key, entry.Value!)));

        await repository.WriteDefaultsAsync(defaults, cancellationToken);
        await repository.SeedDefaultsAsync(defaults, cancellationToken);

        if (overrides.Count > 0)
        {
            await repository.SeedDefaultsAsync(overrides, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static Dictionary<SettingKey, string> ToSettingKeys(IEnumerable<KeyValuePair<string, string>> entries)
    {
        var result = new Dictionary<SettingKey, string>();
        foreach (var (key, value) in entries)
        {
            result[SettingKey.Create(key)] = value;
        }

        return result;
    }
}
