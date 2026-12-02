namespace StoryApp.Common;

/// <summary>
/// The request is valid, but clashes with data that already exists, such as an email address
/// that is already in use. The host answers it with 409 Conflict. The message is English text
/// for developers and logs.
/// </summary>
public class ConflictException(string message) : Exception(message);
