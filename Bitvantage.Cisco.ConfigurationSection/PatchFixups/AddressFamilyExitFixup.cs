/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Leaves an address family before the next command of the section that it belongs to, and only leaves the ones that the patch enters.
///     A device stays in the address family until then, and some commands work in both places, such as the remote-as command of a BGP neighbor.
/// </summary>
public class AddressFamilyExitFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnPatched(ComparisionContext patch)
    {
        // every address family ends with the same line, so the patch can have the line of an address family that it does not enter
        foreach (var exit in patch.Section.Descendants().Where(section => section.Command == "exit-address-family" && section.Count == 0).ToList())
            if (!IsAddressFamily(exit.Parent!) && (exit.PreviousOrDefault() is not { } previousSection || !IsAddressFamily(previousSection)))
                exit.RemoveSelf();

        foreach (var addressFamily in patch.Section.Descendants().Where(IsAddressFamily).ToList())
        {
            // the next address family can be entered from this one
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
