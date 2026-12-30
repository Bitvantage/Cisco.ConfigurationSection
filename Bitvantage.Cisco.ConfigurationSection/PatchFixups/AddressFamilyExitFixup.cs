/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Leaves an address family before the next command of the section that it belongs to.
///     A device stays in the address family until then, and some commands work in both places, such as the remote-as command of a BGP neighbor.
/// </summary>
public class AddressFamilyExitFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnPatched(ComparisionContext patch)
    {
        foreach (var addressFamily in patch.Section.Descendants().Where(IsAddressFamily).ToList())
        {
            // another address family can be entered from the current one
            if (addressFamily.NextOrDefault() is not { } nextSection || IsAddressFamily(nextSection) || nextSection.Command.StartsWith("exit", StringComparison.Ordinal))
                continue;

            if (addressFamily.LastOrDefault()?.Command.StartsWith("exit", StringComparison.Ordinal) == true)
                continue;

            patch.SectionMatch.Add(addressFamily.Add("exit"), patch.SectionMatch[addressFamily]);
        }
    }

    private static bool IsAddressFamily(ConfigurationSection section)
    {
        return section.Command.StartsWith("address-family ", StringComparison.Ordinal);
    }
}
