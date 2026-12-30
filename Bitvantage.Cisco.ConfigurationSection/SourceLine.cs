/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A line in the text that a configuration is parsed from
/// </summary>
/// <param name="Number">The line number, starting with 1</param>
/// <param name="Text">The whole line, without the line ending</param>
/// <param name="IndentionLevel">The number of whitespace characters before the command</param>
/// <param name="Command">The command, without the whitespace around it. It is empty if the line is blank</param>
public record SourceLine(int Number, string Text, int IndentionLevel, string Command)
{
    /// <summary>
    ///     The index of the start of the line in the text of the configuration
    /// </summary>
    internal int Position { get; init; }
}
