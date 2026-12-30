/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Replaces the whole list of VLANs that are allowed on a trunk when a part of the list is removed.
///     A long list has more than one command, but a device removes all of the list when any of them is negated, and then allows every VLAN.
/// </summary>
public class AllowedVlanFixup : PatchFixup
{
    private const string AllowedVlanCommand = "switchport trunk allowed vlan";

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (!IsAllowedVlan(removed.Section))
            return;

        var newLines = removed.Section.Parent!.Children()
            .Where(section => IsAllowedVlan(section) && removed.Merged.SectionMatch[section] != SectionMembership.First)
            .ToList();

        // the first command of a list replaces the list that is there, and the other ones add to it
        // the old list is not removed, since the trunk would allow every VLAN until the new list is added
        if (newLines.Exists(section => !section.Command.StartsWith($"{AllowedVlanCommand} add ", StringComparison.Ordinal)))
        {
            removed.Skip();
            newLines.ForEach(removed.Restore);
        }
        else
            removed.Replace($"no {AllowedVlanCommand}");
    }

    private static bool IsAllowedVlan(ConfigurationSection section)
    {
        return section.Command.StartsWith($"{AllowedVlanCommand} ", StringComparison.Ordinal);
    }
}
