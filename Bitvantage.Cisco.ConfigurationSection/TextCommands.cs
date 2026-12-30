/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Identifies the commands that are followed by lines of text, which are not commands
/// </summary>
internal static partial class TextCommands
{
    // a top level banner can use any delimiter
    [GeneratedRegex(@"^(?<name>banner[ \t]+[^ \t]+)[ \t]+(?<text>[^ \t].*)$", RegexOptions.Singleline | RegexOptions.ExplicitCapture)]
    private static partial Regex BannerRegex { get; }

    // the other commands are only recognized with the delimiter that a device writes, which is the end of text character or how it is displayed
    // some of them, such as 'banner file flash:banner.txt', are not followed by text when they have something else in its place
    [GeneratedRegex(@"^(?<name>aaa authentication (banner|fail-message)|menu \S+ (title|prompt)|ip (admission|auth-proxy) auth-proxy-banner( \S+)?|banner( (text|title))?)[ \t]+(?<text>(\^C|\x03).*)$", RegexOptions.Singleline | RegexOptions.ExplicitCapture)]
    private static partial Regex DelimitedCommandRegex { get; }

    private const string DisplayedEndOfText = "^C";
    private const string EndOfText = "\x03";

    // the delimiters that can be used instead of ^C, in order of preference
    private const string TypedDelimiters = "#@~$%|=+*";

    /// <summary>
    ///     Finds the end of the text of a command
    /// </summary>
    /// <param name="configuration">The text of the configuration</param>
    /// <param name="command">The command, which includes the opening delimiter</param>
    /// <param name="position">The start of the line after the command</param>
    /// <param name="isTopLevel">True if the command belongs to the root</param>
    /// <returns>The start of the line after the text, or -1 if the command does not have any or it is never closed</returns>
    public static int FindTextEnd(string configuration, string command, int position, bool isTopLevel)
    {
        if (isTopLevel && command.StartsWith("macro name ", StringComparison.Ordinal))
            return FindMacroEnd(configuration, position);

        var match = MatchText(command, isTopLevel);

        return match == null ? -1 : FindDelimiter(configuration, match, position);
    }

    /// <summary>
    ///     Gets the part of a command before its text, such as 'banner motd'
    /// </summary>
    /// <returns>The name, or null if the command does not have any text</returns>
    public static string? GetName(string command, bool isTopLevel)
    {
        return MatchText(command, isTopLevel)?.Groups["name"].Value;
    }

    /// <summary>
    ///     Gets a value that is the same for two commands that do the same thing.
    ///     A device displays the delimiter of a banner as ^C, no matter which character was typed, so the delimiter is not part of it.
    /// </summary>
    /// <param name="line">The command, with all of its text</param>
    /// <param name="isTopLevel">True if the command belongs to the root</param>
    public static string GetComparisonKey(string line, bool isTopLevel)
    {
        return Split(line, isTopLevel) is { } parts ? $"{parts.Name}\n{parts.Text}" : line;
    }

    /// <summary>
    ///     Changes the ^C delimiter of a command to a character that can be typed.
    ///     A device reads a ^C that is pasted as a ^ delimiter, and the C as the first letter of the text.
    /// </summary>
    /// <param name="line">The command, with all of its text</param>
    /// <param name="isTopLevel">True if the command belongs to the root</param>
    /// <returns>The command with the new delimiter, or the same command if it has a delimiter that can be typed</returns>
    public static string ReplaceDisplayedDelimiter(string line, bool isTopLevel)
    {
        if (Split(line, isTopLevel) is not { } parts || parts.Delimiter is not (DisplayedEndOfText or EndOfText))
            return line;

        var delimiterIndex = TypedDelimiters.AsSpan().IndexOfAnyExcept(parts.Text);

        // every one of them is in the text
        if (delimiterIndex < 0)
            return line;

        var delimiter = TypedDelimiters[delimiterIndex];

        return $"{parts.Name} {delimiter}{parts.Text}{delimiter}";
    }

    /// <summary>
    ///     Splits a command into its name, its delimiter, and the text between the delimiters
    /// </summary>
    /// <returns>The parts, or null if the command does not have any text</returns>
    private static (string Name, string Delimiter, string Text)? Split(string line, bool isTopLevel)
    {
        var match = MatchText(line, isTopLevel);

        if (match == null)
            return null;

        var text = match.Groups["text"].Value;
        var firstLineLength = text.AsSpan().IndexOfAny('\r', '\n') is var lineEndIndex and >= 0 ? lineEndIndex : text.Length;

        foreach (var delimiter in GetDelimiters(text))
        {
            // the text ends on the first line, or at the end of the last one
            var endIndex = text.IndexOf(delimiter, delimiter.Length, firstLineLength - delimiter.Length, StringComparison.Ordinal);

            if (endIndex < 0 && text.Length > firstLineLength && text.EndsWith(delimiter, StringComparison.Ordinal))
                endIndex = text.Length - delimiter.Length;

            if (endIndex >= 0)
                return (match.Groups["name"].Value, delimiter, text[delimiter.Length..endIndex]);
        }

        return null;
    }

    /// <summary>
    ///     Gets the delimiters that some text can start with.
    ///     ^C is either how the end of text character is displayed, or a ^ delimiter followed by text that starts with a C.
    /// </summary>
    private static string[] GetDelimiters(string text)
    {
        return text.StartsWith(DisplayedEndOfText, StringComparison.Ordinal) ? [DisplayedEndOfText, "^"] : [text[..1]];
    }

    private static Match? MatchText(string command, bool isTopLevel)
    {
        // most commands do not have text, and this is faster than the regular expressions
        if (command.AsSpan().IndexOfAny('^', '\x03') < 0 && !command.StartsWith("banner", StringComparison.Ordinal))
            return null;

        var match = DelimitedCommandRegex.Match(command);

        if (!match.Success && isTopLevel)
            match = BannerRegex.Match(command);

        return match.Success ? match : null;
    }

    private static int FindDelimiter(string configuration, Match match, int position)
    {
        // the text starts with the opening delimiter
        var text = match.Groups["text"].Value;

        foreach (var delimiter in GetDelimiters(text))
        {
            if (text.IndexOf(delimiter, delimiter.Length, StringComparison.Ordinal) >= 0)
                return position;

            for (var linePosition = position; linePosition < configuration.Length;)
            {
                var line = new ConfigurationLine(configuration, linePosition);
                linePosition = line.NextPosition;

                if (line.Command.EndsWith(delimiter))
                    return linePosition;
            }
        }

        return -1;
    }

    /// <summary>
    ///     Finds the end of a macro, which is closed by a line with a single @
    /// </summary>
    private static int FindMacroEnd(string configuration, int position)
    {
        while (position < configuration.Length)
        {
            var line = new ConfigurationLine(configuration, position);
            position = line.NextPosition;

            if (line.Command.SequenceEqual("@"))
                return position;
        }

        return -1;
    }
}
