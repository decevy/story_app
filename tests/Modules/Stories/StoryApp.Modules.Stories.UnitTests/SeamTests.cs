using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class SeamTests
{
    [Fact]
    public void Names_AreStored_StayFixed()
    {
        Enum.GetNames<Seam>().Should().BeEquivalentTo("Inline", "Paragraph", "Section", "Chapter");
    }
}
