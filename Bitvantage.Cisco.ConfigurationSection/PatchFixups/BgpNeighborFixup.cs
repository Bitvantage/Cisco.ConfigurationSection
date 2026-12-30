/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Adds the commands of a BGP neighbor or a peer group again when its remote-as or peer-group command is removed.
///     On IOS, 'no neighbor 10.0.0.1 remote-as 65001' removes every command of the neighbor, including the ones in the address families.
/// </summary>
public class BgpNeighborFixup() : DependentLinesFixup(@"^neighbor (?<neighbor>\S+) (remote-as|peer-group)( |$)", "^neighbor {neighbor} ")
{
    /// <summary>
    ///     A neighbor in the address family of a VRF is another neighbor, even if it has the same address
    /// </summary>
    protected override bool CanHaveDependentLines(ConfigurationSection section)
    {
        return !section.Command.StartsWith("address-family ", StringComparison.Ordinal) || !section.Command.Contains(" vrf ", StringComparison.Ordinal);
    }
}
