/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A command that a patch removes
/// </summary>
public sealed class RemovedCommand : PatchCommand
{
    private readonly PatchBuilder _builder;

    internal RemovedCommand(PatchBuilder builder, ConfigurationSection section, string? patchLine) : base(builder, section, patchLine)
    {
        _builder = builder;
    }

    /// <summary>
    ///     Changes the line that removes the command
    /// </summary>
    /// <remarks>
    ///     When a section has more than one command that is removed with the same line, the patch only has the line once
    /// </remarks>
    /// <param name="line">The new line, such as 'no access-list 10' for an entry of that access list</param>
    /// <returns>True if this is the first command of the section that is removed with the line, false if another command was already changed to it</returns>
    public bool Replace(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        PatchLine = line;

        return _builder.AddRemovalLine(Section, line);
    }
}
