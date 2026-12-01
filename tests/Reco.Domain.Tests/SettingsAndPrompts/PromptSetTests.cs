using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public sealed class PromptSet : AggregateRoot<int>
//   {
//       // name/template null -> ArgumentNullException. updatedAt defaults to createdAt;
//       // updatedAt earlier than createdAt -> DomainException. No event on creation.
//       public static PromptSet Create(int id, PromptSetName name, bool useSession, PromptTemplate template,
//           DateTimeOffset createdAt, DateTimeOffset? updatedAt = null);
//
//       public PromptSetName  Name       { get; }
//       public bool           UseSession { get; }
//       public PromptTemplate Template   { get; }
//       public DateTimeOffset CreatedAt  { get; }
//       public DateTimeOffset UpdatedAt  { get; }
//
//       // name/template null -> ArgumentNullException; updatedAt < CreatedAt -> DomainException
//       // (state unchanged, no event). Otherwise replaces every field and raises
//       // PromptSetUpdatedEvent(Id, previousName, Name, UseSession, updatedAt).
//       public void Update(PromptSetName name, bool useSession, PromptTemplate template, DateTimeOffset updatedAt);
//       // Raises PromptSetActivatedEvent(Id, Name, occurredOn). Does not change state.
//       public void Activate(DateTimeOffset occurredOn);
//   }
//
// Events (Reco.Domain.SettingsAndPrompts.Events):
//   public sealed record PromptSetUpdatedEvent(int PromptSetId, PromptSetName PreviousName, PromptSetName Name,
//       bool UseSession, DateTimeOffset OccurredOn) : IDomainEvent;
//   public sealed record PromptSetActivatedEvent(int PromptSetId, PromptSetName Name, DateTimeOffset OccurredOn)
//       : IDomainEvent;
public class PromptSetTests
{
    private static readonly DateTimeOffset Created = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly PromptSetName Jazz = PromptSetName.Create("Jazz");
    private static readonly PromptTemplate Template = PromptTemplate.Create("Suggest {minTracks} jazz tracks.");

    private static PromptSet NewSet() => PromptSet.Create(3, Jazz, true, Template, Created);

    // ── Create ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Create_RoundTripsWithoutEvents()
    {
        var set = NewSet();

        set.Id.Should().Be(3);
        set.Name.Should().Be(Jazz);
        set.UseSession.Should().BeTrue();
        set.Template.Should().Be(Template);
        set.CreatedAt.Should().Be(Created);
        set.UpdatedAt.Should().Be(Created);
        set.DomainEvents.Should().BeEmpty();
        set.Should().BeAssignableTo<AggregateRoot<int>>();
    }

    [Fact]
    public void Create_WithLaterUpdatedAt_KeepsIt()
    {
        var updated = Created.AddDays(2);

        PromptSet.Create(3, Jazz, false, Template, Created, updated).UpdatedAt.Should().Be(updated);
    }

    [Fact]
    public void Create_WithEqualUpdatedAt_IsAllowed()
    {
        PromptSet.Create(3, Jazz, false, Template, Created, Created).UpdatedAt.Should().Be(Created);
    }

    [Fact]
    public void Create_UpdatedAtBeforeCreatedAt_ThrowsDomainException()
    {
        Action act = () => PromptSet.Create(3, Jazz, false, Template, Created, Created.AddTicks(-1));

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NullName_ThrowsArgumentNullException()
    {
        Action act = () => PromptSet.Create(3, null!, true, Template, Created);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_NullTemplate_ThrowsArgumentNullException()
    {
        Action act = () => PromptSet.Create(3, Jazz, true, null!, Created);

        act.Should().Throw<ArgumentNullException>();
    }

    // ── Update ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Update_ChangesEveryFieldAndRaisesEvent()
    {
        var set = NewSet();
        var newName = PromptSetName.Create("Ambient");
        var newTemplate = PromptTemplate.Create("Drift.");
        var at = Created.AddHours(5);

        set.Update(newName, false, newTemplate, at);

        set.Name.Should().Be(newName);
        set.UseSession.Should().BeFalse();
        set.Template.Should().Be(newTemplate);
        set.UpdatedAt.Should().Be(at);
        set.CreatedAt.Should().Be(Created);
        set.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new PromptSetUpdatedEvent(3, Jazz, newName, false, at));
    }

    [Fact]
    public void Update_AtCreatedAt_IsAllowed()
    {
        var set = NewSet();

        set.Update(Jazz, true, Template, Created);

        set.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public void Update_UpdatedAtBeforeCreatedAt_ThrowsDomainExceptionAndKeepsState()
    {
        var set = NewSet();

        Action act = () => set.Update(PromptSetName.Create("Other"), false, PromptTemplate.Create("x"),
            Created.AddSeconds(-1));

        act.Should().Throw<DomainException>();
        set.Name.Should().Be(Jazz);
        set.UseSession.Should().BeTrue();
        set.Template.Should().Be(Template);
        set.UpdatedAt.Should().Be(Created);
        set.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Update_NullName_ThrowsArgumentNullException()
    {
        var set = NewSet();

        Action act = () => set.Update(null!, true, Template, Created.AddHours(1));

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Update_NullTemplate_ThrowsArgumentNullException()
    {
        var set = NewSet();

        Action act = () => set.Update(Jazz, true, null!, Created.AddHours(1));

        act.Should().Throw<ArgumentNullException>();
    }

    // ── Activate ───────────────────────────────────────────────────────────────

    [Fact]
    public void Activate_RaisesEventWithoutChangingState()
    {
        var set = NewSet();
        var at = Created.AddDays(1);

        set.Activate(at);

        set.UpdatedAt.Should().Be(Created);
        set.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new PromptSetActivatedEvent(3, Jazz, at));
    }

    [Fact]
    public void UpdateThenActivate_RaisesEventsInOrder_AndClearEmptiesThem()
    {
        var set = NewSet();
        var renamed = PromptSetName.Create("Bebop");

        set.Update(renamed, true, Template, Created.AddHours(1));
        set.Activate(Created.AddHours(2));

        set.DomainEvents.Should().Equal(
            new PromptSetUpdatedEvent(3, Jazz, renamed, true, Created.AddHours(1)),
            new PromptSetActivatedEvent(3, renamed, Created.AddHours(2)));

        set.ClearDomainEvents();

        set.DomainEvents.Should().BeEmpty();
    }
}
