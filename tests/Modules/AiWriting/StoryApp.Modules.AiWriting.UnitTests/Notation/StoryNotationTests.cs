using AwesomeAssertions;
using StoryApp.Modules.AiWriting.Application.Notation;
using StoryApp.Modules.Stories.PublicApi;
using Xunit;

namespace StoryApp.Modules.AiWriting.UnitTests.Notation;

public sealed class StoryNotationTests
{
    [Fact]
    public void FormatContext_WithTitle_PutsTheTitleAboveTheFirstChapter()
    {
        var story = new StoryContext("The Lighthouse Keeper", 1, [new StorySegment("The lamp went out.", Seam.Paragraph)]);

        StoryNotation.FormatContext(story).Should().Be(
            "Title: The Lighthouse Keeper\n\n# Chapter 1\n\nThe lamp went out.\n\n[after: paragraph]");
    }

    [Fact]
    public void FormatContext_WithoutTitle_StartsWithTheFirstChapter()
    {
        var story = new StoryContext(null, 1, [new StorySegment("The lamp went out.", Seam.Paragraph)]);

        StoryNotation.FormatContext(story).Should().Be("# Chapter 1\n\nThe lamp went out.\n\n[after: paragraph]");
    }

    [Theory]
    [InlineData(Seam.Inline, "The lamp went out. Nobody came.")]
    [InlineData(Seam.Paragraph, "The lamp went out.\n\nNobody came.")]
    [InlineData(Seam.Section, "The lamp went out.\n\n***\n\nNobody came.")]
    [InlineData(Seam.Chapter, "The lamp went out.\n\n# Chapter 2\n\nNobody came.")]
    public void FormatContext_SeamBetweenSegments_IsWrittenInTheNotation(Seam seam, string text)
    {
        var story = new StoryContext(null, 2, [
            new StorySegment("The lamp went out.", seam),
            new StorySegment("Nobody came.", Seam.Paragraph),
        ]);

        StoryNotation.FormatContext(story).Should().Be($"# Chapter 1\n\n{text}\n\n[after: paragraph]");
    }

    [Fact]
    public void FormatContext_SeveralChapters_AreNumberedInOrder()
    {
        var story = new StoryContext(null, 3, [
            new StorySegment("One.", Seam.Chapter),
            new StorySegment("Two.", Seam.Chapter),
            new StorySegment("Three.", Seam.Paragraph),
        ]);

        StoryNotation.FormatContext(story).Should().Be(
            "# Chapter 1\n\nOne.\n\n# Chapter 2\n\nTwo.\n\n# Chapter 3\n\nThree.\n\n[after: paragraph]");
    }

    [Theory]
    [InlineData(Seam.Inline, "[after: inline]")]
    [InlineData(Seam.Paragraph, "[after: paragraph]")]
    [InlineData(Seam.Section, "[after: section]")]
    [InlineData(Seam.Chapter, "[after: chapter]")]
    public void FormatContext_SeamAfterTheLastPassage_IsOnlyInTheClosingLine(Seam seam, string closingLine)
    {
        var story = new StoryContext(null, 1, [new StorySegment("The lamp went out.", seam)]);

        StoryNotation.FormatContext(story).Should().Be($"# Chapter 1\n\nThe lamp went out.\n\n{closingLine}");
    }

    [Fact]
    public void ReadAnswer_Paragraphs_BecomeSegmentsThatEachEndAParagraphAndKeepTheSeamBefore()
    {
        var passage = StoryNotation.ReadAnswer("Footsteps on the stairs.\n\nThe keeper did not turn around.", Seam.Paragraph);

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
        var passage = StoryNotation.ReadAnswer(answer, Seam.Paragraph);

        passage!.Segments.Select(s => s.Text).Should().Equal("Footsteps on the stairs.", "The keeper did not turn around.");
    }

    [Theory]
    [InlineData("Footsteps on the stairs,\nslow and heavy.")]
    [InlineData("Footsteps on the stairs,\r\nslow and heavy.")]
    public void ReadAnswer_LineBreakWithoutBlankLine_StaysInTheParagraph(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer, Seam.Paragraph);

        passage!.Segments.Should().Equal(new StorySegment("Footsteps on the stairs, slow and heavy.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n\n \t ")]
    [InlineData("[before: keep, after: paragraph]")]
    [InlineData("**[before: keep, after: paragraph]**")]
    [InlineData("# Chapter 3\n\n***\n\n[before: keep, after: paragraph]")]
    public void ReadAnswer_NoText_IsNull(string answer)
    {
        StoryNotation.ReadAnswer(answer, Seam.Paragraph).Should().BeNull();
    }

    [Fact]
    public void ReadAnswer_SectionMarker_EndsTheSegmentBeforeItInASection()
    {
        var passage = StoryNotation.ReadAnswer("The keeper slept.\n\n***\n\nMorning came.\n\nIt rained.", Seam.Paragraph);

        passage!.Segments.Should().Equal(
            new StorySegment("The keeper slept.", Seam.Section),
            new StorySegment("Morning came.", Seam.Paragraph),
            new StorySegment("It rained.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("keep", null)]
    [InlineData("inline", Seam.Inline)]
    [InlineData("paragraph", Seam.Paragraph)]
    [InlineData("section", Seam.Section)]
    [InlineData("chapter", Seam.Chapter)]
    public void ReadAnswer_BeforeInTheClosingLine_IsTheSeamBefore(string before, Seam? expected)
    {
        var passage = StoryNotation.ReadAnswer($"Morning came.\n\n[before: {before}, after: paragraph]", Seam.Section);

        passage!.SeamBefore.Should().Be(expected);
        passage.Segments.Should().Equal(new StorySegment("Morning came.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("inline", Seam.Inline)]
    [InlineData("paragraph", Seam.Paragraph)]
    [InlineData("section", Seam.Section)]
    [InlineData("chapter", Seam.Chapter)]
    public void ReadAnswer_AfterInTheClosingLine_IsTheSeamOfTheLastSegment(string after, Seam expected)
    {
        var passage = StoryNotation.ReadAnswer($"Morning came.\n\nIt rained.\n\n[before: keep, after: {after}]", Seam.Paragraph);

        passage!.Segments.Should().Equal(
            new StorySegment("Morning came.", Seam.Paragraph),
            new StorySegment("It rained.", expected));
    }

    [Theory]
    [InlineData("Morning came.\n[before: inline, after: section]")]
    [InlineData("Morning came. [before: inline, after: section]")]
    [InlineData("Morning came.\r\n\r\n[Before:Inline,After: Section ]\r\n")]
    [InlineData("Morning came.\n\n`[before: inline, after: section]`")]
    [InlineData("Morning came.\n\n**[before: inline, after: section]**")]
    [InlineData("Morning came.\n\n*[before: inline, after: section]*")]
    [InlineData("Morning came.\n\n```\n[before: inline, after: section]\n```")]
    [InlineData("Morning came.\n\n[before: inline,\nafter: section]")]
    [InlineData("[before: inline, after: section]\n\nMorning came.")]
    [InlineData("[after: paragraph]\n\nMorning came.\n\n[before: inline, after: section]")]
    public void ReadAnswer_UntidyClosingLine_IsStillReadAndLeftOutOfTheText(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer, Seam.Paragraph);

        passage!.SeamBefore.Should().Be(Seam.Inline);
        passage.Segments.Should().Equal(new StorySegment("Morning came.", Seam.Section));
    }

    [Theory]
    [InlineData("Morning came.")]
    [InlineData("Morning came.\n\n[before: scene, after: chapter]")]
    [InlineData("Morning came.\n\n[before: section, after: keep]")]
    [InlineData("Morning came.\n\n[after: chapter]")]
    [InlineData("Morning came.\n\n[before: section]")]
    [InlineData("Morning came.\n\n[before: section, after: chap")]
    [InlineData("Morning came.\n\n[before")]
    [InlineData("Morning came.\n\n[before section, after chapter]")]
    public void ReadAnswer_MissingOrUnreadableClosingLine_IsKeepAndParagraph(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer, Seam.Section);

        passage!.SeamBefore.Should().BeNull();
        passage.Segments.Should().Equal(new StorySegment("Morning came.", Seam.Paragraph));
    }

    [Theory]
    [InlineData("The keeper slept.\n\n# Chapter 3\n\nMorning came.")]
    [InlineData("The keeper slept.\n\n## Hoofdstuk 3: De ochtend\n\nMorning came.")]
    [InlineData("The keeper slept.\n# Chapter 3\nMorning came.")]
    [InlineData("The keeper slept.\n\n#Chapter 3\n\nMorning came.")]
    [InlineData("The keeper slept.\n\n**Chapter 3**\n\nMorning came.")]
    [InlineData("The keeper slept.\n\n**# Chapter 3**\n\nMorning came.")]
    [InlineData("The keeper slept.\r\n***\r\nMorning came.")]
    [InlineData("The keeper slept.\n\n* * *\n\nMorning came.")]
    [InlineData("The keeper slept.\n\n---\n\nMorning came.")]
    [InlineData("The keeper slept.\n\n***\n\n# Chapter 3\n\nMorning came.")]
    public void ReadAnswer_ChapterMarkerInsideTheTextOrUntidyMarker_IsASection(string answer)
    {
        var passage = StoryNotation.ReadAnswer(answer, Seam.Paragraph);

        passage!.Segments.Should().Equal(
            new StorySegment("The keeper slept.", Seam.Section),
            new StorySegment("Morning came.", Seam.Paragraph));
    }

    [Fact]
    public void ReadAnswer_MarkersAtTheEdges_GiveWayToTheClosingLine()
    {
        var passage = StoryNotation.ReadAnswer(
            "# Chapter 3\n\nMorning came.\n\n***\n\n[before: keep, after: inline]", Seam.Paragraph);

        passage!.SeamBefore.Should().BeNull();
        passage.Segments.Should().Equal(new StorySegment("Morning came.", Seam.Inline));
    }

    [Theory]
    [InlineData("inline")]
    [InlineData("paragraph")]
    [InlineData("section")]
    [InlineData("chapter")]
    public void ReadAnswer_BeforeAfterAnEndedChapter_IsDropped(string before)
    {
        var passage = StoryNotation.ReadAnswer($"Morning came.\n\n[before: {before}, after: paragraph]", Seam.Chapter);

        passage!.SeamBefore.Should().BeNull();
    }
}
