/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A single line in the text of a configuration
/// </summary>
internal readonly ref struct ConfigurationLine
{
    public ConfigurationLine(string configuration, int position)
    {
        var newLineIndex = configuration.IndexOf('\n', position);
        var endPosition = newLineIndex < 0 ? configuration.Length : newLineIndex;

        NextPosition = newLineIndex < 0 ? configuration.Length : newLineIndex + 1;

        // terminal captures can have more than one carriage return at the end of a line
        Text = configuration.AsSpan(position, endPosition - position).TrimEnd('\r');

        var textWithoutTrailingSpaces = Text.TrimEnd(" \t");
        Command = textWithoutTrailingSpaces.TrimStart(" \t");
        Indention = textWithoutTrailingSpaces[..^Command.Length];
    }

    /// <summary>
    ///     The start of the next line
    /// </summary>
    public int NextPosition { get; }

    /// <summary>
    ///     The whole line, without the line ending
    /// </summary>
    public ReadOnlySpan<char> Text { get; }

    /// <summary>
    ///     The whitespace before the command
    /// </summary>
    public ReadOnlySpan<char> Indention { get; }

    /// <summary>
    ///     The command, without the whitespace around it
    /// </summary>
    public ReadOnlySpan<char> Command { get; }
}
