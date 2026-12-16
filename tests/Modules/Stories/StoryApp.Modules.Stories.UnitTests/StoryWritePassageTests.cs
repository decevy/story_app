using AwesomeAssertions;
using StoryApp.Common.Domain;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class StoryWritePassageTests
{
    private readonly Writer _human = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
    private readonly Writer _ai = Writer.ForAi();
    private readonly Story _story;

    public StoryWritePassageTests() => _story = Story.Create("The Lighthouse", [_human, _ai]);

    private static Segment[] Text(string text) => [new Segment(text, Seam.Inline)];

    [Fact]
    public void WritePassage_OnTurn_IsAccepted()
    {
        var passage = _story.WritePassage(_human.Id, Seam.Inline, Text("It was late."));

        passage.Number.Should().Be(1);
        passage.WriterId.Should().Be(_human.Id);
        _story.PassageCount.Should().Be(1);
    }

    [Fact]
    public void WritePassage_OutOfTurn_ThrowsAndAddsNothing()
    {
        FluentActions.Invoking(() => _story.WritePassage(_ai.Id, Seam.Inline, Text("Too early.")))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.not_your_turn");

        _story.PassageCount.Should().Be(0);
        _story.CurrentWriter.Should().BeSameAs(_human);
    }

    [Fact]
    public void WritePassage_OnTurn_MovesTurnToNextWriter()
    {
        _story.WritePassage(_human.Id, Seam.Inline, Text("It was late."));

        _story.CurrentWriter.Should().BeSameAs(_ai);
    }

    [Fact]
    public void WritePassage_LastWriter_TurnWrapsToFirst()
    {
        _story.WritePassage(_human.Id, Seam.Inline, Text("It was late."));
        _story.WritePassage(_ai.Id, Seam.Paragraph, Text("Too late."));

        _story.CurrentWriter.Should().BeSameAs(_human);
        _story.WritePassage(_human.Id, Seam.Chapter, Text("Morning came.")).Number.Should().Be(3);
    }

    [Fact]
    public void WritePassage_SeveralPassages_NumbersThemAndResolvesTheirSeams()
    {
        Passage[] passages =
        [
            _story.WritePassage(_human.Id, Seam.Inline, Text("It was late.")),
            _story.WritePassage(_ai.Id, Seam.Paragraph, Text("Too late.")),
            _story.WritePassage(_human.Id, Seam.Chapter, Text("Morning came.")),
        ];

        passages.Select(p => p.Number).Should().Equal(1, 2, 3);
        passages.Select(p => p.SeamBefore).Should().Equal(Seam.Chapter, Seam.Paragraph, Seam.Chapter);
        _story.PassageCount.Should().Be(3);
    }

    [Fact]
    public void WritePassage_WriterNotInStory_Throws()
    {
        var stranger = Writer.ForUser(UserId.From(Guid.CreateVersion7()));

        FluentActions.Invoking(() => _story.WritePassage(stranger.Id, Seam.Inline, Text("Hello.")))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.writer_not_in_story");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Seam.Inline)]
    [InlineData(Seam.Paragraph)]
    [InlineData(Seam.Chapter)]
    public void WritePassage_FirstPassage_StartsWithChapter(Seam? seamBefore)
    {
        var passage = _story.WritePassage(_human.Id, seamBefore, Text("It was late."));

        passage.SeamBefore.Should().Be(Seam.Chapter);
    }

    [Fact]
    public void WritePassage_NoSeamBefore_TakesOverSeamAfterPreviousPassage()
    {
        _story.WritePassage(_human.Id, null, [new Segment("It was late.", Seam.Inline), new Segment("Too late.", Seam.Section)]);

        _story.WritePassage(_ai.Id, null, Text("Morning came.")).SeamBefore.Should().Be(Seam.Section);
    }

    [Fact]
    public void WritePassage_SeamBefore_OverridesSeamAfterPreviousPassage()
    {
        _story.WritePassage(_human.Id, null, [new Segment("It was late.", Seam.Section)]);

        _story.WritePassage(_ai.Id, Seam.Paragraph, Text("Morning came.")).SeamBefore.Should().Be(Seam.Paragraph);
    }

    [Fact]
    public void WritePassage_ChapterSeamAfterLastSegment_IsAccepted()
    {
        _story.WritePassage(_human.Id, null, [new Segment("It was late.", Seam.Inline), new Segment("The end.", Seam.Chapter)]);

        _story.SeamAfterLastPassage.Should().Be(Seam.Chapter);
    }

    [Fact]
    public void WritePassage_EachPassage_TracksSeamAfterItsLastSegment()
    {
        _story.WritePassage(_human.Id, null, [new Segment("It was late.", Seam.Chapter)]);
        _story.WritePassage(_ai.Id, null, [new Segment("Too late.", Seam.Inline), new Segment("Morning came.", Seam.Paragraph)]);

        _story.SeamAfterLastPassage.Should().Be(Seam.Paragraph);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void WritePassage_ChapterSeamInsidePassage_ThrowsAndAddsNothing(int chapterAt)
    {
        Segment[] segments = [new("It was late.", Seam.Inline), new("Too late.", Seam.Inline), new("Morning came.", Seam.Inline)];
        segments[chapterAt] = new Segment(segments[chapterAt].Text, Seam.Chapter);

        FluentActions.Invoking(() => _story.WritePassage(_human.Id, null, segments))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.chapter_inside_passage");

        _story.PassageCount.Should().Be(0);
        _story.SeamAfterLastPassage.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Seam.Chapter)]
    public void WritePassage_PreviousPassageEndsChapter_OpensNewChapter(Seam? seamBefore)
    {
        _story.WritePassage(_human.Id, null, [new Segment("The end.", Seam.Chapter)]);

        _story.WritePassage(_ai.Id, seamBefore, Text("Morning came.")).SeamBefore.Should().Be(Seam.Chapter);
    }

    [Theory]
    [InlineData(Seam.Inline)]
    [InlineData(Seam.Paragraph)]
    [InlineData(Seam.Section)]
    public void WritePassage_OverridesChapterEndingOfPreviousPassage_ThrowsAndAddsNothing(Seam seamBefore)
    {
        _story.WritePassage(_human.Id, null, [new Segment("The end.", Seam.Chapter)]);

        FluentActions.Invoking(() => _story.WritePassage(_ai.Id, seamBefore, Text("Morning came.")))
            .Should().ThrowExactly<DomainException>().Where(e => e.Code == "stories.chapter_ending_overridden");

        _story.PassageCount.Should().Be(1);
        _story.SeamAfterLastPassage.Should().Be(Seam.Chapter);
        _story.CurrentWriter.Should().BeSameAs(_ai);
    }

    [Theory]
    [InlineData(Seam.Section)]
    [InlineData(Seam.Chapter)]
    public void WritePassage_UnknownSeamBefore_ThrowsWhateverThePreviousSeam(Seam previousSeamAfter)
    {
        _story.WritePassage(_human.Id, null, [new Segment("It was late.", previousSeamAfter)]);

        FluentActions.Invoking(() => _story.WritePassage(_ai.Id, (Seam)99, Text("Morning came.")))
            .Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void WritePassage_UnknownSeamBefore_ThrowsTheSameOnTurnAndOutOfTurn()
    {
        FluentActions.Invoking(() => _story.WritePassage(_human.Id, (Seam)99, Text("On turn.")))
            .Should().ThrowExactly<ArgumentOutOfRangeException>();
        FluentActions.Invoking(() => _story.WritePassage(_ai.Id, (Seam)99, Text("Out of turn.")))
            .Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void WritePassage_NoSegments_ThrowsTheSameOnTurnAndOutOfTurn()
    {
        FluentActions.Invoking(() => _story.WritePassage(_human.Id, null, []))
            .Should().ThrowExactly<ArgumentException>();
        FluentActions.Invoking(() => _story.WritePassage(_ai.Id, null, []))
            .Should().ThrowExactly<ArgumentException>();
    }

    [Fact]
    public void WritePassage_SingleWriter_WritesEveryTurn()
    {
        var solo = Story.Create("Diary", [_human]);

        solo.WritePassage(_human.Id, Seam.Inline, Text("Monday."));
        solo.WritePassage(_human.Id, Seam.Paragraph, Text("Tuesday."));

        solo.PassageCount.Should().Be(2);
    }
}
