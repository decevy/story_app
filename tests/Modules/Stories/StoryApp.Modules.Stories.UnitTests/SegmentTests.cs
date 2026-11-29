using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class SegmentTests
{
    [Fact]
    public void Constructor_GivenTextAndSeam_KeepsBoth()
    {
        var segment = new Segment("The door creaked.", Seam.Paragraph);

        segment.Text.Should().Be("The door creaked.");
        segment.SeamAfter.Should().Be(Seam.Paragraph);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutText_Throws(string text)
    {
        FluentActions.Invoking(() => new Segment(text, Seam.Inline)).Should().ThrowExactly<ArgumentException>();
    }

    [Fact]
    public void Constructor_NullText_Throws()
    {
        FluentActions.Invoking(() => new Segment(null!, Seam.Inline)).Should().ThrowExactly<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_UnknownSeam_Throws()
    {
        FluentActions.Invoking(() => new Segment("Text", (Seam)99)).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }
}
