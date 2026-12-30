/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Leaves out the removal of 'no ip address'. The positive form of the command needs an address, so there is nothing to remove.
/// </summary>
public class NoIpAddressFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (removed.Command == "no ip address")
            removed.Skip();
    }
}
