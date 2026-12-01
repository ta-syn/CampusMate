using System;
using System.Collections.Generic;
using System.Text;

namespace CampusMate.Services;

public enum MarkdownInlineKind
{
    Plain = 0,
    Bold = 1,
    Italic = 2,
    BoldItalic = 3,
    InlineCode = 4
}

public sealed record MarkdownInlineSpan(MarkdownInlineKind Kind, string Text);

public abstract record MarkdownBlock;

public sealed record MarkdownHeadingBlock(int Level, IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownParagraphBlock(IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownChecklistBlock(bool IsChecked, IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownBulletBlock(IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownNumberedBlock(string NumberLabel, IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownQuoteBlock(IReadOnlyList<MarkdownInlineSpan> Inlines) : MarkdownBlock;

public sealed record MarkdownCodeBlock(string Language, string Code) : MarkdownBlock;

public sealed record MarkdownHorizontalRuleBlock() : MarkdownBlock;

/// <summary>
/// Linear-time O(N), zero-dependency Markdown block and inline parser supporting headings (#-###),
/// checklists (- [ ] / - [x]), bullet/numbered lists, fenced code blocks, blockquotes, horizontal rules,
/// **bold**, *italic*, and `inline code`.
/// </summary>
public static class MarkdownBlockParser
{
    public static IReadOnlyList<MarkdownBlock> Parse(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return Array.Empty<MarkdownBlock>();
        }

        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var blocks = new List<MarkdownBlock>();
        var paragraphBuffer = new List<string>();
        var inCodeFence = false;
        var codeFenceLang = string.Empty;
        var codeBuilder = new StringBuilder();

        void FlushParagraph()
        {
            if (paragraphBuffer.Count == 0)
            {
                return;
            }

            var joined = string.Join(" ", paragraphBuffer).Trim();
            paragraphBuffer.Clear();
            if (joined.Length > 0)
            {
                blocks.Add(new MarkdownParagraphBlock(ParseInlines(joined)));
            }
        }

        foreach (var rawLine in lines)
        {
            var trimmed = rawLine.Trim();

            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                if (!inCodeFence)
                {
                    FlushParagraph();
                    inCodeFence = true;
                    codeFenceLang = trimmed.Length > 3 ? trimmed[3..].Trim() : string.Empty;
                    codeBuilder.Clear();
                }
                else
                {
                    blocks.Add(new MarkdownCodeBlock(codeFenceLang, codeBuilder.ToString().TrimEnd('\n')));
                    inCodeFence = false;
                    codeFenceLang = string.Empty;
                    codeBuilder.Clear();
                }

                continue;
            }

            if (inCodeFence)
            {
                if (codeBuilder.Length > 0)
                {
                    codeBuilder.Append('\n');
                }

                codeBuilder.Append(rawLine);
                continue;
            }

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                FlushParagraph();
                continue;
            }

            if (trimmed is "---" or "***" or "___")
            {
                FlushParagraph();
                blocks.Add(new MarkdownHorizontalRuleBlock());
                continue;
            }

            var headingLevel = CountHeadingLevel(trimmed);
            if (headingLevel > 0)
            {
                FlushParagraph();
                var text = trimmed[headingLevel..].Trim();
                blocks.Add(new MarkdownHeadingBlock(headingLevel, ParseInlines(text)));
                continue;
            }

            if (TryParseChecklist(trimmed, out var isChecked, out var checkText))
            {
                FlushParagraph();
                blocks.Add(new MarkdownChecklistBlock(isChecked, ParseInlines(checkText)));
                continue;
            }

            if ((trimmed.StartsWith("- ", StringComparison.Ordinal) ||
                 trimmed.StartsWith("* ", StringComparison.Ordinal)) &&
                trimmed.Length > 2)
            {
                FlushParagraph();
                blocks.Add(new MarkdownBulletBlock(ParseInlines(trimmed[2..].Trim())));
                continue;
            }

            if (TryParseNumberedList(trimmed, out var numLabel, out var itemText))
            {
                FlushParagraph();
                blocks.Add(new MarkdownNumberedBlock(numLabel, ParseInlines(itemText)));
                continue;
            }

            if (trimmed.StartsWith("> ", StringComparison.Ordinal) || trimmed == ">")
            {
                FlushParagraph();
                var quoteText = trimmed.Length > 2 ? trimmed[2..].Trim() : string.Empty;
                blocks.Add(new MarkdownQuoteBlock(ParseInlines(quoteText)));
                continue;
            }

            paragraphBuffer.Add(trimmed);
        }

        if (inCodeFence)
        {
            blocks.Add(new MarkdownCodeBlock(codeFenceLang, codeBuilder.ToString().TrimEnd('\n')));
        }

        FlushParagraph();
        return blocks;
    }

    public static IReadOnlyList<MarkdownInlineSpan> ParseInlines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<MarkdownInlineSpan>();
        }

        var spans = new List<MarkdownInlineSpan>();
        var plain = new StringBuilder();
        var i = 0;

        void FlushPlain()
        {
            if (plain.Length > 0)
            {
                spans.Add(new MarkdownInlineSpan(MarkdownInlineKind.Plain, plain.ToString()));
                plain.Clear();
            }
        }

        while (i < text.Length)
        {
            // Inline code `...`
            if (text[i] == '`')
            {
                var close = text.IndexOf('`', i + 1);
                if (close > i + 1)
                {
                    FlushPlain();
                    spans.Add(new MarkdownInlineSpan(MarkdownInlineKind.InlineCode, text.Substring(i + 1, close - i - 1)));
                    i = close + 1;
                    continue;
                }
            }

            // Bold+Italic ***...***
            if (i + 2 < text.Length && text[i] == '*' && text[i + 1] == '*' && text[i + 2] == '*')
            {
                var close = text.IndexOf("***", i + 3, StringComparison.Ordinal);
                if (close > i + 3)
                {
                    FlushPlain();
                    spans.Add(new MarkdownInlineSpan(MarkdownInlineKind.BoldItalic, text.Substring(i + 3, close - i - 3)));
                    i = close + 3;
                    continue;
                }
            }

            // Bold **...**
            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                var close = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (close > i + 2)
                {
                    FlushPlain();
                    spans.Add(new MarkdownInlineSpan(MarkdownInlineKind.Bold, text.Substring(i + 2, close - i - 2)));
                    i = close + 2;
                    continue;
                }
            }

            // Italic *...*
            if (text[i] == '*')
            {
                var close = text.IndexOf('*', i + 1);
                if (close > i + 1 && !char.IsWhiteSpace(text[i + 1]))
                {
                    FlushPlain();
                    spans.Add(new MarkdownInlineSpan(MarkdownInlineKind.Italic, text.Substring(i + 1, close - i - 1)));
                    i = close + 1;
                    continue;
                }
            }

            plain.Append(text[i]);
            i++;
        }

        FlushPlain();
        return spans;
    }

    private static int CountHeadingLevel(string trimmedLine)
    {
        var count = 0;
        while (count < trimmedLine.Length && count < 4 && trimmedLine[count] == '#')
        {
            count++;
        }

        return count is >= 1 and <= 3 && trimmedLine.Length > count && trimmedLine[count] == ' '
            ? count
            : 0;
    }

    private static bool TryParseChecklist(string trimmedLine, out bool isChecked, out string content)
    {
        if (trimmedLine.StartsWith("- [ ] ", StringComparison.Ordinal) ||
            trimmedLine.StartsWith("* [ ] ", StringComparison.Ordinal))
        {
            isChecked = false;
            content = trimmedLine[6..].Trim();
            return true;
        }

        if (trimmedLine.StartsWith("- [x] ", StringComparison.OrdinalIgnoreCase) ||
            trimmedLine.StartsWith("* [x] ", StringComparison.OrdinalIgnoreCase))
        {
            isChecked = true;
            content = trimmedLine[6..].Trim();
            return true;
        }

        isChecked = false;
        content = string.Empty;
        return false;
    }

    private static bool TryParseNumberedList(string trimmedLine, out string numberLabel, out string content)
    {
        var dotIdx = trimmedLine.IndexOf(". ", StringComparison.Ordinal);
        if (dotIdx is >= 1 and <= 3)
        {
            for (var i = 0; i < dotIdx; i++)
            {
                if (!char.IsDigit(trimmedLine[i]))
                {
                    numberLabel = string.Empty;
                    content = string.Empty;
                    return false;
                }
            }

            numberLabel = $"{trimmedLine[..dotIdx]}.";
            content = trimmedLine[(dotIdx + 2)..].Trim();
            return content.Length > 0;
        }

        numberLabel = string.Empty;
        content = string.Empty;
        return false;
    }
}
