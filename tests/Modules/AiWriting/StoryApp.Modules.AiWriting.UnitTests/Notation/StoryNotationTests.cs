using AwesomeAssertions;
using StoryApp.Modules.AiWriting.Application.Notation;
using StoryApp.Modules.Stories.PublicApi;
using Xunit;

namespace StoryApp.Modules.AiWriting.UnitTests.Notation;

public sealed class StoryNotationTests
{
    [Fact]
    public void FormatContext_WithTitle_PutsTheTitleAboveTheText()
    {
        var story = new StoryContext("The Lighthouse Keeper", 1, [new StorySegment("The lamp went out.", Seam.Paragraph)]);

        StoryNotation.FormatContext(story).Should().Be("Title: The Lighthouse Keeper\n\nThe lamp went out.");
    }

    [Fact]
    public void FormatContext_WithoutTitle_IsOnlyTheText()
    {
        var story = new StoryContext(null, 1, [new StorySegment("The lamp went out.", Seam.Paragraph)]);

        StoryNotation.FormatContext(story).Should().Be("The lamp went out.");
    }

    [Fact]
    public void FormatContext_InlineSeam_RunsOnInTheSameParagraph()
    {
        var story = new StoryContext(null, 2, [
            new StorySegment("The lamp went out", Seam.Inline),
            new StorySegment("at midnight.", Seam.Paragraph),
        ]);

        StoryNotation.FormatContext(story).Should().Be("The lamp went out at midnight.");
    }

    [Theory]
    [InlineData(Seam.Paragraph)]
    [InlineData(Seam.Section)]
    [InlineData(Seam.Chapter)]
    public void FormatContext_AnyOtherSeam_IsABlankLine(Seam seam)
    {
        var story = new StoryContext(null, 2, [
            new StorySegment("The lamp went out.", seam),
            new StorySegment("Nobody came.", Seam.Paragraph),
        ]);

        StoryNotation.FormatContext(story).Should().Be("The lamp went out.\n\nNobody came.");
    }

    [Fact]
    public void ReadAnswer_Paragraphs_BecomeSegmentsThatEachEndAParagraphAndKeepTheSeamBefore()
    {
        var passage = StoryNotation.ReadAnswer("Footsteps on the stairs.\n\nThe keeper did not turn around.");

        passage.Should().NotBeNull();
        passage.SeamBefore.Should().BeNull();
        passage.Segments.Should().Equal(
            new StorySegment("Footsteps on the stairs.", Seam.Paragraph),
            new StorySegment("The keeper did not turn around.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("Footsteps on the stairs.\r\n\r\nThe keeper did not turn around.")]
    [InlineData("\n\n  Footsteps on the stairs.  \n \t\n\n\nThe keeper did not turn around.\n")]
    public void ReadAnswer_LooseWhitespaceAndWindowsLineEnds_GiveTheSameParagraphs(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer);

        passage!.Segments.Select(s => s.Text).Should().Equal("Footsteps on the stairs.", "The keeper did not turn around.");
    }

    [Theory]
    [InlineData("Footsteps on the stairs,\nslow and heavy.")]
    [InlineData("Footsteps on the stairs,\r\nslow and heavy.")]
    public void ReadAnswer_LineBreakWithoutBlankLine_StaysInTheParagraph(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer);

        passage!.Segments.Should().Equal(new StorySegment("Footsteps on the stairs, slow and heavy.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n\n \t ")]
    public void ReadAnswer_NoText_IsNull(string answer)
    {
        StoryNotation.ReadAnswer(answer).Should().BeNull();
    }
}
