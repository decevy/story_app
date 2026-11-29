using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain.Ids;
using Vogen;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class IdTests
{
    [Fact]
    public void New_CalledTwice_ReturnsDifferentIds()
    {
        StoryId.New().Should().NotBe(StoryId.New());
    }

    [Fact]
    public void New_Always_ReturnsVersion7Guid()
    {
        StoryId.New().Value.Version.Should().Be(7);
        WriterId.New().Value.Version.Should().Be(7);
        PassageId.New().Value.Version.Should().Be(7);
    }

    [Fact]
    public void From_SameGuid_ReturnsEqualIds()
    {
        var guid = Guid.CreateVersion7();

        StoryId.From(guid).Should().Be(StoryId.From(guid));
    }

    [Fact]
    public void From_EmptyGuid_Throws()
    {
        FluentActions.Invoking(() => StoryId.From(Guid.Empty)).Should().Throw<ValueObjectValidationException>();
        FluentActions.Invoking(() => WriterId.From(Guid.Empty)).Should().Throw<ValueObjectValidationException>();
        FluentActions.Invoking(() => PassageId.From(Guid.Empty)).Should().Throw<ValueObjectValidationException>();
        FluentActions.Invoking(() => UserId.From(Guid.Empty)).Should().Throw<ValueObjectValidationException>();
    }
}
