using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Identity.Api.Sessions;

/// <summary>
/// Only presence and a maximum length are checked: anything else is a wrong email or password (401), so a stricter
/// password rule later never locks out existing users. The maximum keeps huge passwords from being hashed.
/// </summary>
public sealed record LoginRequest(
    [property: Required, MaxLength(256)] string Email,
    [property: Required, MaxLength(128)] string Password);
