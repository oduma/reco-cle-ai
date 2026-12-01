using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SettingsAndPrompts.PromptSets;

/// <summary>Shared builders for the prompt set handler tests.</summary>
internal static class PromptSetTestData
{
    public static readonly DateTimeOffset Earlier = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public static readonly SettingKey ActiveKey = SettingKey.Create(AppSettingKeys.ActivePromptSetName);

    public static PromptSet Set(int id, string name, bool useSession = true, string template = "template") =>
        PromptSet.Create(id, PromptSetName.Create(name), useSession, PromptTemplate.Create(template), Earlier);

    public static AppSetting ActivePointer(string value) => AppSetting.Create(ActiveKey, value, Earlier);
}
