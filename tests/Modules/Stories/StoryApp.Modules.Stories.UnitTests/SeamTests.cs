using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class SeamTests
{
    [Fact]
    public void Values_AreStored_StayFixed()
    {
        ((int)Seam.Inline).Should().Be(0);
        ((int)Seam.Paragraph).Should().Be(1);
        ((int)Seam.Section).Should().Be(2);
        ((int)Seam.MajorSection).Should().Be(3);
        ((int)Seam.Chapter).Should().Be(4);
    }
}
