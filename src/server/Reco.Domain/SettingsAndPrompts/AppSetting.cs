using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// A persisted application setting value.
/// </summary>
public sealed class AppSetting : AggregateRoot<SettingKey>
{
    private AppSetting(SettingKey key, string value, DateTimeOffset updatedAt)
        : base(key)
    {
        Value = value;
        UpdatedAt = updatedAt;
    }

    /// <summary>Gets the setting key (same as <see cref="Entity{TId}.Id"/>).</summary>
    public SettingKey Key => Id;

    /// <summary>Gets the verbatim value (may be empty).</summary>
    public string Value { get; private set; }

    /// <summary>Gets when the value was last written.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Creates a setting without raising events.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public static AppSetting Create(SettingKey key, string? value, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(key);
        return new AppSetting(key, RequireValue(value), updatedAt);
    }

    /// <summary>
    /// Replaces the value and raises <see cref="SettingUpdatedEvent"/>.
    /// </summary>
    /// <exception cref="DomainException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public void UpdateValue(string? value, DateTimeOffset updatedAt)
    {
        Value = RequireValue(value);
        UpdatedAt = updatedAt;
        RaiseDomainEvent(new SettingUpdatedEvent(Key, Value, updatedAt));
    }

    private static string RequireValue(string? value) =>
        value ?? throw new DomainException("Setting value must not be null.");
}
