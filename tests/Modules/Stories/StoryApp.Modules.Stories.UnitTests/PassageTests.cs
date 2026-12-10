using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class PassageTests
{
    private static readonly StoryId s_storyId = StoryId.New();

    private static readonly WriterId s_writerId = WriterId.New();

    [Fact]
    public void Create_WithSegments_KeepsSegmentsAndSeamsInOrder()
    {
        var passage = Passage.Create(s_storyId, 1, s_writerId, Seam.Chapter,
        [
            new Segment("It was late.", Seam.Inline),
            new Segment("Too late.", Seam.Paragraph),
            new Segment("Morning came.", Seam.Section),
        ]);

        passage.SeamBefore.Should().Be(Seam.Chapter);
        passage.Segments.Select(s => s.Text).Should().Equal("It was late.", "Too late.", "Morning came.");
        passage.Segments.Select(s => s.SeamAfter).Should().Equal(Seam.Inline, Seam.Paragraph, Seam.Section);
        passage.SeamAfter.Should().Be(Seam.Section);
    }

    [Fact]
    public void Create_NoSegments_Throws()
    {
        FluentActions.Invoking(() => Passage.Create(s_storyId, 1, s_writerId, Seam.Inline, [])).Should().ThrowExactly<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NumberBelowOne_Throws(int number)
    {
        FluentActions.Invoking(() => Passage.Create(s_storyId, number, s_writerId, Seam.Inline, [new Segment("Text.", Seam.Inline)]))
            .Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Create_UnknownSeamBefore_Throws()
    {
        FluentActions.Invoking(() => Passage.Create(s_storyId, 1, s_writerId, (Seam)99, [new Segment("Text.", Seam.Inline)]))
            .Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Create_InputListChangedAfterwards_PassageUnchanged()
    {
        List<Segment> segments = [new Segment("First.", Seam.Inline)];
        var passage = Passage.Create(s_storyId, 1, s_writerId, Seam.Inline, segments);

        segments.Add(new Segment("Sneaked in.", Seam.Inline));

        passage.Segments.Should().ContainSingle();
    }
}
