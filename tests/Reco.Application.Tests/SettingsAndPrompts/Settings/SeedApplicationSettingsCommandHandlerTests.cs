// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #38, Epic #2 FR-2.4):
//   sealed record SeedApplicationSettingsCommand(IReadOnlyDictionary<string, string?> EnvironmentOverrides) : ICommand
//   sealed class SeedApplicationSettingsCommandHandler(IAppSettingsRepository, IUnitOfWork)
//     - null overrides -> ArgumentNullException.
//     - SettingDefaults.All + PromptDefaults.All -> WriteDefaultsAsync, then SeedDefaultsAsync.
//     - non-blank overrides -> SeedDefaultsAsync(overrides) (insert-if-missing); blank/null skipped;
//       no call when nothing remains.
//     - exactly one SaveChangesAsync, last.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SettingsAndPrompts.Settings;

public class SeedApplicationSettingsCommandHandlerTests
{
    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly List<IReadOnlyDictionary<SettingKey, string>> _seeded = [];
    private IReadOnlyDictionary<SettingKey, string>? _written;

    public SeedApplicationSettingsCommandHandlerTests()
    {
        _repository
            .WriteDefaultsAsync(Arg.Do<IReadOnlyDictionary<SettingKey, string>>(d => _written = d), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        _repository
            .SeedDefaultsAsync(Arg.Do<IReadOnlyDictionary<SettingKey, string>>(_seeded.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private SeedApplicationSettingsCommandHandler CreateHandler() => new(_repository, _unitOfWork);

    private static Dictionary<SettingKey, string> ExpectedDefaults()
    {
        var expected = new Dictionary<SettingKey, string>();
        foreach (var (key, value) in SettingDefaults.All.Concat(PromptDefaults.All))
        {
            expected[SettingKey.Create(key)] = value;
        }

        return expected;
    }

    [Fact]
    public async Task Handle_WithNullOverrides_ThrowsArgumentNullException()
    {
        var act = () => CreateHandler().Handle(new SeedApplicationSettingsCommand(null!), CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
        _repository.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WritesThenSeedsAllSettingAndPromptDefaults_ThenSavesOnce()
    {
        using var cts = new CancellationTokenSource();

        await CreateHandler().Handle(
            new SeedApplicationSettingsCommand(new Dictionary<string, string?>()), cts.Token);

        var expected = ExpectedDefaults();
        expected.Should().HaveCount(SettingDefaults.All.Count + PromptDefaults.All.Count);
        _written.Should().BeEquivalentTo(expected);
        _seeded.Should().ContainSingle().Which.Should().BeSameAs(_written);
        await _unitOfWork.Received(1).SaveChangesAsync(cts.Token);
        Received.InOrder(() =>
        {
            _repository.WriteDefaultsAsync(Arg.Any<IReadOnlyDictionary<SettingKey, string>>(), cts.Token);
            _repository.SeedDefaultsAsync(Arg.Any<IReadOnlyDictionary<SettingKey, string>>(), cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
        });
    }

    [Fact]
    public async Task Handle_WithOnlyBlankOverrides_SkipsOverrideSeeding()
    {
        var overrides = new Dictionary<string, string?>
        {
            [AppSettingKeys.GeminiApiKey] = null,
            [AppSettingKeys.LastFmApiKey] = "",
            [AppSettingKeys.ClementineDbPath] = "   ",
        };

        await CreateHandler().Handle(new SeedApplicationSettingsCommand(overrides), CancellationToken.None);

        _seeded.Should().ContainSingle();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNonBlankOverrides_SeedsThemInsertIfMissingAfterDefaults()
    {
        using var cts = new CancellationTokenSource();
        var overrides = new Dictionary<string, string?>
        {
            [AppSettingKeys.GeminiApiKey] = "gemini-secret",
            [AppSettingKeys.LastFmApiKey] = null,
            [AppSettingKeys.ClementineDbPath] = @"C:\music\clementine.db",
        };

        await CreateHandler().Handle(new SeedApplicationSettingsCommand(overrides), cts.Token);

        _seeded.Should().HaveCount(2);
        _seeded[1].Should().BeEquivalentTo(new Dictionary<SettingKey, string>
        {
            [SettingKey.Create(AppSettingKeys.GeminiApiKey)] = "gemini-secret",
            [SettingKey.Create(AppSettingKeys.ClementineDbPath)] = @"C:\music\clementine.db",
        });
        await _repository.DidNotReceiveWithAnyArgs().UpsertAsync(default!, default);
        await _unitOfWork.Received(1).SaveChangesAsync(cts.Token);
        Received.InOrder(() =>
        {
            _repository.WriteDefaultsAsync(Arg.Any<IReadOnlyDictionary<SettingKey, string>>(), cts.Token);
            _repository.SeedDefaultsAsync(Arg.Any<IReadOnlyDictionary<SettingKey, string>>(), cts.Token);
            _repository.SeedDefaultsAsync(Arg.Any<IReadOnlyDictionary<SettingKey, string>>(), cts.Token);
            _unitOfWork.SaveChangesAsync(cts.Token);
        });
    }
}
