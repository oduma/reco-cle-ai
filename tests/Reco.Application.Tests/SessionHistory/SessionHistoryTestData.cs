using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SessionHistory;

/// <summary>Shared builders for the SessionHistory handler tests.</summary>
internal static class SessionHistoryTestData
{
    public static readonly DateTimeOffset Earlier = new(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static readonly SettingKey ActiveKey = SettingKey.Create(AppSettingKeys.ActivePromptSetName);

    /// <summary>Stores <paramref name="value"/> as the active prompt set pointer (<see langword="null"/> = absent).</summary>
    public static void GivenActiveName(this IAppSettingsRepository settings, string? value) =>
        settings.GetAsync(ActiveKey, Arg.Any<CancellationToken>())
            .Returns(value is null ? null : AppSetting.Create(ActiveKey, value, Earlier));

    public static PromptSet Set(string name, bool useSession) =>
        PromptSet.Create(1, PromptSetName.Create(name), useSession, PromptTemplate.Create("template"), Earlier);
}
