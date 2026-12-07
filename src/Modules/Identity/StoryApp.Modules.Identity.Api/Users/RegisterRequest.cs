using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Identity.Api.Users;

public sealed record RegisterRequest(
    [property: Required, EmailAddress, MaxLength(256)] string Email,
    [property: Required, PenName] string PenName,
    [property: Required, StringLength(128, MinimumLength = 8)] string Password);
