using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace StoryApp.Common.Domain;

/// <summary>
/// A rule of a module's domain was broken (ADR-0011).
/// Input that would be wrong in any app (null, empty text, an unknown enum value) throws a standard
/// <see cref="ArgumentException"/> instead; the API checks that shape first, so reaching it is a bug.
/// </summary>
/// <param name="code">
/// The rule's stable code, <c>&lt;module&gt;.&lt;snake_case&gt;</c>. The API sends it to the frontend, so never rename it.
/// </param>
/// <param name="message">An English description of the broken rule.</param>
public class DomainException(string code, string message) : Exception(message)
{
    /// <summary>The rule's stable code, <c>&lt;module&gt;.&lt;snake_case&gt;</c>.</summary>
    public string Code { get; } = code;

    /// <summary>Throws when <paramref name="condition"/> is true, like <see cref="ObjectDisposedException.ThrowIf(bool, object)"/>.</summary>
    [StackTraceHidden]
    public static void ThrowIf([DoesNotReturnIf(true)] bool condition, string code, string message)
    {
        if (condition)
        {
            throw new DomainException(code, message);
        }
    }
}
