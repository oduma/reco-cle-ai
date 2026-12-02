// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #50, Epic #3 FR-3.1 / FR-3.2, AC-4):
//
//   internal sealed class EfSessionHistoryRepository(AppDbContext dbContext, IDateTimeProvider clock)
//       : ISessionHistoryRepository
//
//   * EF Core LINQ only over session_events / session_state; stored formats unchanged from the legacy
//     ADO.NET SessionHistoryRepository: "O" UTC timestamps, is_active 0/1, camelCase {title, artist, album}
//     JSON for 'track-suggestions', 'active_reply_id:<name>' state key.
//   * AddEventAsync flushes and returns the generated id; every other mutation is only staged and is
//     committed by IUnitOfWork (here: AppDbContext.SaveChangesAsync).
//   * Bulk mutations respect entities already staged in the same context; a staged (unsaved) event that is
//     deactivated is simply not inserted.
//   * Reads skip malformed legacy rows (unknown type, unparsable timestamp, blank required fields, corrupt
//     JSON) and never throw. Unknown / blank moods map to null.
//   * Every query except GetSuggestionsAsync (keyed by the globally unique reply id) is scoped to its
//     prompt_set_name.
//
// Runs against a temp SQLite file migrated with the real migrations. Legacy rows are written with the
// exact INSERT statements of the legacy repository.
// ─────────────────────────────────────────────────────────────────────────────

using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;
using Reco.Infrastructure.SessionHistory;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SessionHistory;

public sealed class EfSessionHistoryRepositoryTests : SqliteTestDatabase
{
    private const string Default = "Default";
    private const string Other = "Focus";
    private const string UserChat = "user-chat";
    private const string AiReply = "ai-reply";
    private const string TrackAdded = "track-added";
    private const string TrackYouTube = "track-youtube";
    private const string TrackSuggestions = "track-suggestions";

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
    private const string NowText = "2026-12-01T10:30:00.0000000Z";

    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public EfSessionHistoryRepositoryTests()
    {
        _clock.UtcNow.Returns(Now);
    }

    private EfSessionHistoryRepository CreateRepository(AppDbContext db) => new(db, _clock);

    private sealed record Row(
        string EventType,
        string Timestamp = NowText,
        string? Content = "text",
        string PromptSetName = Default,
        int IsActive = 1,
        int? Block = null,
        string? Mood = null,
        string? Artist = null,
        string? Album = null,
        string? Title = null,
        double? Duration = null,
        string UserLabel = "me",
        string? ChatMode = null);

    /// <summary>Inserts a raw row with every column explicit (so is_active = 0 is honoured).</summary>
    private async Task<int> InsertAsync(Row row)
    {
        await using var connection = new SqliteConnection($"Data Source={DbPath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO session_events
                (event_type, timestamp, user_label, content, artist, album, title,
                 duration_seconds, is_active, conversation_block, mood, prompt_set_name, chat_mode)
            VALUES ($type, $ts, $user, $content, $artist, $album, $title, $dur, $active, $block, $mood, $ps, $mode);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$type", row.EventType);
        command.Parameters.AddWithValue("$ts", row.Timestamp);
        command.Parameters.AddWithValue("$user", row.UserLabel);
        command.Parameters.AddWithValue("$content", (object?)row.Content ?? DBNull.Value);
        command.Parameters.AddWithValue("$artist", (object?)row.Artist ?? DBNull.Value);
        command.Parameters.AddWithValue("$album", (object?)row.Album ?? DBNull.Value);
        command.Parameters.AddWithValue("$title", (object?)row.Title ?? DBNull.Value);
        command.Parameters.AddWithValue("$dur", (object?)row.Duration ?? DBNull.Value);
        command.Parameters.AddWithValue("$active", row.IsActive);
        command.Parameters.AddWithValue("$block", (object?)row.Block ?? DBNull.Value);
        command.Parameters.AddWithValue("$mood", (object?)row.Mood ?? DBNull.Value);
        command.Parameters.AddWithValue("$ps", row.PromptSetName);
        command.Parameters.AddWithValue("$mode", (object?)row.ChatMode ?? DBNull.Value);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private Task<List<SessionEventEntity>> ReadRowsAsync() =>
        WithContextAsync(db => db.SessionEvents.AsNoTracking().OrderBy(e => e.Id).ToListAsync());

    private Task<SessionEventEntity> ReadRowAsync(int id) =>
        WithContextAsync(db => db.SessionEvents.AsNoTracking().SingleAsync(e => e.Id == id));

    private Task<List<SessionStateEntity>> ReadStateAsync() =>
        WithContextAsync(db => db.SessionState.AsNoTracking().OrderBy(s => s.Key).ToListAsync());

    private Task SetStateAsync(string key, string? value) =>
        ArrangeAsync(db => db.SessionState.Add(new SessionStateEntity { Key = key, Value = value }));

    private static string LegacySuggestionsJson(params (string? Title, string? Artist, string? Album)[] tracks) =>
        JsonSerializer.Serialize(
            tracks.Select(t => new LegacyRawTrack(t.Title, t.Artist, t.Album)).ToList(),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    /// <summary>Same shape as the legacy <c>Reco.Api.Models.RawTrack</c> (title, artist, album).</summary>
    private sealed record LegacyRawTrack(string? Title, string? Artist, string? Album);

    // ── constructor ─────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_RejectsNullDependencies()
    {
        using var db = CreateContext();

        ((Action)(() => _ = new EfSessionHistoryRepository(null!, _clock))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new EfSessionHistoryRepository(db, null!))).Should().Throw<ArgumentNullException>();
    }

    // ── AddEventAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task AddEventAsync_PersistsAUserChatInTheLegacyFormat_AndReturnsTheGeneratedId()
    {
        var timestamp = new DateTimeOffset(2026, 12, 1, 12, 30, 0, TimeSpan.FromHours(2));
        await using var db = CreateContext();

        var id = await CreateRepository(db).AddEventAsync(
            SessionEvent.CreateUserChat(0, timestamp, Default, "find me jazz", Mood.Poetic));

        id.Should().BePositive();
        var row = await ReadRowAsync(id);
        row.EventType.Should().Be(UserChat);
        row.Timestamp.Should().Be(NowText);
        row.UserLabel.Should().Be("me");
        row.Content.Should().Be("find me jazz");
        row.Mood.Should().Be("poetic");
        row.PromptSetName.Should().Be(Default);
        row.IsActive.Should().Be(1);
        row.ConversationBlock.Should().BeNull();
        row.Artist.Should().BeNull();
        row.Album.Should().BeNull();
        row.Title.Should().BeNull();
        row.DurationSeconds.Should().BeNull();
    }

    [Fact]
    public async Task AddEventAsync_ReturnsIncreasingIds_AndStoresAnAiReplyWithoutMood()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var first = await repository.AddEventAsync(SessionEvent.CreateUserChat(0, Now, Default, "prompt"));
        var second = await repository.AddEventAsync(SessionEvent.CreateAiReply(0, Now, Other, "reply", "bot"));

        second.Should().BeGreaterThan(first);
        var row = await ReadRowAsync(second);
        row.EventType.Should().Be(AiReply);
        row.Content.Should().Be("reply");
        row.Mood.Should().BeNull();
        row.UserLabel.Should().Be("bot");
        row.PromptSetName.Should().Be(Other);
        (await ReadRowAsync(first)).Mood.Should().BeNull();
    }

    [Fact]
    public async Task AddEventAsync_StoresTrackInteractionColumns()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var added = await repository.AddEventAsync(SessionEvent.CreateTrackInteraction(
            0, SessionEventType.TrackAdded, Now, Default, TrackIdentity.Create("Song", "Band", "Record"), 187.5));
        var youTube = await repository.AddEventAsync(SessionEvent.CreateTrackInteraction(
            0, SessionEventType.TrackYouTube, Now, Default, TrackIdentity.Create("Other", "Artist"), null));

        var addedRow = await ReadRowAsync(added);
        addedRow.EventType.Should().Be(TrackAdded);
        addedRow.Title.Should().Be("Song");
        addedRow.Artist.Should().Be("Band");
        addedRow.Album.Should().Be("Record");
        addedRow.DurationSeconds.Should().Be(187.5);
        addedRow.Content.Should().BeNull();

        var youTubeRow = await ReadRowAsync(youTube);
        youTubeRow.EventType.Should().Be(TrackYouTube);
        youTubeRow.Album.Should().BeNull();
        youTubeRow.DurationSeconds.Should().BeNull();
    }

    [Fact]
    public async Task AddEventAsync_RejectsNull()
    {
        await using var db = CreateContext();

        var act = () => CreateRepository(db).AddEventAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    // ── AddSuggestionsAsync / GetSuggestionsAsync ───────────────────────────

    [Fact]
    public async Task AddSuggestionsAsync_StagesALegacyFormatRow_CommittedOnlyBySaveChanges()
    {
        var replyId = await InsertAsync(new Row(AiReply));
        await using var db = CreateContext();

        await CreateRepository(db).AddSuggestionsAsync(replyId, Other,
        [
            TrackIdentity.Create("Blue in Green", "Miles Davis", "Kind of Blue"),
            TrackIdentity.Create("Café", "Zoë"),
        ]);

        (await ReadRowsAsync()).Should().ContainSingle("nothing is flushed before the unit of work commits");
        await db.SaveChangesAsync();

        var row = (await ReadRowsAsync()).Should().HaveCount(2).And.Subject.Last();
        row.EventType.Should().Be(TrackSuggestions);
        row.Timestamp.Should().Be(NowText);
        row.UserLabel.Should().Be("me");
        row.ConversationBlock.Should().Be(replyId);
        row.PromptSetName.Should().Be(Other);
        row.IsActive.Should().Be(1);
        row.Mood.Should().BeNull();
        row.Content.Should().Be(LegacySuggestionsJson(
            ("Blue in Green", "Miles Davis", "Kind of Blue"),
            ("Café", "Zoë", null)));
        row.Content.Should().StartWith("""[{"title":"Blue in Green","artist":"Miles Davis","album":"Kind of Blue"}""");
    }

    [Fact]
    public async Task Suggestions_RoundTrip()
    {
        var replyId = await InsertAsync(new Row(AiReply));
        IReadOnlyList<TrackIdentity> tracks =
        [
            TrackIdentity.Create("Blue in Green", "Miles Davis", "Kind of Blue"),
            TrackIdentity.Create("So What", "Miles Davis"),
        ];
        await using (var db = CreateContext())
        {
            await CreateRepository(db).AddSuggestionsAsync(replyId, Default, tracks);
            await db.SaveChangesAsync();
        }

        await using var read = CreateContext();
        var stored = await CreateRepository(read).GetSuggestionsAsync(replyId);

        stored.Should().Equal(tracks);
    }

    [Fact]
    public async Task Suggestions_EmptyList_IsStoredAsAnEmptyArray_AndReadBackEmpty()
    {
        var replyId = await InsertAsync(new Row(AiReply));
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.AddSuggestionsAsync(replyId, Default, []);
        await db.SaveChangesAsync();

        (await ReadRowsAsync()).Last().Content.Should().Be("[]");
        (await repository.GetSuggestionsAsync(replyId)).Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task AddSuggestionsAsync_ValidatesItsArguments()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.Invoking(r => r.AddSuggestionsAsync(1, Default, null!))
            .Should().ThrowAsync<ArgumentNullException>();
        await repository.Invoking(r => r.AddSuggestionsAsync(0, Default, []))
            .Should().ThrowAsync<DomainException>();
        await repository.Invoking(r => r.AddSuggestionsAsync(1, " ", []))
            .Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task GetSuggestionsAsync_ReturnsNull_WhenNoActiveRowExistsForTheReply()
    {
        var replyId = await InsertAsync(new Row(AiReply));
        await InsertAsync(new Row(TrackSuggestions, Content: LegacySuggestionsJson(("T", "A", null)), Block: replyId, IsActive: 0));
        await InsertAsync(new Row(TrackSuggestions, Content: LegacySuggestionsJson(("T", "A", null)), Block: replyId + 100));
        await InsertAsync(new Row(UserChat, Content: LegacySuggestionsJson(("T", "A", null)), Block: replyId));
        await using var db = CreateContext();

        (await CreateRepository(db).GetSuggestionsAsync(replyId)).Should().BeNull();
        (await CreateRepository(db).GetSuggestionsAsync(999)).Should().BeNull();
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("[{\"title\":\"T\",\"artist\":\"A\"")]
    [InlineData("""{"title":"T","artist":"A"}""")]
    [InlineData("null")]
    [InlineData("""[{"title":42,"artist":"A"}]""")]
    public async Task GetSuggestionsAsync_ReturnsNull_ForCorruptJson(string content)
    {
        await InsertAsync(new Row(TrackSuggestions, Content: content, Block: 7));
        await using var db = CreateContext();

        (await CreateRepository(db).GetSuggestionsAsync(7)).Should().BeNull();
    }

    [Fact]
    public async Task GetSuggestionsAsync_DropsBlankItems_AndNormalizesBlankAlbums()
    {
        const string content = """
            [
              {"title":"","artist":"A"},
              {"title":"T1","artist":"  "},
              null,
              {"title":"T2"},
              {"artist":"A3"},
              {"title":" T4 ","artist":" A4 ","album":"  "},
              {"title":"T5","artist":"A5","album":"Al5","extra":true}
            ]
            """;
        await InsertAsync(new Row(TrackSuggestions, Content: content, Block: 7));
        await using var db = CreateContext();

        var tracks = await CreateRepository(db).GetSuggestionsAsync(7);

        tracks.Should().Equal(TrackIdentity.Create("T4", "A4"), TrackIdentity.Create("T5", "A5", "Al5"));
    }

    [Fact]
    public async Task GetSuggestionsAsync_UsesTheFirstActiveRowOfTheReply_AndAcceptsAnyPropertyCase()
    {
        await InsertAsync(new Row(TrackSuggestions, Content: """[{"Title":"First","ARTIST":"A"}]""", Block: 7, PromptSetName: Other));
        await InsertAsync(new Row(TrackSuggestions, Content: LegacySuggestionsJson(("Second", "A", null)), Block: 7));
        await using var db = CreateContext();

        var tracks = await CreateRepository(db).GetSuggestionsAsync(7);

        tracks.Should().Equal(TrackIdentity.Create("First", "A"));
    }

    // ── AssignOpenEventsToBlockAsync ────────────────────────────────────────

    [Fact]
    public async Task AssignOpenEventsToBlockAsync_AssignsOnlyActiveUnassignedEventsOfTheSameSet()
    {
        var open1 = await InsertAsync(new Row(UserChat));
        var open2 = await InsertAsync(new Row(TrackAdded, Content: null, Artist: "A", Title: "T"));
        var assigned = await InsertAsync(new Row(UserChat, Block: 3));
        var inactive = await InsertAsync(new Row(UserChat, IsActive: 0));
        var otherSet = await InsertAsync(new Row(UserChat, PromptSetName: Other));
        var reply = await InsertAsync(new Row(AiReply));
        await using var db = CreateContext();

        await CreateRepository(db).AssignOpenEventsToBlockAsync(reply, Default);

        (await ReadRowsAsync()).Should().OnlyContain(r => r.ConversationBlock == null || r.Id == assigned,
            "the assignment is only staged");
        await db.SaveChangesAsync();

        var rows = (await ReadRowsAsync()).ToDictionary(r => r.Id, r => r.ConversationBlock);
        rows[open1].Should().Be(reply);
        rows[open2].Should().Be(reply);
        rows[reply].Should().Be(reply);
        rows[assigned].Should().Be(3);
        rows[inactive].Should().BeNull();
        rows[otherSet].Should().BeNull();
    }

    [Fact]
    public async Task AssignOpenEventsToBlockAsync_RespectsEntitiesStagedInTheSameContext()
    {
        var deactivatedInMemory = await InsertAsync(new Row(UserChat));
        await using var db = CreateContext();
        var repository = CreateRepository(db);
        await repository.DeactivateAllAsync(Default);
        var staged = new SessionEventEntity { EventType = UserChat, Timestamp = NowText, Content = "staged", PromptSetName = Default };
        db.SessionEvents.Add(staged);

        await repository.AssignOpenEventsToBlockAsync(42, Default);
        await db.SaveChangesAsync();

        var rows = (await ReadRowsAsync()).ToDictionary(r => r.Id);
        rows[deactivatedInMemory].ConversationBlock.Should().BeNull();
        rows[deactivatedInMemory].IsActive.Should().Be(0);
        rows[staged.Id].ConversationBlock.Should().Be(42);
    }

    // ── GetActiveEventsAsync ────────────────────────────────────────────────

    [Fact]
    public async Task GetActiveEventsAsync_ReturnsActiveEventsOfTheSet_OrderedByTimestampThenId()
    {
        var late = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T11:00:00.0000000Z", Content: "late"));
        var tieB = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T10:00:00.0000000Z", Content: "tie-1"));
        var tieA = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T10:00:00.0000000Z", Content: "tie-2"));
        var early = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T09:00:00.0000000Z", Content: "early"));
        await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T08:00:00.0000000Z", IsActive: 0));
        await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T08:00:00.0000000Z", PromptSetName: Other));
        await using var db = CreateContext();

        var events = await CreateRepository(db).GetActiveEventsAsync(Default);

        events.Select(e => e.Id).Should().Equal(early, tieB, tieA, late);
        events.Should().OnlyContain(e => e.IsActive && e.PromptSetName == Default);
        db.ChangeTracker.Entries().Should().BeEmpty("reads are not tracked");
    }

    [Fact]
    public async Task GetActiveEventsAsync_RehydratesEveryEventType()
    {
        var chat = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T09:00:00.0000000Z", Content: "prompt",
            Mood: "Poetic", Block: 5, UserLabel: "alice"));
        var added = await InsertAsync(new Row(TrackAdded, Timestamp: "2026-12-01T09:01:00.0000000Z", Content: null,
            Artist: "Band", Album: "Record", Title: "Song", Duration: 200.5, Block: 5));
        var youTube = await InsertAsync(new Row(TrackYouTube, Timestamp: "2026-12-01T09:02:00.0000000Z", Content: null,
            Artist: "Band", Title: "Other", UserLabel: " "));
        var reply = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T09:03:00.0000000Z", Content: "reply", Block: 5));
        var suggestions = await InsertAsync(new Row(TrackSuggestions, Timestamp: "2026-12-01T09:04:00.0000000Z",
            Content: "[]", Block: reply));
        await using var db = CreateContext();

        var events = (await CreateRepository(db).GetActiveEventsAsync(Default)).ToDictionary(e => e.Id);

        events.Keys.Should().Equal(chat, added, youTube, reply, suggestions);

        var chatEvent = events[chat];
        chatEvent.EventType.Should().Be(SessionEventType.UserChat);
        chatEvent.Timestamp.Should().Be(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        chatEvent.Content.Should().Be("prompt");
        chatEvent.Mood.Should().Be(Mood.Poetic);
        chatEvent.UserLabel.Should().Be("alice");
        chatEvent.ConversationBlock.Should().Be(5);
        chatEvent.IsActive.Should().BeTrue();
        chatEvent.PromptSetName.Should().Be(Default);

        var addedEvent = events[added];
        addedEvent.EventType.Should().Be(SessionEventType.TrackAdded);
        addedEvent.Track.Should().Be(TrackIdentity.Create("Song", "Band", "Record"));
        addedEvent.DurationSeconds.Should().Be(200.5);
        addedEvent.Content.Should().BeNull();
        addedEvent.ConversationBlock.Should().Be(5);

        var youTubeEvent = events[youTube];
        youTubeEvent.EventType.Should().Be(SessionEventType.TrackYouTube);
        youTubeEvent.Track.Should().Be(TrackIdentity.Create("Other", "Band"));
        youTubeEvent.DurationSeconds.Should().BeNull();
        youTubeEvent.ConversationBlock.Should().BeNull();
        youTubeEvent.UserLabel.Should().Be(SessionEvent.DefaultUserLabel);

        events[reply].EventType.Should().Be(SessionEventType.AiReply);
        events[reply].Content.Should().Be("reply");
        events[reply].Mood.Should().BeNull();

        events[suggestions].EventType.Should().Be(SessionEventType.TrackSuggestions);
        events[suggestions].ConversationBlock.Should().Be(reply);
        events[suggestions].Content.Should().Be("[]");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("grumpy", null)]
    [InlineData("poetic", "poetic")]
    [InlineData("NOIR", "noir")]
    [InlineData("normal", "normal")]
    public async Task GetActiveEventsAsync_MapsStoredMoods(string? stored, string? expected)
    {
        await InsertAsync(new Row(UserChat, Mood: stored));
        await using var db = CreateContext();

        var mood = (await CreateRepository(db).GetActiveEventsAsync(Default)).Single().Mood;

        mood?.Name.Should().Be(expected);
        (mood is null).Should().Be(expected is null);
    }

    [Fact]
    public async Task GetActiveEventsAsync_SkipsMalformedLegacyRows_WithoutThrowing()
    {
        await InsertAsync(new Row("bogus-type"));
        await InsertAsync(new Row(UserChat, Timestamp: "not-a-date"));
        await InsertAsync(new Row(UserChat, Content: "   "));
        await InsertAsync(new Row(AiReply, Content: null));
        await InsertAsync(new Row(TrackAdded, Content: null, Artist: " ", Title: "T"));
        await InsertAsync(new Row(TrackYouTube, Content: null, Artist: "A", Title: null));
        await InsertAsync(new Row(TrackAdded, Content: null, Artist: "A", Title: "T", Duration: -1));
        await InsertAsync(new Row(TrackSuggestions, Content: "[]", Block: null));
        await InsertAsync(new Row(TrackSuggestions, Content: "", Block: 4));
        await InsertAsync(new Row(UserChat, PromptSetName: " ", Content: "blank set name"));
        var valid = await InsertAsync(new Row(UserChat, Content: "valid", Block: 0));
        var upperCaseType = await InsertAsync(new Row("AI-REPLY", Content: "shouted", Block: -3));
        await using var db = CreateContext();

        var events = await CreateRepository(db).GetActiveEventsAsync(Default);
        var blankSet = await CreateRepository(db).GetActiveEventsAsync(" ");

        events.Select(e => e.Id).Should().Equal(valid, upperCaseType);
        events.Should().OnlyContain(e => e.ConversationBlock == null, "non-positive legacy blocks are ignored");
        events[1].EventType.Should().Be(SessionEventType.AiReply);
        blankSet.Should().BeEmpty();
    }

    [Fact]
    public async Task GetActiveEventsAsync_ReturnsEmpty_ForASetWithoutHistory()
    {
        await using var db = CreateContext();

        (await CreateRepository(db).GetActiveEventsAsync(Default)).Should().BeEmpty();
    }

    // ── GetSnapshotAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task GetSnapshotAsync_ReturnsActiveTurnsInOrder_WithSuggestionFlagsAndMoods()
    {
        var reply1 = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T09:01:00.0000000Z", Content: "reply 1"));
        var chat1 = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T09:00:00.0000000Z", Content: "prompt 1", Mood: "noir"));
        var chat2 = await InsertAsync(new Row(UserChat, Timestamp: "2026-12-01T09:02:00.0000000Z", Content: "prompt 2", Mood: "weird"));
        var reply2 = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T09:03:00.0000000Z", Content: "reply 2"));
        await InsertAsync(new Row(TrackSuggestions, Timestamp: "2026-12-01T09:01:30.0000000Z", Content: "[]", Block: reply1));
        await InsertAsync(new Row(TrackSuggestions, Timestamp: "2026-12-01T09:03:30.0000000Z", Content: "[]", Block: reply2, IsActive: 0));
        await InsertAsync(new Row(TrackSuggestions, Content: "[]", Block: chat2));
        await InsertAsync(new Row(TrackAdded, Content: null, Artist: "A", Title: "T"));
        await InsertAsync(new Row(UserChat, Content: "evicted", IsActive: 0));
        await InsertAsync(new Row(UserChat, Content: "other set", PromptSetName: Other));
        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.Turns.Select(t => t.EventId).Should().Equal(chat1, reply1, chat2, reply2);
        var turns = snapshot.Turns.ToDictionary(t => t.EventId);
        turns[chat1].EventType.Should().Be(SessionEventType.UserChat);
        turns[chat1].Text.Should().Be("prompt 1");
        turns[chat1].Mood.Should().Be(Mood.Noir);
        turns[chat1].HasSuggestions.Should().BeFalse();
        turns[chat1].Timestamp.Should().Be(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        turns[reply1].EventType.Should().Be(SessionEventType.AiReply);
        turns[reply1].Text.Should().Be("reply 1");
        turns[reply1].HasSuggestions.Should().BeTrue();
        turns[reply1].Mood.Should().BeNull();
        turns[chat2].Mood.Should().BeNull("unknown moods map to null");
        turns[chat2].HasSuggestions.Should().BeTrue("the legacy EXISTS check keys on the event id only");
        turns[reply2].HasSuggestions.Should().BeFalse("its suggestions were evicted");
        snapshot.ActiveReplyId.Should().Be(reply2);
    }

    [Fact]
    public async Task GetSnapshotAsync_SkipsMalformedTurns()
    {
        await InsertAsync(new Row(UserChat, Content: null));
        await InsertAsync(new Row(AiReply, Content: "  "));
        await InsertAsync(new Row(UserChat, Timestamp: "garbage"));
        await InsertAsync(new Row("USER-CHAT", Content: "legacy filter is exact"));
        var valid = await InsertAsync(new Row(UserChat, Content: "ok"));
        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.Turns.Select(t => t.EventId).Should().Equal(valid);
    }

    [Fact]
    public async Task GetSnapshotAsync_UsesTheStoredActiveReply_WhenItIsAnActiveReplyOfTheSet()
    {
        var older = await InsertAsync(new Row(AiReply));
        await InsertAsync(new Row(AiReply));
        await SetStateAsync($"active_reply_id:{Default}", older.ToString());
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(older);
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("other-set")]
    [InlineData("user-chat")]
    [InlineData("missing")]
    [InlineData("not-a-number")]
    [InlineData("null-value")]
    [InlineData("no-row")]
    public async Task GetSnapshotAsync_FallsBackToTheNewestActiveReply_WhenTheStoredOneIsStale(string staleness)
    {
        var inactive = await InsertAsync(new Row(AiReply, IsActive: 0));
        var otherSet = await InsertAsync(new Row(AiReply, PromptSetName: Other));
        var chat = await InsertAsync(new Row(UserChat));
        await InsertAsync(new Row(AiReply));
        var newest = await InsertAsync(new Row(AiReply));
        var key = $"active_reply_id:{Default}";
        switch (staleness)
        {
            case "inactive": await SetStateAsync(key, inactive.ToString()); break;
            case "other-set": await SetStateAsync(key, otherSet.ToString()); break;
            case "user-chat": await SetStateAsync(key, chat.ToString()); break;
            case "missing": await SetStateAsync(key, "9999"); break;
            case "not-a-number": await SetStateAsync(key, "abc"); break;
            case "null-value": await SetStateAsync(key, null); break;
        }
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(newest);
    }

    [Fact]
    public async Task GetSnapshotAsync_HasNoActiveReply_WhenTheSetHasNoActiveReplies()
    {
        var evicted = await InsertAsync(new Row(AiReply, IsActive: 0));
        await InsertAsync(new Row(AiReply, PromptSetName: Other));
        await InsertAsync(new Row(UserChat));
        await SetStateAsync($"active_reply_id:{Default}", evicted.ToString());
        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.ActiveReplyId.Should().BeNull();
        snapshot.Turns.Should().ContainSingle();
    }

    [Fact]
    public async Task GetSnapshotAsync_IsEmpty_ForASetWithoutHistory()
    {
        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.Turns.Should().BeEmpty();
        snapshot.ActiveReplyId.Should().BeNull();
    }

    // ── GetSessionAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetSessionAsync_ReturnsAnEmptySession_ForASetWithoutHistory()
    {
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.PromptSetName.Should().Be(Default);
        session.ActiveReplyId.Should().BeNull();
        session.ActiveBlockIds.Should().BeEmpty();
        session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSessionAsync_RestoresActiveBlocksOldestFirst_AndTheValidatedActiveReply()
    {
        await InsertAsync(new Row(AiReply, IsActive: 0));
        var first = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T11:00:00.0000000Z"));
        await InsertAsync(new Row(UserChat));
        await InsertAsync(new Row(AiReply, PromptSetName: Other));
        var second = await InsertAsync(new Row(AiReply, Timestamp: "2026-12-01T09:00:00.0000000Z"));
        await SetStateAsync($"active_reply_id:{Default}", first.ToString());
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.ActiveBlockIds.Should().Equal(first, second);
        session.ActiveReplyId.Should().Be(first);
        session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetSessionAsync_FallsBackToTheNewestActiveReply_WhenTheStoredOneIsStale()
    {
        var evicted = await InsertAsync(new Row(AiReply, IsActive: 0));
        var first = await InsertAsync(new Row(AiReply));
        var second = await InsertAsync(new Row(AiReply));
        await SetStateAsync($"active_reply_id:{Default}", evicted.ToString());
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.ActiveBlockIds.Should().Equal(first, second);
        session.ActiveReplyId.Should().Be(second);
    }

    // ── SaveActiveReplyAsync ────────────────────────────────────────────────

    [Fact]
    public async Task SaveActiveReplyAsync_InsertsTheStateRow_OnCommit()
    {
        await using var db = CreateContext();

        await CreateRepository(db).SaveActiveReplyAsync(ListeningSession.Restore(Default, 7, [7]));

        (await ReadStateAsync()).Should().BeEmpty("the upsert is only staged");
        await db.SaveChangesAsync();
        var state = (await ReadStateAsync()).Should().ContainSingle().Which;
        state.Key.Should().Be("active_reply_id:Default");
        state.Value.Should().Be("7");
    }

    [Fact]
    public async Task SaveActiveReplyAsync_UpdatesAnExistingRow()
    {
        await SetStateAsync("active_reply_id:Default", "3");
        await SetStateAsync("active_reply_id:Focus", "4");
        await using var db = CreateContext();

        await CreateRepository(db).SaveActiveReplyAsync(ListeningSession.Restore(Default, 9, [3, 9]));
        await db.SaveChangesAsync();

        (await ReadStateAsync()).Select(s => (s.Key, s.Value))
            .Should().Equal(("active_reply_id:Default", "9"), ("active_reply_id:Focus", "4"));
    }

    [Fact]
    public async Task SaveActiveReplyAsync_DeletesTheRow_WhenThereIsNoActiveReply()
    {
        await SetStateAsync("active_reply_id:Default", "3");
        await SetStateAsync("active_reply_id:Focus", "4");
        await using var db = CreateContext();

        await CreateRepository(db).SaveActiveReplyAsync(ListeningSession.Create(Default));
        await db.SaveChangesAsync();

        (await ReadStateAsync()).Select(s => s.Key).Should().Equal("active_reply_id:Focus");
    }

    [Fact]
    public async Task SaveActiveReplyAsync_DeletingAMissingRow_IsANoOp()
    {
        await SetStateAsync("active_reply_id:Focus", "4");
        await using var db = CreateContext();

        await CreateRepository(db).SaveActiveReplyAsync(ListeningSession.Create(Default));

        db.ChangeTracker.HasChanges().Should().BeFalse();
        await db.SaveChangesAsync();
        (await ReadStateAsync()).Select(s => s.Key).Should().Equal("active_reply_id:Focus");
    }

    [Fact]
    public async Task SaveActiveReplyAsync_SavingTwiceInOneUnitOfWork_KeepsTheLastValue()
    {
        await SetStateAsync("active_reply_id:Default", "3");
        await using (var db = CreateContext())
        {
            var repository = CreateRepository(db);
            await repository.SaveActiveReplyAsync(ListeningSession.Create(Default));
            await repository.SaveActiveReplyAsync(ListeningSession.Restore(Default, 5, [5]));
            await db.SaveChangesAsync();
        }

        (await ReadStateAsync()).Should().ContainSingle().Which.Value.Should().Be("5");

        await using (var db = CreateContext())
        {
            var repository = CreateRepository(db);
            await repository.SaveActiveReplyAsync(ListeningSession.Restore(Other, 8, [8]));
            await repository.SaveActiveReplyAsync(ListeningSession.Create(Other));
            await db.SaveChangesAsync();
        }

        (await ReadStateAsync()).Select(s => s.Key).Should().Equal("active_reply_id:Default");
    }

    [Fact]
    public async Task SaveActiveReplyAsync_RejectsNull()
    {
        await using var db = CreateContext();

        await CreateRepository(db).Invoking(r => r.SaveActiveReplyAsync(null!))
            .Should().ThrowAsync<ArgumentNullException>();
    }

    // ── DeactivateBlocksAsync ───────────────────────────────────────────────

    [Fact]
    public async Task DeactivateBlocksAsync_WithNoBlocks_IsANoOp()
    {
        await InsertAsync(new Row(UserChat, Block: 1));
        await using var db = CreateContext();

        await CreateRepository(db).DeactivateBlocksAsync(Default, []);

        db.ChangeTracker.Entries().Should().BeEmpty();
        (await ReadRowsAsync()).Should().OnlyContain(r => r.IsActive == 1);
    }

    [Fact]
    public async Task DeactivateBlocksAsync_DeactivatesOnlyTheListedBlocksOfTheSet_OnCommit()
    {
        var reply1 = await InsertAsync(new Row(AiReply));
        var reply2 = await InsertAsync(new Row(AiReply));
        var reply3 = await InsertAsync(new Row(AiReply));
        await ArrangeAsync(db =>
        {
            foreach (var reply in new[] { reply1, reply2, reply3 })
            {
                db.SessionEvents.Find(reply)!.ConversationBlock = reply;
            }
        });
        var chat1 = await InsertAsync(new Row(UserChat, Block: reply1));
        var suggestions2 = await InsertAsync(new Row(TrackSuggestions, Content: "[]", Block: reply2));
        var chat3 = await InsertAsync(new Row(UserChat, Block: reply3));
        var open = await InsertAsync(new Row(UserChat));
        var otherSet = await InsertAsync(new Row(UserChat, Block: reply1, PromptSetName: Other));
        await using var db = CreateContext();

        await CreateRepository(db).DeactivateBlocksAsync(Default, [reply1, reply2]);

        (await ReadRowsAsync()).Should().OnlyContain(r => r.IsActive == 1, "the eviction is only staged");
        await db.SaveChangesAsync();

        var active = (await ReadRowsAsync()).ToDictionary(r => r.Id, r => r.IsActive);
        active[reply1].Should().Be(0);
        active[chat1].Should().Be(0);
        active[reply2].Should().Be(0);
        active[suggestions2].Should().Be(0);
        active[reply3].Should().Be(1);
        active[chat3].Should().Be(1);
        active[open].Should().Be(1);
        active[otherSet].Should().Be(1);
    }

    [Fact]
    public async Task DeactivateBlocksAsync_DropsAStagedEventOfAnEvictedBlock_InsteadOfInsertingItActive()
    {
        var reply = await InsertAsync(new Row(AiReply, Block: null));
        await using var db = CreateContext();
        var repository = CreateRepository(db);
        await repository.AssignOpenEventsToBlockAsync(reply, Default);
        await repository.AddSuggestionsAsync(reply, Default, [TrackIdentity.Create("T", "A")]);

        await repository.DeactivateBlocksAsync(Default, [reply]);
        await db.SaveChangesAsync();

        var rows = await ReadRowsAsync();
        rows.Should().ContainSingle().Which.Should().Match<SessionEventEntity>(r =>
            r.Id == reply && r.IsActive == 0 && r.ConversationBlock == reply);
        (await repository.GetSuggestionsAsync(reply)).Should().BeNull();
    }

    [Fact]
    public async Task DeactivateBlocksAsync_RejectsNull()
    {
        await using var db = CreateContext();

        await CreateRepository(db).Invoking(r => r.DeactivateBlocksAsync(Default, null!))
            .Should().ThrowAsync<ArgumentNullException>();
    }

    // ── DeactivateAllAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task DeactivateAllAsync_DeactivatesEveryActiveEventOfTheSet_IncludingOpenOnes_OnCommit()
    {
        var blocked = await InsertAsync(new Row(UserChat, Block: 3));
        var open = await InsertAsync(new Row(UserChat));
        var reply = await InsertAsync(new Row(AiReply));
        var otherSet = await InsertAsync(new Row(UserChat, PromptSetName: Other));
        await using var db = CreateContext();
        var repository = CreateRepository(db);
        await repository.AddSuggestionsAsync(reply, Default, []);

        await repository.DeactivateAllAsync(Default);

        (await ReadRowsAsync()).Should().OnlyContain(r => r.IsActive == 1, "the bust is only staged");
        await db.SaveChangesAsync();

        var rows = (await ReadRowsAsync()).ToDictionary(r => r.Id, r => r.IsActive);
        rows.Keys.Should().Equal(blocked, open, reply, otherSet);
        rows[blocked].Should().Be(0);
        rows[open].Should().Be(0);
        rows[reply].Should().Be(0);
        rows[otherSet].Should().Be(1);
        (await repository.GetActiveEventsAsync(Default)).Should().BeEmpty();
    }

    // ── isolation & legacy compatibility ────────────────────────────────────

    [Fact]
    public async Task EveryQuery_IsScopedToItsPromptSet()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);
        var defaultChat = await repository.AddEventAsync(SessionEvent.CreateUserChat(0, Now, Default, "default prompt"));
        var defaultReply = await repository.AddEventAsync(SessionEvent.CreateAiReply(0, Now, Default, "default reply"));
        await repository.AssignOpenEventsToBlockAsync(defaultReply, Default);
        var focusChat = await repository.AddEventAsync(SessionEvent.CreateUserChat(0, Now, Other, "focus prompt"));
        var focusReply = await repository.AddEventAsync(SessionEvent.CreateAiReply(0, Now, Other, "focus reply"));
        await repository.AssignOpenEventsToBlockAsync(focusReply, Other);
        await repository.SaveActiveReplyAsync(ListeningSession.Restore(Default, defaultReply, [defaultReply]));
        await repository.SaveActiveReplyAsync(ListeningSession.Restore(Other, focusReply, [focusReply]));
        await db.SaveChangesAsync();

        (await repository.GetActiveEventsAsync(Default)).Select(e => e.Id).Should().Equal(defaultChat, defaultReply);
        (await repository.GetActiveEventsAsync(Other)).Select(e => e.Id).Should().Equal(focusChat, focusReply);
        (await repository.GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(defaultReply);
        (await repository.GetSnapshotAsync(Other)).ActiveReplyId.Should().Be(focusReply);
        (await repository.GetSessionAsync(Other)).ActiveBlockIds.Should().Equal(focusReply);

        await repository.DeactivateAllAsync(Default);
        await db.SaveChangesAsync();

        (await repository.GetSessionAsync(Default)).ActiveBlockIds.Should().BeEmpty();
        (await repository.GetSessionAsync(Other)).ActiveBlockIds.Should().Equal(focusReply);
        (await repository.GetActiveEventsAsync(Other)).Should().HaveCount(2);
        (await ReadRowsAsync()).Single(r => r.Id == focusChat).ConversationBlock.Should().Be(focusReply);
    }

    [Fact]
    public async Task RowsWrittenByTheLegacyAdoNetRepository_AreReadable()
    {
        // Exactly what the legacy SessionHistoryRepository / SessionHistoryService wrote (is_active by default).
        var chatTs = new DateTimeOffset(2026, 11, 30, 21, 15, 0, TimeSpan.FromHours(1));
        var replyTs = chatTs.AddSeconds(12);
        int chat, reply;
        await using (var connection = new SqliteConnection($"Data Source={DbPath};Pooling=False"))
        {
            await connection.OpenAsync();

            async Task<int> LegacyInsertEventAsync(string type, DateTimeOffset ts, string? content, string? mood)
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = """
                    INSERT INTO session_events
                        (event_type, timestamp, user_label, content, artist, album, title,
                         duration_seconds, conversation_block, mood, prompt_set_name)
                    VALUES
                        ($type, $ts, $user, $content, $artist, $album, $title,
                         $dur, $block, $mood, $psName);
                    SELECT last_insert_rowid();
                    """;
                cmd.Parameters.AddWithValue("$type", type);
                cmd.Parameters.AddWithValue("$ts", ts.UtcDateTime.ToString("O"));
                cmd.Parameters.AddWithValue("$user", "me");
                cmd.Parameters.AddWithValue("$content", (object?)content ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$artist", DBNull.Value);
                cmd.Parameters.AddWithValue("$album", DBNull.Value);
                cmd.Parameters.AddWithValue("$title", DBNull.Value);
                cmd.Parameters.AddWithValue("$dur", DBNull.Value);
                cmd.Parameters.AddWithValue("$block", DBNull.Value);
                cmd.Parameters.AddWithValue("$mood", (object?)mood ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$psName", Default);
                return Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            chat = await LegacyInsertEventAsync(UserChat, chatTs, "something dreamy", "psychedelic");
            reply = await LegacyInsertEventAsync(AiReply, replyTs, "Here you go.", null);

            await using (var assign = connection.CreateCommand())
            {
                assign.CommandText = """
                    UPDATE session_events SET conversation_block = $blockId
                    WHERE is_active = 1 AND conversation_block IS NULL AND prompt_set_name = $name;
                    """;
                assign.Parameters.AddWithValue("$blockId", reply);
                assign.Parameters.AddWithValue("$name", Default);
                await assign.ExecuteNonQueryAsync();
            }

            await using (var suggestions = connection.CreateCommand())
            {
                suggestions.CommandText = """
                    INSERT INTO session_events
                        (event_type, timestamp, user_label, content, conversation_block, prompt_set_name)
                    VALUES
                        ('track-suggestions', $ts, 'me', $content, $block, $name);
                    """;
                suggestions.Parameters.AddWithValue("$ts", replyTs.UtcDateTime.ToString("O"));
                suggestions.Parameters.AddWithValue("$content",
                    LegacySuggestionsJson(("Windowlicker", "Aphex Twin", null), ("Halcyon", "Orbital", "Orbital 2")));
                suggestions.Parameters.AddWithValue("$block", reply);
                suggestions.Parameters.AddWithValue("$name", Default);
                await suggestions.ExecuteNonQueryAsync();
            }

            await using (var state = connection.CreateCommand())
            {
                state.CommandText = """
                    INSERT INTO session_state (key, value) VALUES ($key, $value)
                    ON CONFLICT(key) DO UPDATE SET value = excluded.value;
                    """;
                state.Parameters.AddWithValue("$key", $"active_reply_id:{Default}");
                state.Parameters.AddWithValue("$value", reply.ToString());
                await state.ExecuteNonQueryAsync();
            }
        }

        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var events = await repository.GetActiveEventsAsync(Default);
        events.Select(e => e.EventType).Should().Equal(SessionEventType.UserChat, SessionEventType.AiReply, SessionEventType.TrackSuggestions);
        events[0].Timestamp.Should().Be(chatTs);
        events[0].Mood.Should().Be(Mood.Psychedelic);
        events.Should().OnlyContain(e => e.ConversationBlock == reply);

        var snapshot = await repository.GetSnapshotAsync(Default);
        snapshot.Turns.Select(t => (t.EventId, t.HasSuggestions)).Should().Equal((chat, false), (reply, true));
        snapshot.ActiveReplyId.Should().Be(reply);

        (await repository.GetSuggestionsAsync(reply)).Should().Equal(
            TrackIdentity.Create("Windowlicker", "Aphex Twin"),
            TrackIdentity.Create("Halcyon", "Orbital", "Orbital 2"));

        var session = await repository.GetSessionAsync(Default);
        session.ActiveBlockIds.Should().Equal(reply);
        session.ActiveReplyId.Should().Be(reply);
    }

    // ── chat_mode persistence & hydration (Sub-Issue #70, Epic #65 FR-5) ────

    private const string Recommend = "recommend";
    private const string Discuss = "discuss";

    public static TheoryData<string?> PersistedModes() => new() { Recommend, Discuss, null };

    private static ChatMode? ModeFor(string? value) =>
        value is null ? null : value == Discuss ? ChatMode.Discuss : ChatMode.Recommend;

    [Theory]
    [MemberData(nameof(PersistedModes))]
    public async Task AddEventAsync_PersistsTheChatModeOfUserChatsAndAiReplies_AndRehydratesItIdentically(string? stored)
    {
        var mode = ModeFor(stored);
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var chat = await repository.AddEventAsync(
            SessionEvent.CreateUserChat(0, Now, Default, "prompt", Mood.Noir, chatMode: mode));
        var reply = await repository.AddEventAsync(SessionEvent.CreateAiReply(0, Now, Default, "reply", chatMode: mode));

        (await ReadRowAsync(chat)).ChatMode.Should().Be(stored);
        (await ReadRowAsync(reply)).ChatMode.Should().Be(stored);

        var events = await repository.GetActiveEventsAsync(Default);
        events.Select(e => e.Id).Should().Equal(chat, reply);
        events.Should().OnlyContain(e => e.ChatMode == mode);
        events[0].Mood.Should().Be(Mood.Noir);
    }

    [Fact]
    public async Task AddEventAsync_StoresNullChatMode_ForTrackAndSuggestionEvents()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var reply = await repository.AddEventAsync(SessionEvent.CreateAiReply(0, Now, Default, "reply", chatMode: ChatMode.Discuss));
        await repository.AddEventAsync(SessionEvent.CreateTrackInteraction(
            0, SessionEventType.TrackAdded, Now, Default, TrackIdentity.Create("Song", "Band"), 10));
        await repository.AddSuggestionsAsync(reply, Default, [TrackIdentity.Create("Song", "Band")]);
        await db.SaveChangesAsync();

        (await ReadRowsAsync()).Where(r => r.Id != reply).Should().HaveCount(2).And.OnlyContain(r => r.ChatMode == null);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("garbage", null)]
    [InlineData("DISCUSS", "discuss")]
    [InlineData(" Recommend ", "recommend")]
    public async Task GetActiveEventsAsync_MapsStoredChatModes_WithoutThrowing(string? stored, string? expected)
    {
        await InsertAsync(new Row(UserChat, ChatMode: stored));
        await InsertAsync(new Row(AiReply, ChatMode: stored));
        await InsertAsync(new Row(TrackAdded, Content: null, Artist: "A", Title: "T", ChatMode: stored));
        await using var db = CreateContext();

        var events = await CreateRepository(db).GetActiveEventsAsync(Default);

        events.Should().HaveCount(3);
        events[0].ChatMode?.Value.Should().Be(expected);
        (events[0].ChatMode is null).Should().Be(expected is null);
        events[1].ChatMode?.Value.Should().Be(expected);
        (events[1].ChatMode is null).Should().Be(expected is null);
        events[2].ChatMode.Should().BeNull("track events never carry a chat mode");
    }

    [Fact]
    public async Task GetSnapshotAsync_MapsLegacyAndStoredChatModes_DiscussOnlyWhenStoredAsDiscuss()
    {
        var ids = new List<int>();
        foreach (var stored in new[] { null, "", "  ", "garbage", "DISCUSS", Recommend })
        {
            ids.Add(await InsertAsync(new Row(UserChat, Content: $"chat {stored}", ChatMode: stored)));
            ids.Add(await InsertAsync(new Row(AiReply, Content: $"reply {stored}", ChatMode: stored)));
        }

        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.Turns.Select(t => t.EventId).Should().Equal(ids);
        snapshot.Turns.Select(t => t.Mode).Should().Equal(
            ChatMode.Recommend, ChatMode.Recommend,
            ChatMode.Recommend, ChatMode.Recommend,
            ChatMode.Recommend, ChatMode.Recommend,
            ChatMode.Recommend, ChatMode.Recommend,
            ChatMode.Discuss, ChatMode.Discuss,
            ChatMode.Recommend, ChatMode.Recommend);
    }

    // ── active reply resolution with discuss turns ──────────────────────────

    [Fact]
    public async Task GetSnapshotAsync_KeepsAValidStoredActiveReply_EvenWhenNewerDiscussRepliesExist()
    {
        await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        var rewound = await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await SetStateAsync($"active_reply_id:{Default}", rewound.ToString());
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(rewound);
    }

    [Fact]
    public async Task GetSnapshotAsync_KeepsAValidStoredDiscussReply()
    {
        await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        var discuss = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await SetStateAsync($"active_reply_id:{Default}", discuss.ToString());
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(discuss);
    }

    [Theory]
    [InlineData("no-row")]
    [InlineData("missing")]
    [InlineData("evicted")]
    public async Task GetSnapshotAsync_FallsBackToTheNewestNonDiscussReply_SkippingNewerDiscussReplies(string staleness)
    {
        var evicted = await InsertAsync(new Row(AiReply, IsActive: 0, ChatMode: Recommend));
        await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        var newestRecommend = await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await InsertAsync(new Row(AiReply, ChatMode: "DISCUSS"));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss, PromptSetName: Other));
        var key = $"active_reply_id:{Default}";
        switch (staleness)
        {
            case "missing": await SetStateAsync(key, "9999"); break;
            case "evicted": await SetStateAsync(key, evicted.ToString()); break;
        }
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(newestRecommend);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("garbage")]
    public async Task GetSnapshotAsync_TreatsLegacyAndUnknownModesAsRecommend_WhenFallingBack(string? stored)
    {
        var legacy = await InsertAsync(new Row(AiReply, ChatMode: stored));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await using var db = CreateContext();

        (await CreateRepository(db).GetSnapshotAsync(Default)).ActiveReplyId.Should().Be(legacy);
    }

    [Fact]
    public async Task GetSnapshotAsync_HasNoActiveReply_WhenEveryActiveReplyIsDiscuss()
    {
        var evictedRecommend = await InsertAsync(new Row(AiReply, IsActive: 0, ChatMode: Recommend));
        await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await InsertAsync(new Row(AiReply, ChatMode: "Discuss"));
        await InsertAsync(new Row(AiReply, ChatMode: Recommend, PromptSetName: Other));
        await SetStateAsync($"active_reply_id:{Default}", evictedRecommend.ToString());
        await using var db = CreateContext();

        var snapshot = await CreateRepository(db).GetSnapshotAsync(Default);

        snapshot.ActiveReplyId.Should().BeNull();
        snapshot.Turns.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetSessionAsync_ActiveBlocksIncludeBothModesOldestFirst_AndTheActiveReplyIsTheNewestNonDiscuss()
    {
        var recommend1 = await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        var legacy = await InsertAsync(new Row(AiReply, ChatMode: null));
        var discuss1 = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await InsertAsync(new Row(UserChat, ChatMode: Discuss));
        var discuss2 = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.ActiveBlockIds.Should().Equal(recommend1, legacy, discuss1, discuss2);
        session.ActiveReplyId.Should().Be(legacy);
    }

    [Fact]
    public async Task GetSessionAsync_KeepsAValidStoredReply_EvenWhenNewerDiscussRepliesExist()
    {
        var recommend = await InsertAsync(new Row(AiReply, ChatMode: Recommend));
        var discuss = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await SetStateAsync($"active_reply_id:{Default}", recommend.ToString());
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.ActiveBlockIds.Should().Equal(recommend, discuss);
        session.ActiveReplyId.Should().Be(recommend);
    }

    [Fact]
    public async Task GetSessionAsync_HasNoActiveReply_WhenOnlyDiscussRepliesRemainActive()
    {
        var evicted = await InsertAsync(new Row(AiReply, IsActive: 0, ChatMode: Recommend));
        var discuss1 = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        var discuss2 = await InsertAsync(new Row(AiReply, ChatMode: Discuss));
        await SetStateAsync($"active_reply_id:{Default}", evicted.ToString());
        await using var db = CreateContext();

        var session = await CreateRepository(db).GetSessionAsync(Default);

        session.ActiveBlockIds.Should().Equal(discuss1, discuss2);
        session.ActiveReplyId.Should().BeNull();
    }
}
