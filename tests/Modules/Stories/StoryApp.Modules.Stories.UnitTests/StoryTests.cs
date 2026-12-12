using AwesomeAssertions;
using StoryApp.Common.Domain;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class StoryTests
{
    private static Writer NewHuman() => Writer.ForUser(UserId.From(Guid.CreateVersion7()));

    [Fact]
    public void Create_WithWriters_KeepsTitleAndWritersInOrder()
    {
        Writer first = NewHuman(), ai = Writer.ForAi(), last = NewHuman();

        var story = Story.Create("The Lighthouse", [first, ai, last]);

        story.Title.Should().Be("The Lighthouse");
        story.Writers.Should().Equal(first, ai, last);
        story.Writers.Select(w => w.Position).Should().Equal(0, 1, 2);
        story.Writers.Should().AllSatisfy(w => w.StoryId.Should().Be(story.Id));
        story.PassageCount.Should().Be(0);
        story.SeamAfterLastPassage.Should().BeNull();
    }

    [Fact]
    public void Create_WithWriters_FirstWriterHasTheTurn()
    {
        var first = NewHuman();

        var story = Story.Create("The Lighthouse", [first, Writer.ForAi()]);

        story.CurrentWriter.Should().BeSameAs(first);
    }

    [Fact]
    public void Create_SingleWriter_IsAllowed()
    {
        var story = Story.Create("Diary", [NewHuman()]);

        story.Writers.Should().ContainSingle();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTitle_Throws(string title)
    {
        FluentActions.Invoking(() => Story.Create(title, [NewHuman()])).Should().ThrowExactly<ArgumentException>();
    }

    [Fact]
    public void Create_NullTitle_Throws()
    {
        FluentActions.Invoking(() => Story.Create(null!, [NewHuman()])).Should().ThrowExactly<ArgumentNullException>();
    }

    [Fact]
    public void Create_NoWriters_Throws()
    {
        FluentActions.Invoking(() => Story.Create("The Lighthouse", []))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.no_human_writer");
    }

    [Fact]
    public void Create_OnlyAiWriter_Throws()
    {
        FluentActions.Invoking(() => Story.Create("The Lighthouse", [Writer.ForAi()]))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.no_human_writer");
    }

    [Fact]
    public void Create_SameUserTwice_Throws()
    {
        var userId = UserId.From(Guid.CreateVersion7());

        FluentActions.Invoking(() => Story.Create("The Lighthouse", [Writer.ForUser(userId), Writer.ForUser(userId)]))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.user_already_writer");
    }

    [Fact]
    public void Create_TwoAiWriters_Throws()
    {
        FluentActions.Invoking(() => Story.Create("The Lighthouse", [Writer.ForAi(), Writer.ForAi()]))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.too_many_ai_writers");
    }

    [Fact]
    public void Create_InputListChangedAfterwards_StoryUnchanged()
    {
        List<Writer> writers = [NewHuman()];
        var story = Story.Create("The Lighthouse", writers);

        writers.Add(Writer.ForAi());

        story.Writers.Should().ContainSingle();
    }
}
