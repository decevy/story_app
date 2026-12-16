using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Stories.Api.Stories;

/// <summary>
/// Rejects a list with a <see langword="null"/> item, such as <c>"segments": [null]</c>: the API's validation checks
/// the items that are there, but skips a missing one.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NoNullItemsAttribute() : ValidationAttribute("The {0} field cannot hold an empty item.")
{
    // Required checks presence; this attribute only checks the items of a list that is there.
    public override bool IsValid(object? value)
        => value is not IEnumerable items || items.Cast<object?>().All(item => item is not null);
}
