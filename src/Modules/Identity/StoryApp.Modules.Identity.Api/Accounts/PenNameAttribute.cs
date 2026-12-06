using System.ComponentModel.DataAnnotations;
using StoryApp.Modules.Identity.Application.Accounts;

namespace StoryApp.Modules.Identity.Api.Accounts;

/// <summary>Checks a pen name against <see cref="PenNameRules.IsValid"/>, for the API's validation.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PenNameAttribute()
    : ValidationAttribute($"A pen name has {PenNameRules.MinLength} to {PenNameRules.MaxLength} characters, starts with a letter and holds only letters, spaces, '.', '-' and apostrophes.")
{
    // Required checks presence; this attribute only checks the shape of a name that is there.
    public override bool IsValid(object? value)
        => value is string penName ? PenNameRules.IsValid(penName) : value is null;
}
