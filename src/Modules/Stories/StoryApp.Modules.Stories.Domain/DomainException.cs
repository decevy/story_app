using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// A rule of the story was broken, such as writing out of turn or adding a second AI writer.
/// Input that would be wrong in any app (null, empty text, an unknown enum value) throws a standard
/// <see cref="ArgumentException"/> instead; the API checks that shape first, so reaching it is a bug.
/// </summary>
public class DomainException(string message) : Exception(message)
{
    /// <summary>Throws when <paramref name="condition"/> is true, like <see cref="ObjectDisposedException.ThrowIf(bool, object)"/>.</summary>
    [StackTraceHidden]
    public static void ThrowIf([DoesNotReturnIf(true)] bool condition, string message)
    {
        if (condition)
        {
            throw new DomainException(message);
        }
    }
}
