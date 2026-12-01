// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #38, Epic #2 FR-2.2):
//   sealed record GetSettingDefaultsQuery : IQuery<IReadOnlyDictionary<string, string>>
//   sealed class GetSettingDefaultsQueryHandler(IAppSettingsRepository)
//     - flattens GetDefaultsAsync keys to SettingKey.Value; lookup is case-insensitive.
// -----------------------------------------------------------------------------
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SettingsAndPrompts.Settings;

public class GetSettingDefaultsQueryHandlerTests
{
    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();

    private GetSettingDefaultsQueryHandler CreateHandler() => new(_repository);

    [Fact]
    public async Task Handle_FlattensKeysToTheirStringValue_PreservingValues()
    {
        using var cts = new CancellationTokenSource();
        _repository.GetDefaultsAsync(cts.Token).Returns(new Dictionary<SettingKey, string>
        {
            [SettingKey.Create(AppSettingKeys.GeminiModel)] = "gemini-2.5-pro",
            [SettingKey.Create(AppSettingKeys.RecommendationInstruction)] = "line 1\nline 2",
        });

        var result = await CreateHandler().Handle(new GetSettingDefaultsQuery(), cts.Token);

        result.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [AppSettingKeys.GeminiModel] = "gemini-2.5-pro",
            [AppSettingKeys.RecommendationInstruction] = "line 1\nline 2",
        });
    }

    [Fact]
    public async Task Handle_ReturnsCaseInsensitiveDictionary()
    {
        _repository.GetDefaultsAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<SettingKey, string>
        {
            [SettingKey.Create(AppSettingKeys.GeminiModel)] = "gemini-2.5-pro",
        });

        var result = await CreateHandler().Handle(new GetSettingDefaultsQuery(), CancellationToken.None);

        result["gemini_model"].Should().Be("gemini-2.5-pro");
        result.ContainsKey("Gemini_Model").Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithNoDefaults_ReturnsEmptyDictionary()
    {
        _repository.GetDefaultsAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<SettingKey, string>());

        var result = await CreateHandler().Handle(new GetSettingDefaultsQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
