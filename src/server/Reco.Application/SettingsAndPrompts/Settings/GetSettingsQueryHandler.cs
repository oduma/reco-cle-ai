using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>Handles <see cref="GetSettingsQuery"/>.</summary>
public sealed class GetSettingsQueryHandler(IAppSettingsRepository repository)
    : IRequestHandler<GetSettingsQuery, IReadOnlyList<SettingItem>>
{
    public async Task<IReadOnlyList<SettingItem>> Handle(GetSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await repository.GetAllAsync(cancellationToken);

        return [.. settings.Select(setting => new SettingItem(setting.Key.Value, setting.Value))];
    }
}
