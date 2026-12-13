namespace StoryApp.Modules.Stories.Domain;

/// <summary>
/// Every code the Stories module sends to the frontend: those of broken domain rules and those of expected outcomes.
/// Each constant is named after its code. The codes are a contract with the frontend: never rename a value.
/// </summary>
public static class StoriesCodes
{
    // Which stories a user can see.
    public const string StoryNotFound = "stories.story_not_found";

    // Who may write in a story.
    public const string TooManyAiWriters = "stories.too_many_ai_writers";
    public const string NoHumanWriter = "stories.no_human_writer";
    public const string UserAlreadyWriter = "stories.user_already_writer";

    // Whose turn it is.
    public const string WriterNotInStory = "stories.writer_not_in_story";
    public const string NotYourTurn = "stories.not_your_turn";

    // Where chapters start and end.
    public const string ChapterInsidePassage = "stories.chapter_inside_passage";
    public const string ChapterEndingOverridden = "stories.chapter_ending_overridden";

    // Storing passages.
    public const string PassageAlreadyWritten = "stories.passage_already_written";
}
