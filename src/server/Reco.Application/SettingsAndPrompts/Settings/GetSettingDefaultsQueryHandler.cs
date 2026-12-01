using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>Handles <see cref="GetSettingDefaultsQuery"/>.</summary>
public sealed class GetSettingDefaultsQueryHandler(IAppSettingsRepository repository)
    : IRequestHandler<GetSettingDefaultsQuery, IReadOnlyDictionary<string, string>>
{
    public async Task<IReadOnlyDictionary<string, string>> Handle(
        GetSettingDefaultsQuery request,
        CancellationToken cancellationToken)
    {
        var defaults = await repository.GetDefaultsAsync(cancellationToken);

        var result = new Dictionary<string, string>(defaults.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in defaults)
        {
            result[key.Value] = value;
        }

        return result;
    }
}
