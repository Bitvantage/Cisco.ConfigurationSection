/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Removes banners, and the other commands with more than one line, without their text. Also adds them with a delimiter that can be typed.
/// </summary>
/// <remarks>
///     A device displays the delimiter of a banner as ^C, but reads a ^C that is pasted as a ^ followed by the letter C
/// </remarks>
public class BannerFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (TextCommands.GetName(removed.Command, removed.ParentCommand == null) is not { } name)
            return;

        // the banner of an authentication proxy is only removed when the command has a text, but it can be any text
        removed.Replace(name.StartsWith("ip ", StringComparison.Ordinal) ? $"no {name} ^x^" : $"no {name}");
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (added.PatchLine is { } line)
            added.Replace(TextCommands.ReplaceDisplayedDelimiter(line, added.ParentCommand == null, false));
    }
}
