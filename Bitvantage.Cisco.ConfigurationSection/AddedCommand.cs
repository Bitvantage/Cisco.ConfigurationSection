/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A command that a patch adds
/// </summary>
public sealed class AddedCommand : PatchCommand
{
    internal AddedCommand(PatchBuilder builder, ConfigurationSection section) : base(builder, section, section.Line)
    {
    }

    /// <summary>
    ///     Changes the line that adds the command
    /// </summary>
    /// <param name="line">The new line, with all of its text if it is a banner or a macro</param>
    public void Replace(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        PatchLine = line;
    }
}
