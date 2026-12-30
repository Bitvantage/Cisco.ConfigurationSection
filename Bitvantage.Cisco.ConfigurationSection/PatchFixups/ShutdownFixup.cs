/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Leaves out 'no shutdown' when the patch also removes what is shut down, such as an interface or a BGP neighbor.
///     The interface or the neighbor would come up until it is removed.
/// </summary>
public partial class ShutdownFixup : PatchFixup
{
    [GeneratedRegex(@"^no neighbor (?<neighbor>\S+) shutdown( |$)")]
    private static partial Regex NeighborShutdownRegex { get; }

    /// <inheritdoc />
    public override void OnPatched(ComparisionContext patch)
    {
        foreach (var section in patch.Section.Descendants().Where(section => patch.SectionMatch[section] == SectionMembership.First).ToList())
        {
            var parent = section.Parent!;

            if (section.Command == "no shutdown" && !parent.IsRoot)
            {
                if (!IsRemoved(parent.Parent!, $"no {parent.Command}"))
                    continue;
            }
            else if (NeighborShutdownRegex.Match(section.Command) is not { Success: true } match || !IsNeighborRemoved(parent, match.Groups["neighbor"].Value))
                continue;

            section.RemoveSelf();

            // the section was only there for this command
            if (parent.Count == 0 && !parent.IsRoot)
                parent.RemoveSelf();
        }

        bool IsRemoved(ConfigurationSection parent, string command)
        {
            return parent.Children().Any(section => section.Command == command && patch.SectionMatch[section] == SectionMembership.First);
        }

        // a neighbor is removed together with either of these commands
        bool IsNeighborRemoved(ConfigurationSection parent, string neighbor)
        {
            return parent.Children().Any(section => patch.SectionMatch[section] == SectionMembership.First && (section.Command.StartsWith($"no neighbor {neighbor} remote-as ", StringComparison.Ordinal) || $"{section.Command} ".StartsWith($"no neighbor {neighbor} peer-group ", StringComparison.Ordinal)));
        }
    }
}
