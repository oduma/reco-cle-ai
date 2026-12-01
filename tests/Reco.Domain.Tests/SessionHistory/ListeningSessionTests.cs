using Reco.Domain.Common;
using Reco.Domain.SessionHistory;
using Reco.Domain.SessionHistory.Events;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory):
//   public sealed class ListeningSession : AggregateRoot<string>   // Id = trimmed prompt-set name
//   {
//       // promptSetName null/blank -> DomainException. Empty session, no events.
//       public static ListeningSession Create(string? promptSetName);
//       // Rehydrates persisted state without raising events.
//       // promptSetName null/blank -> DomainException; activeBlockIds null -> ArgumentNullException;
//       // activeReplyId (when not null) or any block id <= 0 -> DomainException.
//       public static ListeningSession Restore(string? promptSetName, int? activeReplyId, IEnumerable<int> activeBlockIds);
//
//       public string             PromptSetName  { get; } // == Id
//       public int?               ActiveReplyId  { get; }
//       public IReadOnlyList<int> ActiveBlockIds { get; } // insertion order == oldest first
//
//       public void AddBlock(int blockId); // blockId <= 0 -> DomainException; appended (no event)
//       // Pure (does not mutate). capacity < 0 -> DomainException. Returns the oldest
//       // Max(0, ActiveBlockIds.Count - capacity) blocks, oldest first (legacy FIFO eviction).
//       public IReadOnlyList<int> ComputeBlocksToEvict(int capacity);
//       // replyId <= 0 -> DomainException. Raises ActiveReplyChangedEvent only when the value changes.
//       public void SetActiveReply(int? replyId, DateTimeOffset occurredOn);
//       // Clears ActiveReplyId and ActiveBlockIds; raises exactly one SessionMemoryBustedEvent.
//       public void Bust(DateTimeOffset occurredOn);
//   }
//
// Events (Reco.Domain.SessionHistory.Events):
//   public sealed record ActiveReplyChangedEvent(string PromptSetName, int? PreviousReplyId, int? ActiveReplyId,
//       DateTimeOffset OccurredOn) : IDomainEvent;
//   public sealed record SessionMemoryBustedEvent(string PromptSetName, DateTimeOffset OccurredOn) : IDomainEvent;
public class ListeningSessionTests
{
    private static readonly DateTimeOffset T1 = new(2026, 6, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset T2 = T1.AddMinutes(5);

    private static ListeningSession SessionWithBlocks(params int[] blocks)
    {
        var session = ListeningSession.Create("Default");
        foreach (var b in blocks)
        {
            session.AddBlock(b);
        }

        return session;
    }

    // ── Create / Restore ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_ThrowsDomainException(string? name)
    {
        Action act = () => ListeningSession.Create(name);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_TrimsNameAndStartsEmpty()
    {
        var session = ListeningSession.Create("  Jazz Nights ");

        session.Id.Should().Be("Jazz Nights");
        session.PromptSetName.Should().Be("Jazz Nights");
        session.ActiveReplyId.Should().BeNull();
        session.ActiveBlockIds.Should().BeEmpty();
        session.DomainEvents.Should().BeEmpty();
        session.Should().BeAssignableTo<AggregateRoot<string>>();
    }

    [Fact]
    public void Restore_RehydratesStateWithoutEvents()
    {
        var session = ListeningSession.Restore("Default", 42, [3, 7, 42]);

        session.PromptSetName.Should().Be("Default");
        session.ActiveReplyId.Should().Be(42);
        session.ActiveBlockIds.Should().Equal(3, 7, 42);
        session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Restore_NullActiveReply_IsAccepted()
    {
        ListeningSession.Restore("Default", null, []).ActiveReplyId.Should().BeNull();
    }

    [Fact]
    public void Restore_NullBlocks_ThrowsArgumentNullException()
    {
        Action act = () => ListeningSession.Restore("Default", null, null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Restore_BlankName_ThrowsDomainException()
    {
        Action act = () => ListeningSession.Restore(" ", null, []);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Restore_NonPositiveActiveReply_ThrowsDomainException(int replyId)
    {
        Action act = () => ListeningSession.Restore("Default", replyId, []);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Restore_NonPositiveBlock_ThrowsDomainException()
    {
        Action act = () => ListeningSession.Restore("Default", null, [4, 0]);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Restore_MutatingSourceList_DoesNotChangeSession()
    {
        var source = new List<int> { 1, 2 };
        var session = ListeningSession.Restore("Default", null, source);

        source.Add(3);

        session.ActiveBlockIds.Should().Equal(1, 2);
    }

    // ── AddBlock ───────────────────────────────────────────────────────────────

    [Fact]
    public void AddBlock_AppendsInOrderWithoutEvents()
    {
        var session = SessionWithBlocks(10, 11, 12);

        session.ActiveBlockIds.Should().Equal(10, 11, 12);
        session.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-9)]
    public void AddBlock_NonPositive_ThrowsDomainException(int blockId)
    {
        var session = ListeningSession.Create("Default");

        Action act = () => session.AddBlock(blockId);

        act.Should().Throw<DomainException>();
        session.ActiveBlockIds.Should().BeEmpty();
    }

    // ── ComputeBlocksToEvict ───────────────────────────────────────────────────

    [Fact]
    public void ComputeBlocksToEvict_NoBlocks_ReturnsEmpty()
    {
        ListeningSession.Create("Default").ComputeBlocksToEvict(25).Should().BeEmpty();
    }

    [Fact]
    public void ComputeBlocksToEvict_ExactlyCapacity_ReturnsEmpty()
    {
        SessionWithBlocks(1, 2, 3).ComputeBlocksToEvict(3).Should().BeEmpty();
    }

    [Fact]
    public void ComputeBlocksToEvict_UnderCapacity_ReturnsEmpty()
    {
        SessionWithBlocks(1, 2).ComputeBlocksToEvict(3).Should().BeEmpty();
    }

    [Fact]
    public void ComputeBlocksToEvict_OverCapacity_ReturnsOldestExcessFirst()
    {
        var session = SessionWithBlocks(5, 9, 14, 20, 31);

        session.ComputeBlocksToEvict(2).Should().Equal(5, 9, 14);
    }

    [Fact]
    public void ComputeBlocksToEvict_ZeroCapacity_ReturnsAllBlocks()
    {
        SessionWithBlocks(5, 9).ComputeBlocksToEvict(0).Should().Equal(5, 9);
    }

    [Fact]
    public void ComputeBlocksToEvict_DoesNotMutateSession()
    {
        var session = SessionWithBlocks(5, 9, 14);

        session.ComputeBlocksToEvict(1);

        session.ActiveBlockIds.Should().Equal(5, 9, 14);
    }

    [Fact]
    public void ComputeBlocksToEvict_NegativeCapacity_ThrowsDomainException()
    {
        var session = SessionWithBlocks(1);

        Action act = () => session.ComputeBlocksToEvict(-1);

        act.Should().Throw<DomainException>();
    }

    // ── SetActiveReply ─────────────────────────────────────────────────────────

    [Fact]
    public void SetActiveReply_ChangedValue_SetsAndRaisesEvent()
    {
        var session = ListeningSession.Create("Default");

        session.SetActiveReply(42, T1);

        session.ActiveReplyId.Should().Be(42);
        session.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new ActiveReplyChangedEvent("Default", null, 42, T1));
    }

    [Fact]
    public void SetActiveReply_SameValue_RaisesNoEvent()
    {
        var session = ListeningSession.Restore("Default", 42, [42]);

        session.SetActiveReply(42, T1);

        session.ActiveReplyId.Should().Be(42);
        session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void SetActiveReply_NullFromValue_ClearsAndRaisesEvent()
    {
        var session = ListeningSession.Restore("Default", 42, [42]);

        session.SetActiveReply(null, T2);

        session.ActiveReplyId.Should().BeNull();
        session.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new ActiveReplyChangedEvent("Default", 42, null, T2));
    }

    [Fact]
    public void SetActiveReply_NullWhenAlreadyNull_RaisesNoEvent()
    {
        var session = ListeningSession.Create("Default");

        session.SetActiveReply(null, T1);

        session.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void SetActiveReply_NonPositive_ThrowsDomainException(int replyId)
    {
        var session = ListeningSession.Create("Default");

        Action act = () => session.SetActiveReply(replyId, T1);

        act.Should().Throw<DomainException>();
        session.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void SetActiveReply_SuccessiveChanges_RaiseEventsInOrder()
    {
        var session = ListeningSession.Create("Default");

        session.SetActiveReply(1, T1);
        session.SetActiveReply(2, T2);

        session.DomainEvents.Should().Equal(
            new ActiveReplyChangedEvent("Default", null, 1, T1),
            new ActiveReplyChangedEvent("Default", 1, 2, T2));
    }

    // ── Bust ───────────────────────────────────────────────────────────────────

    [Fact]
    public void Bust_ClearsStateAndRaisesExactlyOneEvent()
    {
        var session = ListeningSession.Restore("Default", 12, [3, 12]);

        session.Bust(T2);

        session.ActiveReplyId.Should().BeNull();
        session.ActiveBlockIds.Should().BeEmpty();
        session.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new SessionMemoryBustedEvent("Default", T2));
    }

    [Fact]
    public void Bust_EmptySession_StillRaisesOneEvent()
    {
        var session = ListeningSession.Create("Default");

        session.Bust(T1);

        session.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<SessionMemoryBustedEvent>();
    }

    [Fact]
    public void ClearDomainEvents_AfterOperations_EmptiesEvents()
    {
        var session = SessionWithBlocks(1, 2);
        session.SetActiveReply(2, T1);
        session.Bust(T2);
        session.DomainEvents.Should().HaveCount(2);

        session.ClearDomainEvents();

        session.DomainEvents.Should().BeEmpty();
    }
}
