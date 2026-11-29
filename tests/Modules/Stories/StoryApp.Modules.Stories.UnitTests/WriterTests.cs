using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Domain.Ids;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class WriterTests
{
    [Fact]
    public void ForUser_GivenUser_IsHumanWithThatUser()
    {
        var userId = UserId.From(Guid.CreateVersion7());

        var writer = Writer.ForUser(userId);

        writer.Kind.Should().Be(WriterKind.Human);
        writer.UserId.Should().Be(userId);
    }

    [Fact]
    public void ForAi_Always_IsAiWithoutUser()
    {
        var writer = Writer.ForAi();

        writer.Kind.Should().Be(WriterKind.Ai);
        writer.UserId.Should().BeNull();
    }

    [Fact]
    public void ForUser_SameUserTwice_GivesDifferentWriters()
    {
        var userId = UserId.From(Guid.CreateVersion7());

        Writer.ForUser(userId).Id.Should().NotBe(Writer.ForUser(userId).Id);
    }
}
