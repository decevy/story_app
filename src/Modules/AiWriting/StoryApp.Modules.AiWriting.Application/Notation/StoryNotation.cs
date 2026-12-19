using System.Text;
using System.Text.RegularExpressions;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.AiWriting.Application.Notation;

/// <summary>
/// How the AI writer reads a story and how its answer becomes a passage: plain prose, with a blank line between
/// paragraphs.
/// </summary>
internal static partial class StoryNotation
{
    /// <summary>The story as the model reads it: its title, if any, and then its text as one running text.</summary>
    public static string FormatContext(StoryContext story)
    {
        var text = new StringBuilder();
        if (story.Title is not null)
        {
            text.Append("Title: ").Append(story.Title).Append("\n\n");
        }

        foreach (var (index, segment) in story.Segments.Index())
        {
            text.Append(segment.Text);
            if (index < story.Segments.Count - 1)
            {
                text.Append(segment.SeamAfter == Seam.Inline ? " " : "\n\n");
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The passage in the model's <paramref name="answer"/>: one segment per paragraph, each ending in a paragraph seam,
    /// joined to the text before with the seam the previous writer left. A line break without a blank line stays inside
    /// its paragraph, as a space.
    /// </summary>
    /// <returns>The passage; <see langword="null"/> when the answer holds no text.</returns>
    public static AiPassage? ReadAnswer(string answer)
    {
        StorySegment[] paragraphs = [.. BlankLine().Split(answer)
            .Select(paragraph => LineBreak().Replace(paragraph.Trim(), " "))
            .Where(paragraph => paragraph.Length > 0)
            .Select(paragraph => new StorySegment(paragraph, Seam.Paragraph))];

        return paragraphs.Length == 0 ? null : new AiPassage(SeamBefore: null, paragraphs);
    }

    [GeneratedRegex(@"\n[ \t\r]*\n")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"[ \t]*\r?\n[ \t]*")]
    private static partial Regex LineBreak();
}
