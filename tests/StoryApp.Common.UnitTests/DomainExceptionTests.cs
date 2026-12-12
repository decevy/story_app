using AwesomeAssertions;
using StoryApp.Common.Domain;
using Xunit;

namespace StoryApp.Common.UnitTests;

public class DomainExceptionTests
{
    [Fact]
    public void ThrowIf_ConditionTrue_ThrowsWithCodeAndMessage()
    {
        FluentActions.Invoking(() => DomainException.ThrowIf(true, "module.broken_rule", "Broken rule."))
            .Should().ThrowExactly<DomainException>()
            .Where(e => e.Code == "module.broken_rule")
            .WithMessage("Broken rule.");
    }

    [Fact]
    public void ThrowIf_ConditionFalse_DoesNotThrow()
    {
        FluentActions.Invoking(() => DomainException.ThrowIf(false, "module.broken_rule", "Broken rule.")).Should().NotThrow();
    }
}
