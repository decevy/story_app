using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Domain.Ids;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class StoryAddPassageTests
{
    private readonly Writer _human = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
    private readonly Writer _ai = Writer.ForAi();
    private readonly Story _story;

    public StoryAddPassageTests() => _story = Story.Create("The Lighthouse", [_human, _ai]);

    private static Segment[] Text(string text) => [new Segment(text, Seam.Inline)];

    [Fact]
    public void AddPassage_OnTurn_IsAccepted()
    {
        var passage = _story.AddPassage(_human.Id, Seam.Inline, Text("It was late."));

        passage.Number.Should().Be(1);
        passage.WriterId.Should().Be(_human.Id);
        _story.Passages.Should().Equal(passage);
    }

    [Fact]
    public void AddPassage_OutOfTurn_ThrowsAndAddsNothing()
    {
        FluentActions.Invoking(() => _story.AddPassage(_ai.Id, Seam.Inline, Text("Too early.")))
            .Should().ThrowExactly<DomainException>();

        _story.Passages.Should().BeEmpty();
        _story.CurrentWriter.Should().BeSameAs(_human);
    }

    [Fact]
    public void AddPassage_OnTurn_MovesTurnToNextWriter()
    {
        _story.AddPassage(_human.Id, Seam.Inline, Text("It was late."));

        _story.CurrentWriter.Should().BeSameAs(_ai);
    }

    [Fact]
    public void AddPassage_LastWriter_TurnWrapsToFirst()
    {
        _story.AddPassage(_human.Id, Seam.Inline, Text("It was late."));
        _story.AddPassage(_ai.Id, Seam.Paragraph, Text("Too late."));

        _story.CurrentWriter.Should().BeSameAs(_human);
        _story.AddPassage(_human.Id, Seam.Chapter, Text("Morning came.")).Number.Should().Be(3);
    }

    [Fact]
    public void AddPassage_SeveralPassages_KeepsSeamsInOrder()
    {
        _story.AddPassage(_human.Id, Seam.Inline, Text("It was late."));
        _story.AddPassage(_ai.Id, Seam.Paragraph, Text("Too late."));
        _story.AddPassage(_human.Id, Seam.Chapter, Text("Morning came."));

        _story.Passages.Select(p => p.SeamBefore).Should().Equal(Seam.Inline, Seam.Paragraph, Seam.Chapter);
    }

    [Fact]
    public void AddPassage_WriterNotInStory_Throws()
    {
        var stranger = Writer.ForUser(UserId.From(Guid.CreateVersion7()));

        FluentActions.Invoking(() => _story.AddPassage(stranger.Id, Seam.Inline, Text("Hello.")))
            .Should().ThrowExactly<DomainException>();
    }

    [Fact]
    public void AddPassage_FirstPassageNotInline_Throws()
    {
        FluentActions.Invoking(() => _story.AddPassage(_human.Id, Seam.Paragraph, Text("It was late.")))
            .Should().ThrowExactly<DomainException>();
    }

    [Fact]
    public void AddPassage_SingleWriter_WritesEveryTurn()
    {
        var solo = Story.Create("Diary", [_human]);

        solo.AddPassage(_human.Id, Seam.Inline, Text("Monday."));
        solo.AddPassage(_human.Id, Seam.Paragraph, Text("Tuesday."));

        solo.Passages.Should().HaveCount(2);
    }
}
