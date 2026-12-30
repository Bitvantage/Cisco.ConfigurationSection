/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Removes the addresses of an interface in the order that a device accepts. The primary address cannot be removed while there is a secondary address.
///     Also leaves out the removal of 'no ip address', since the positive form of the command needs an address.
/// </summary>
public class IpAddressFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        // the new primary address replaces the old one, so a secondary address that is not changed can stay
        if (removed.Command == "no ip address" || (IsPrimary(removed.Command) && removed.Section.Parent!.Children().Any(section => IsSecondary(section.Command) && removed.Merged.SectionMatch[section] == SectionMembership.Both)))
            removed.Skip();
    }

    /// <inheritdoc />
    public override void OnPatched(ComparisionContext patch)
    {
        foreach (var primary in patch.Section.Descendants().Where(section => IsRemoval(section) && IsPrimary(section.Command[3..])).ToList())
        {
            var lastSecondary = primary.Parent!.Children().LastOrDefault(section => IsRemoval(section) && IsSecondary(section.Command[3..]));

            if (lastSecondary == null || primary.Parent!.IndexOf(primary) > primary.Parent!.IndexOf(lastSecondary))
                continue;

            var command = primary.Command;
            primary.RemoveSelf();
            patch.SectionMatch.Add(lastSecondary.AddAfterSelf(command), SectionMembership.First);
        }
    }

    private static bool IsRemoval(ConfigurationSection section)
    {
        return section.Command.StartsWith("no ip address ", StringComparison.Ordinal);
    }

    private static bool IsPrimary(string command)
    {
        return command.StartsWith("ip address ", StringComparison.Ordinal) && !IsSecondary(command);
    }

    private static bool IsSecondary(string command)
    {
        return command.StartsWith("ip address ", StringComparison.Ordinal) && command.EndsWith(" secondary", StringComparison.Ordinal);
    }
}
