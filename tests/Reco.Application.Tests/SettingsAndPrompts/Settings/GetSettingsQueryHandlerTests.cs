// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #38, Epic #2 FR-2.1):
//   sealed record SettingItem(string Key, string Value)
//   sealed record GetSettingsQuery : IQuery<IReadOnlyList<SettingItem>>
//   sealed class GetSettingsQueryHandler(IAppSettingsRepository)
//     - returns every stored key/value from GetAllAsync, unmasked (secrets included), in repo order.
// -----------------------------------------------------------------------------
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SettingsAndPrompts.Settings;

public class GetSettingsQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();

    private GetSettingsQueryHandler CreateHandler() => new(_repository);

    private static AppSetting Setting(string key, string value) =>
        AppSetting.Create(SettingKey.Create(key), value, Now);

    [Fact]
    public async Task Handle_ReturnsEverySettingVerbatim_IncludingSecrets()
    {
        using var cts = new CancellationTokenSource();
        _repository.GetAllAsync(cts.Token).Returns(
        [
            Setting(AppSettingKeys.GeminiApiKey, "gemini-secret"),
            Setting(AppSettingKeys.DeezerBaseUrl, "https://api.deezer.com/search/album"),
            Setting(AppSettingKeys.AvoidedArtists, "  Artist A\r\nArtist B\n"),
        ]);

        var result = await CreateHandler().Handle(new GetSettingsQuery(), cts.Token);

        result.Should().Equal(
            new SettingItem(AppSettingKeys.GeminiApiKey, "gemini-secret"),
            new SettingItem(AppSettingKeys.DeezerBaseUrl, "https://api.deezer.com/search/album"),
            new SettingItem(AppSettingKeys.AvoidedArtists, "  Artist A\r\nArtist B\n"));
    }

    [Fact]
    public async Task Handle_WithEmptyRepository_ReturnsEmptyList()
    {
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns([]);

        var result = await CreateHandler().Handle(new GetSettingsQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
