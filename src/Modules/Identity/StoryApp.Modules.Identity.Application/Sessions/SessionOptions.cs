using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.Identity.Application.Sessions;

/// <summary>Settings for sessions, from the configuration section <see cref="Section"/>.</summary>
public sealed class SessionOptions
{
    public const string Section = "Identity:Sessions";

    /// <summary>How long a session lasts from its start.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan Lifetime { get; init; }
}
