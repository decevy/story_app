using AwesomeAssertions;
using StoryApp.Modules.Stories.Domain;
using Xunit;

namespace StoryApp.Modules.Stories.UnitTests;

public class DomainExceptionTests
{
    [Fact]
    public void ThrowIf_ConditionTrue_ThrowsWithMessage()
    {
        FluentActions.Invoking(() => DomainException.ThrowIf(true, "Broken rule."))
            .Should().ThrowExactly<DomainException>().WithMessage("Broken rule.");
    }

    [Fact]
    public void ThrowIf_ConditionFalse_DoesNotThrow()
    {
        FluentActions.Invoking(() => DomainException.ThrowIf(false, "Broken rule.")).Should().NotThrow();
    }
}
