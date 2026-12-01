using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>Handles <see cref="UpdateSettingsCommand"/>.</summary>
public sealed class UpdateSettingsCommandHandler(
    IAppSettingsRepository repository,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<UpdateSettingsCommand>
{
    /// <exception cref="ArgumentNullException"><see cref="UpdateSettingsCommand.Settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">A key is null, empty or whitespace (thrown before any write).</exception>
    public async Task Handle(UpdateSettingsCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.Settings, nameof(request.Settings));

        // Validate every key up front so a bad key leaves the store untouched.
        var entries = request.Settings
            .Select(entry => (Key: SettingKey.Create(entry.Key), entry.Value))
            .ToList();

        var now = clock.UtcNow;
        var upserted = new List<AppSetting>();

        foreach (var (key, value) in entries)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                await repository.DeleteAsync(key, cancellationToken);
                continue;
            }

            var setting = await repository.GetAsync(key, cancellationToken) ?? AppSetting.Create(key, value, now);
            setting.UpdateValue(value, now);
            await repository.UpsertAsync(setting, cancellationToken);
            upserted.Add(setting);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        List<IDomainEvent> events = [.. upserted.SelectMany(setting => setting.DomainEvents)];
        if (events.Count == 0)
        {
            return;
        }

        await dispatcher.DispatchAsync(events, cancellationToken);
        upserted.ForEach(setting => setting.ClearDomainEvents());
    }
}
