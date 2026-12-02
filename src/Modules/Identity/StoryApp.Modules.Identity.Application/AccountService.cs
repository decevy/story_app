using System.Text;
using System.Text.RegularExpressions;
using StoryApp.Modules.Identity.Application.Ids;

namespace StoryApp.Modules.Identity.Application;

/// <summary>
/// The account itself: creating one (and later, changing it). Signing in and out lives in a separate service.
/// </summary>
public sealed partial class AccountService(IUserAccounts accounts)
{
    /// <summary>
    /// Creates an account. The API has already checked the shape of the input; the pen name is
    /// cleaned up here, so it is stored the same way however it was typed.
    /// </summary>
    public Task<UserId> RegisterAsync(string email, string penName, string password, CancellationToken cancellationToken)
        => accounts.CreateAsync(email, CleanPenName(penName), password, cancellationToken);

    /// <summary>
    /// One form per accented letter (NFC, so "é" is always one character), no spaces around the name,
    /// and single spaces inside it.
    /// </summary>
    private static string CleanPenName(string penName)
        => RepeatedSpaces().Replace(penName.Normalize(NormalizationForm.FormC).Trim(), " ");

    [GeneratedRegex(" {2,}")]
    private static partial Regex RepeatedSpaces();
}
