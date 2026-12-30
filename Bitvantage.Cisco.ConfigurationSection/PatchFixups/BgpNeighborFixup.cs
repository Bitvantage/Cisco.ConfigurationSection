/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Adds the commands of a BGP neighbor or a peer group again when its remote-as or peer-group command is removed.
///     On IOS, 'no neighbor 10.0.0.1 remote-as 65001' removes every command of the neighbor, including the ones in the address families.
///     When it is a peer group, the device also removes every neighbor that is a member of it.
/// </summary>
public partial class BgpNeighborFixup() : DependentLinesFixup(NeighborPattern, "^neighbor {neighbor} ")
{
    private const string NeighborPattern = @"^neighbor (?<neighbor>\S+) (remote-as|peer-group)( |$)";

    [GeneratedRegex(NeighborPattern)]
    private static partial Regex NeighborRegex { get; }

    [GeneratedRegex(@"^neighbor (?<member>\S+) peer-group (?<group>\S+)$")]
    private static partial Regex MemberRegex { get; }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        base.OnRemove(removed);

        if (removed.PatchLine == null || NeighborRegex.Match(removed.Command) is not { Success: true } match)
            return;

        // only a peer group has members
        foreach (var section in removed.Section.Parent!.Children())
            if (MemberRegex.Match(section.Command) is { Success: true } member && member.Groups["group"].Value == match.Groups["neighbor"].Value)
                RestoreLines(removed, new Regex($"^neighbor {Regex.Escape(member.Groups["member"].Value)} "));
    }

    /// <summary>
    ///     A neighbor in the address family of a VRF is another neighbor, even if it has the same address
    /// </summary>
    protected override bool CanHaveDependentLines(ConfigurationSection section)
    {
        return !section.Command.StartsWith("address-family ", StringComparison.Ordinal) || !section.Command.Contains(" vrf ", StringComparison.Ordinal);
    }
}
