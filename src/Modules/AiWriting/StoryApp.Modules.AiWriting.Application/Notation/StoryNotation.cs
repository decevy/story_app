using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.AiWriting.Application.Notation;

/// <summary>
/// How the AI writer reads a story and how its answer becomes a passage, in one notation: a blank line between
/// paragraphs, a line <c>***</c> for a section, a heading per chapter, and a closing line with the seams at the edges.
/// <c>writer.md</c> explains it to the model.
/// </summary>
internal static partial class StoryNotation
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
    /// Mistakes in the notation are put right, so they never fail the turn: without a readable closing line the passage
    /// keeps the seam before and ends in a paragraph, a chapter heading inside the text becomes a section, and markers at
    /// the edges give way to the closing line.
    /// </remarks>
    /// <param name="answer">What the model wrote.</param>
    /// <param name="seamAfterStory">
    /// The seam after the last passage. After <see cref="Seam.Chapter"/> the answer's own seam before is dropped, because
    /// an ended chapter cannot be overridden.
    /// </param>
    /// <returns>The passage; <see langword="null"/> when the answer holds no text.</returns>
    public static AiPassage? ReadAnswer(string answer, Seam seamAfterStory)
    {
        var closingLine = ReadableClosingLine().Match(ClosingLine().Matches(answer).LastOrDefault()?.Value ?? "");
        var text = SectionOrChapterLine().Replace(CodeFence().Replace(ClosingLine().Replace(answer, ""), ""), $"\n\n{SectionMarker}\n\n");

        List<StorySegment> segments = [];
        foreach (var block in BlankLine().Split(text).Select(block => LineBreak().Replace(block.Trim(), " ")))
        {
            if (block == SectionMarker)
            {
                if (segments.Count > 0)
                    segments[^1] = segments[^1] with { SeamAfter = Seam.Section };
            }
            else if (block.Length > 0)
            {
                segments.Add(new StorySegment(block, Seam.Paragraph));
            }
        }

        if (segments.Count == 0)
            return null;

        segments[^1] = segments[^1] with { SeamAfter = ReadSeam(closingLine.Groups["after"]) ?? Seam.Paragraph };
        return new AiPassage(seamAfterStory == Seam.Chapter ? null : ReadSeam(closingLine.Groups["before"]), segments);
    }

    /// <summary>The seam a closing line names; <see langword="null"/> for <c>keep</c> or when there is none.</summary>
    private static Seam? ReadSeam(Group name) => Enum.TryParse<Seam>(name.Value, ignoreCase: true, out var seam) ? seam : null;

    // Anything that starts like a closing line, wherever it stands and with any Markdown around it, so that a wrong one
    // does not end up in the story. It may be wrapped after its comma.
    [GeneratedRegex(@"[`*_]*\[[ \t]*(before|after)\b[^\]\r\n]*((?<=,[ \t]*)\s+after\b[^\]\r\n]*)?\]?[`*_]*", RegexOptions.IgnoreCase)]
    private static partial Regex ClosingLine();

    [GeneratedRegex(
        @"\[\s*before\s*:\s*(?<before>keep|inline|paragraph|section|chapter)\s*,\s*after\s*:\s*(?<after>inline|paragraph|section|chapter)\s*\]",
        RegexOptions.IgnoreCase)]
    private static partial Regex ReadableClosingLine();

    [GeneratedRegex(@"^[ \t]*```[^\r\n]*", RegexOptions.Multiline)]
    private static partial Regex CodeFence();

    // Also the other ways a model writes them in Markdown: "* * *", "---", "**Chapter 3**".
    [GeneratedRegex(
        @"^[ \t]*(([*_-][ \t]*){3,}|[*_]*#[^\r\n]*|[*_]+chapter[ \t]+\d[^\r\n]*)\r?$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SectionOrChapterLine();

    [GeneratedRegex(@"\n[ \t\r]*\n")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"[ \t]*\r?\n[ \t]*")]
    private static partial Regex LineBreak();
}
