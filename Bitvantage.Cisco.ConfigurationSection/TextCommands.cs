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

    // the delimiter of the other commands has to be the end of text character, how it is displayed, or a punctuation character
    // some of them, such as 'banner file flash:banner.txt', are not followed by text when they have a word in its place
    [GeneratedRegex(@"^(?<name>aaa authentication (banner|fail-message)|(busy-message|login-string) \S+|(refuse|vacant)-message|menu \S+ (title|prompt)|ip (admission|auth-proxy) auth-proxy-banner( [a-z]+)?|banner( (text|title))?)[ \t]+(?<text>[^\w\s].*)$", RegexOptions.Singleline | RegexOptions.ExplicitCapture)]
    private static partial Regex DelimitedCommandRegex { get; }

    // the text of this macro is in braces, and the closing brace is on a line of its own
    [GeneratedRegex(@"^(?<name>macro auto execute \S+)[ \t]+([^{]*[ \t])?\{$", RegexOptions.ExplicitCapture)]
    private static partial Regex AutoMacroRegex { get; }

    private const string DisplayedEndOfText = "^C";
    private const string EndOfText = "\x03";

    // the delimiters that can be used instead of ^C, in order of preference
    // these characters are not in the list, since they are not read as a delimiter everywhere:
    // ? shows the help, and spaces and tabs are skipped or complete a command
    // ! starts a comment, " starts a quoted string, | and ; have a meaning on NX-OS, and $ starts a variable such as $(hostname)
    // % starts an error message, and > ends a prompt, which programs that read the output of a device look for
    // ~ at the start of a line is the escape character of an SSH client
    // # also ends a prompt, but it is a common delimiter, so it is only used when most of the others are not possible
    private const string TypedDelimiters = "^@*+=/:,#-";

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
            return FindLine(configuration, position, "@");

        if (isTopLevel && IsAutoMacro(command))
            return FindLine(configuration, position, "}");

        var match = MatchText(command, isTopLevel);

        return match == null ? -1 : FindDelimiter(configuration, match, position);
    }

    /// <summary>
    ///     Gets the part of a command before its text, such as 'banner motd'
    /// </summary>
    /// <returns>The name, or null if the command does not have any text</returns>
    public static string? GetName(string command, bool isTopLevel)
    {
        if (isTopLevel && IsAutoMacro(command))
            return AutoMacroRegex.Match(command).Groups["name"].Value;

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
    /// <param name="removePastedDelimiters">True to also remove the letters that are left from pasting a ^C to a device, which are on a line of their own before the text</param>
    /// <returns>The command with the new delimiter, or the same command if it has a delimiter that can be typed</returns>
    public static string ReplaceDisplayedDelimiter(string line, bool isTopLevel, bool removePastedDelimiters)
    {
        if (Split(line, isTopLevel) is not { } parts || parts.Delimiter is not (DisplayedEndOfText or EndOfText))
            return line;

        var text = parts.Text;

        // the letters cannot be told apart from the text when they are on the same line, since the text can start with a word such as CCNA
        if (removePastedDelimiters && text.AsSpan().TrimStart('C') is ['\r' or '\n', ..] textWithoutLetters)
            text = textWithoutLetters.ToString();

        // a ^ before text that starts with a C looks like ^C
        foreach (var delimiter in TypedDelimiters)
            if (!text.Contains(delimiter) && !(delimiter == '^' && text.StartsWith('C')))
                return $"{parts.Name} {delimiter}{text}{delimiter}";

        // every one of them is in the text
        return line;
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
        // these are the start of every command that they recognize
        var canHaveText = command[0] switch
        {
            'a' => command.StartsWith("aaa authentication ", StringComparison.Ordinal),
            'b' => command.StartsWith("banner", StringComparison.Ordinal) || command.StartsWith("busy-message ", StringComparison.Ordinal),
            'i' => command.StartsWith("ip admission ", StringComparison.Ordinal) || command.StartsWith("ip auth-proxy ", StringComparison.Ordinal),
            'l' => command.StartsWith("login-string ", StringComparison.Ordinal),
            'm' => command.StartsWith("menu ", StringComparison.Ordinal),
            'r' => command.StartsWith("refuse-message ", StringComparison.Ordinal),
            'v' => command.StartsWith("vacant-message ", StringComparison.Ordinal),
            _ => false
        };

        if (!canHaveText)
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

    private static bool IsAutoMacro(string command)
    {
        return command.StartsWith("macro auto execute ", StringComparison.Ordinal) && AutoMacroRegex.IsMatch(command);
    }

    /// <summary>
    ///     Finds the line that closes a macro
    /// </summary>
    /// <returns>The start of the line after it, or -1 if there is not one</returns>
    private static int FindLine(string configuration, int position, string command)
    {
        while (position < configuration.Length)
        {
            var line = new ConfigurationLine(configuration, position);
            position = line.NextPosition;

            if (line.Command.SequenceEqual(command))
                return position;
        }

        return -1;
    }
}
