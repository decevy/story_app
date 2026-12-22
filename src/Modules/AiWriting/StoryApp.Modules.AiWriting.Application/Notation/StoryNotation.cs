using System.Text;
using System.Text.Json;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.AiWriting.Application.Notation;

/// <summary>
/// How the AI writer reads a story and how its answer becomes a passage, in one notation: a blank line between
/// paragraphs, a line <c>***</c> for a section, a heading per chapter, and a closing line with the seams at the edges.
/// <c>writer.md</c> explains it to the model.
/// </summary>
internal static class StoryNotation
{
    private const string SectionMarker = "***";

    /// <summary>
    /// The story as the model reads it: its title, if any, its text under a heading per chapter, and a closing line with
    /// the seam after the last passage.
    /// </summary>
    public static string FormatContext(StoryContext story)
    {
        var text = new StringBuilder();
        if (story.Title is not null)
        {
            text.Append("Title: ").Append(story.Title).Append("\n\n");
        }

        var chapter = 1;
        text.Append("# Chapter 1\n\n");
        foreach (var segment in story.Segments.SkipLast(1))
        {
            text.Append(segment.Text).Append(segment.SeamAfter switch
            {
                Seam.Inline => " ",
                Seam.Paragraph => "\n\n",
                Seam.Section => $"\n\n{SectionMarker}\n\n",
                Seam.Chapter => $"\n\n# Chapter {++chapter}\n\n",
                _ => throw new InvalidOperationException($"Unknown seam {segment.SeamAfter}."),
            });
        }

        var last = story.Segments[^1];
        var after = JsonNamingPolicy.SnakeCaseLower.ConvertName(last.SeamAfter.ToString());
        return text.Append(last.Text).Append("\n\n[after: ").Append(after).Append(']').ToString();
    }

    /// <summary>
    /// The passage in the model's <paramref name="answer"/>: one segment per paragraph. A line break without a blank line
    /// stays inside its paragraph, as a space.
    /// </summary>
    /// <remarks>
    /// Mistakes in the notation are put right, so they never fail the turn: a last line that starts with <c>[</c> is the
    /// closing line, and when it cannot be read the passage keeps the seam before and ends in a paragraph. A chapter
    /// heading inside the text becomes a section, and markers at the edges give way to the closing line.
    /// </remarks>
    /// <param name="answer">What the model wrote.</param>
    /// <param name="seamAfterStory">
    /// The seam after the last passage. After <see cref="Seam.Chapter"/> the answer's own seam before is dropped, because
    /// an ended chapter cannot be overridden.
    /// </param>
    /// <returns>The passage; <see langword="null"/> when the answer holds no text.</returns>
    public static AiPassage? ReadAnswer(string answer, Seam seamAfterStory)
    {
        var lines = answer.ReplaceLineEndings("\n").TrimEnd().Split('\n').Select(line => line.Trim()).ToList();
        (Seam? Before, Seam After) seams = (null, Seam.Paragraph);
        var lastLine = lines[^1].Trim('*', '_', '`');
        if (lastLine.StartsWith('['))
        {
            lines.RemoveAt(lines.Count - 1);
            seams = ReadClosingLine(lastLine) ?? seams;
        }

        List<StorySegment> segments = [];
        List<string> paragraph = [];
        foreach (var line in lines)
        {
            if (line.Length > 0 && line != SectionMarker && !line.StartsWith('#'))
            {
                paragraph.Add(line);
                continue;
            }

            EndParagraph();
            if (line.Length > 0 && segments.Count > 0)
                segments[^1] = segments[^1] with { SeamAfter = Seam.Section };
        }

        EndParagraph();
        if (segments.Count == 0)
            return null;

        segments[^1] = segments[^1] with { SeamAfter = seams.After };
        return new AiPassage(seamAfterStory == Seam.Chapter ? null : seams.Before, segments);

        void EndParagraph()
        {
            if (paragraph.Count == 0)
                return;
            segments.Add(new StorySegment(string.Join(' ', paragraph), Seam.Paragraph));
            paragraph.Clear();
        }
    }

    /// <summary>
    /// The seams in a closing line such as <c>[before: keep, after: inline]</c>; <see langword="null"/> when it cannot be
    /// read. <c>keep</c> is no seam before.
    /// </summary>
    private static (Seam? Before, Seam After)? ReadClosingLine(string line)
    {
        var parts = line.EndsWith(']') ? line[1..^1].Split(',') : [];
        if (parts.Length != 2)
            return null;

        var before = ReadValue(parts[0], "before");
        var after = ReadSeam(ReadValue(parts[1], "after"));
        if (after is null)
            return null;
        if (string.Equals(before, "keep", StringComparison.OrdinalIgnoreCase))
            return (null, after.Value);
        return ReadSeam(before) is { } seamBefore ? (seamBefore, after.Value) : null;
    }

    /// <summary>The value of <c>name: value</c>; <see langword="null"/> when the part is not about that name.</summary>
    private static string? ReadValue(string part, string name)
    {
        var pair = part.Split(':');
        return pair.Length == 2 && pair[0].Trim().Equals(name, StringComparison.OrdinalIgnoreCase) ? pair[1].Trim() : null;
    }

    private static Seam? ReadSeam(string? name) =>
        Enum.GetNames<Seam>().FirstOrDefault(seam => seam.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } seam
            ? Enum.Parse<Seam>(seam)
            : null;
}
