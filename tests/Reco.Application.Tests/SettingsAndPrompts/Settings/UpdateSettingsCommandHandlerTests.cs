// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #38, Epic #2 FR-2.3):
//   sealed record UpdateSettingsCommand(IReadOnlyDictionary<string, string?> Settings) : ICommand
//   sealed class UpdateSettingsCommandHandler(IAppSettingsRepository, IUnitOfWork,
//                                             IDomainEventDispatcher, IDateTimeProvider)
//     - null dictionary -> ArgumentNullException; empty dictionary -> one save, nothing else.
//     - every key validated (SettingKey.Create) before any write or save.
//     - blank value -> DeleteAsync; otherwise existing.UpdateValue or AppSetting.Create + UpdateValue,
//       then UpsertAsync; values stored verbatim.
//     - exactly one SaveChangesAsync, then DispatchAsync with every raised event (none for deletes);
//       events cleared afterwards.
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Application.Tests.SettingsAndPrompts.Settings;

public class UpdateSettingsCommandHandlerTests
{
    private static readonly DateTimeOffset Earlier = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDomainEventDispatcher _dispatcher = Substitute.For<IDomainEventDispatcher>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<IDomainEvent> _dispatched = [];
    private readonly List<AppSetting> _upserted = [];

    public UpdateSettingsCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _dispatcher
            .DispatchAsync(Arg.Do<IEnumerable<IDomainEvent>>(events => _dispatched.AddRange(events)), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        _repository
            .UpsertAsync(Arg.Do<AppSetting>(_upserted.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private UpdateSettingsCommandHandler CreateHandler() => new(_repository, _unitOfWork, _dispatcher, _clock);

    private static UpdateSettingsCommand Command(params (string Key, string? Value)[] entries) =>
        new(entries.ToDictionary(e => e.Key, e => e.Value));

    [Fact]
    public async Task Handle_WithNullDictionary_ThrowsArgumentNullException()
    {
        var act = () => CreateHandler().Handle(new UpdateSettingsCommand(null!), CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WithEmptyDictionary_SavesOnceAndWritesOrDispatchesNothing()
    {
        await CreateHandler().Handle(Command(), CancellationToken.None);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _repository.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WithBlankKey_ThrowsBeforeAnyWriteOrSave(string blankKey)
    {
        var command = Command((AppSettingKeys.GeminiModel, "gemini-x"), (blankKey, "value"));

        var act = () => CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _repository.ReceivedCalls().Should().BeEmpty();
        _unitOfWork.ReceivedCalls().Should().BeEmpty();
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public async Task Handle_WithBlankValue_DeletesKeyWithoutEvents(string? blankValue)
    {
        using var cts = new CancellationTokenSource();

        await CreateHandler().Handle(Command((AppSettingKeys.GeminiModel, blankValue)), cts.Token);

        await _repository.Received(1).DeleteAsync(SettingKey.Create(AppSettingKeys.GeminiModel), cts.Token);
        await _repository.DidNotReceiveWithAnyArgs().GetAsync(default!, default);
        await _repository.DidNotReceiveWithAnyArgs().UpsertAsync(default!, default);
        await _unitOfWork.Received(1).SaveChangesAsync(cts.Token);
        _dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithExistingKey_UpdatesExistingAggregateAndUpserts()
    {
        using var cts = new CancellationTokenSource();
        var key = SettingKey.Create(AppSettingKeys.GeminiModel);
        var existing = AppSetting.Create(key, "old", Earlier);
        _repository.GetAsync(key, cts.Token).Returns(existing);

        await CreateHandler().Handle(Command((AppSettingKeys.GeminiModel, "gemini-new")), cts.Token);

        _upserted.Should().ContainSingle().Which.Should().BeSameAs(existing);
        existing.Value.Should().Be("gemini-new");
        existing.UpdatedAt.Should().Be(Now);
        await _repository.Received(1).UpsertAsync(existing, cts.Token);
        _dispatched.Should().Equal(new SettingUpdatedEvent(key, "gemini-new", Now));
    }

    [Fact]
    public async Task Handle_WithNewKey_CreatesSettingRaisesEventAndUpserts()
    {
        _repository.GetAsync(Arg.Any<SettingKey>(), Arg.Any<CancellationToken>()).Returns((AppSetting?)null);

        await CreateHandler().Handle(Command(("  NEW_KEY  ", "fresh")), CancellationToken.None);

        var created = _upserted.Should().ContainSingle().Subject;
        created.Key.Value.Should().Be("NEW_KEY");
        created.Value.Should().Be("fresh");
        created.UpdatedAt.Should().Be(Now);
        _dispatched.Should().Equal(new SettingUpdatedEvent(SettingKey.Create("NEW_KEY"), "fresh", Now));
    }

    [Fact]
    public async Task Handle_PreservesMultilineValueByteForByte()
    {
        const string value = "  Artist A\r\nArtist B\n\tArtist C  \n";
        _repository.GetAsync(Arg.Any<SettingKey>(), Arg.Any<CancellationToken>()).Returns((AppSetting?)null);

        await CreateHandler().Handle(Command((AppSettingKeys.AvoidedArtists, value)), CancellationToken.None);

        _upserted.Should().ContainSingle().Which.Value.Should().Be(value);
    }

    [Fact]
    public async Task Handle_WithMixedEntries_SavesOnceThenDispatchesOneEventPerUpsertAndClearsEvents()
    {
        using var cts = new CancellationTokenSource();
        var existingKey = SettingKey.Create(AppSettingKeys.GeminiModel);
        var existing = AppSetting.Create(existingKey, "old", Earlier);
        _repository.GetAsync(existingKey, cts.Token).Returns(existing);
        _repository.GetAsync(SettingKey.Create(AppSettingKeys.OllamaBaseUrl), cts.Token).Returns((AppSetting?)null);

        await CreateHandler().Handle(
            Command(
                (AppSettingKeys.GeminiModel, "gemini-new"),
                (AppSettingKeys.DeezerBaseUrl, " "),
                (AppSettingKeys.OllamaBaseUrl, "http://ollama:11434")),
            cts.Token);

        await _repository.Received(1).DeleteAsync(SettingKey.Create(AppSettingKeys.DeezerBaseUrl), cts.Token);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _dispatcher.Received(1).DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        Received.InOrder(() =>
        {
            _unitOfWork.SaveChangesAsync(cts.Token);
            _dispatcher.DispatchAsync(Arg.Any<IEnumerable<IDomainEvent>>(), cts.Token);
        });
        _dispatched.Should().Equal(
            new SettingUpdatedEvent(existingKey, "gemini-new", Now),
            new SettingUpdatedEvent(SettingKey.Create(AppSettingKeys.OllamaBaseUrl), "http://ollama:11434", Now));
        _upserted.Should().HaveCount(2).And.OnlyContain(s => s.DomainEvents.Count == 0);
    }
}
