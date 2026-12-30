/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Removes a numbered access list and adds all of it again when an entry is removed.
///     On IOS, 'no access-list 10 permit any' removes every entry of access list 10.
/// </summary>
public partial class NumberedAccessListFixup : PatchFixup
{
    // an entry with a sequence number can be removed on its own
    [GeneratedRegex(@"^(?<name>access-list \d+ )\D")]
    private static partial Regex EntryRegex { get; }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (removed.ParentCommand != null || EntryRegex.Match(removed.Command) is not { Success: true } match)
            return;

        var name = match.Groups["name"].Value;

        // the other entries only have to be added again once
        if (!removed.Replace($"no {name.TrimEnd()}"))
            return;

        foreach (var entry in removed.Section.Parent!.Children())
            if (entry.Command.StartsWith(name, StringComparison.Ordinal))
                removed.Restore(entry);
    }
}
