/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Leaves out the removal of the commands that mark the end of the configuration, a certificate, or a section such as an address family. These commands cannot be negated.
/// </summary>
public class SectionEndFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (removed.Command is "end" or "quit" or "exit" || removed.Command.StartsWith("exit-", StringComparison.Ordinal))
            removed.Skip();
    }
}
