// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #39, Epic #2):
//   PromptSetNotFoundException (-> HTTP 404) built from an id or a name.
//   PromptSetConflictException (-> HTTP 409) built from the clashing name.
//   Both carry a user-readable message.
// -----------------------------------------------------------------------------
using Reco.Application.SettingsAndPrompts.Exceptions;

namespace Reco.Application.Tests.SettingsAndPrompts.PromptSets;

public class PromptSetExceptionsTests
{
    [Fact]
    public void NotFound_FromId_HasReadableMessage()
    {
        var exception = new PromptSetNotFoundException(42);

        exception.Message.Should().Be("Prompt set with id 42 was not found.");
    }

    [Fact]
    public void NotFound_FromName_HasReadableMessage()
    {
        var exception = new PromptSetNotFoundException("Jazz");

        exception.Message.Should().Be("Prompt set 'Jazz' was not found.");
    }

    [Fact]
    public void Conflict_FromName_HasReadableMessage()
    {
        var exception = new PromptSetConflictException("Jazz");

        exception.Message.Should().Be("A prompt set named 'Jazz' already exists.");
    }
}
