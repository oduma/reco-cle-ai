using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public sealed class AppSetting : AggregateRoot<SettingKey>   // Id == Key
//   {
//       // key null -> ArgumentNullException; value null -> DomainException (empty allowed, stored verbatim).
//       // No event on creation.
//       public static AppSetting Create(SettingKey key, string? value, DateTimeOffset updatedAt);
//       public SettingKey     Key       { get; }
//       public string         Value     { get; }
//       public DateTimeOffset UpdatedAt { get; }
//       // value null -> DomainException (state unchanged, no event). Otherwise sets Value/UpdatedAt and
//       // raises SettingUpdatedEvent(Key, value, updatedAt).
//       public void UpdateValue(string? value, DateTimeOffset updatedAt);
//   }
//
// Event (Reco.Domain.SettingsAndPrompts.Events):
//   public sealed record SettingUpdatedEvent(SettingKey Key, string Value, DateTimeOffset OccurredOn) : IDomainEvent;
public class AppSettingTests
{
    private static readonly SettingKey Key = SettingKey.Create("GEMINI_MODEL");
    private static readonly DateTimeOffset T1 = new(2026, 6, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset T2 = T1.AddHours(1);

    [Fact]
    public void Create_RoundTripsWithoutEvents()
    {
        var setting = AppSetting.Create(Key, "gemini-2.5-pro", T1);

        setting.Id.Should().Be(Key);
        setting.Key.Should().Be(Key);
        setting.Value.Should().Be("gemini-2.5-pro");
        setting.UpdatedAt.Should().Be(T1);
        setting.DomainEvents.Should().BeEmpty();
        setting.Should().BeAssignableTo<AggregateRoot<SettingKey>>();
    }

    [Fact]
    public void Create_EmptyValue_IsAllowed()
    {
        AppSetting.Create(SettingKey.Create("AVOIDED_ARTISTS"), string.Empty, T1).Value.Should().BeEmpty();
    }

    [Fact]
    public void Create_NullKey_ThrowsArgumentNullException()
    {
        Action act = () => AppSetting.Create(null!, "x", T1);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_NullValue_ThrowsDomainException()
    {
        Action act = () => AppSetting.Create(Key, null, T1);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateValue_SetsStateAndRaisesEventWithKeyAndNewValue()
    {
        var setting = AppSetting.Create(Key, "gemini-2.5-pro", T1);

        setting.UpdateValue("gemini-2.5-flash", T2);

        setting.Value.Should().Be("gemini-2.5-flash");
        setting.UpdatedAt.Should().Be(T2);
        setting.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new SettingUpdatedEvent(Key, "gemini-2.5-flash", T2));
    }

    [Fact]
    public void UpdateValue_Null_ThrowsDomainExceptionAndKeepsState()
    {
        var setting = AppSetting.Create(Key, "gemini-2.5-pro", T1);

        Action act = () => setting.UpdateValue(null, T2);

        act.Should().Throw<DomainException>();
        setting.Value.Should().Be("gemini-2.5-pro");
        setting.UpdatedAt.Should().Be(T1);
        setting.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void UpdateValue_EmptyValue_IsAllowed()
    {
        var setting = AppSetting.Create(SettingKey.Create("AVOIDED_ARTISTS"), "Muse", T1);

        setting.UpdateValue(string.Empty, T2);

        setting.Value.Should().BeEmpty();
        setting.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Equality_SameKeyIgnoringCase_AreEqual()
    {
        var a = AppSetting.Create(SettingKey.Create("GEMINI_MODEL"), "a", T1);
        var b = AppSetting.Create(SettingKey.Create("gemini_model"), "b", T2);

        a.Should().Be(b);
    }
}
