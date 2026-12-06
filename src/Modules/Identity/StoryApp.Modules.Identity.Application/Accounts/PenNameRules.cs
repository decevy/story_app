using System.Text;
using System.Text.RegularExpressions;

namespace StoryApp.Modules.Identity.Application.Accounts;

/// <summary>
/// The rules of a pen name, and the pen name as it is stored. The rules are checked on the cleaned name,
/// so the API accepts what <see cref="AccountService"/> would clean up.
/// </summary>
public static partial class PenNameRules
{
    public const int MinLength = 3;
    public const int MaxLength = 40;

    /// <summary>
    /// One form per accented letter (NFC, so "é" is always one character), no spaces around the name,
    /// and single spaces inside it.
    /// </summary>
    public static string Clean(string penName)
        => RepeatedSpaces().Replace(penName.Normalize(NormalizationForm.FormC).Trim(), " ");

    /// <summary>
    /// <see cref="MinLength"/> to <see cref="MaxLength"/> characters once cleaned, starting with a letter,
    /// then letters, spaces, '.', '-' and apostrophes; no digits.
    /// </summary>
    public static bool IsValid(string penName)
    {
        var cleaned = Clean(penName);
        return cleaned.Length is >= MinLength and <= MaxLength && Allowed().IsMatch(cleaned);
    }

    [GeneratedRegex(" {2,}")]
    private static partial Regex RepeatedSpaces();

    // \p{L} letters (any script, accents included), \p{M} accents that stay separate after NFC;
    // ’ is the apostrophe phone and Mac keyboards type.
    [GeneratedRegex(@"^\p{L}[\p{L}\p{M} .'’-]*$")]
    private static partial Regex Allowed();
}
