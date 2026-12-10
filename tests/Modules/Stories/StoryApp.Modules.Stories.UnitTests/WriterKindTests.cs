using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class WriterKindTests
{
    [Fact]
    public void Names_AreStored_StayFixed()
    {
        Enum.GetNames<WriterKind>().Should().BeEquivalentTo("Human", "Ai");
    }
}
