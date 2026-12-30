/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Removes a certificate, a public key, or an HTTP request and adds it again when its text is changed. The lines of the text are not commands, so they cannot be changed one by one.
/// </summary>
/// <remarks>
///     The key-string and http-raw-request commands cannot be negated. A device starts to read text after 'no key-string', and the rest of the patch would become part of the key.
///     The section that they belong to is removed instead.
/// </remarks>
public class CertificateFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (FindSectionToRecreate(removed) is not { } section)
            return;

        // the text is removed together with the section
        removed.Skip();
        removed.Recreate(section);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (FindSectionToRecreate(added) is { } section)
            added.Recreate(section);
    }

    /// <summary>
    ///     Finds the section that has to be removed to change a command that is part of a text, or that starts one
    /// </summary>
    /// <returns>The section, or null if the command can be changed on its own</returns>
    private static ConfigurationSection? FindSectionToRecreate(PatchCommand command)
    {
        var parent = command.Section.Parent!;

        if (OrderedCommands.StartsTextEntry(command.Command))
            return parent;

        if (command.ParentCommand is not { } parentCommand || !OrderedCommands.HasTextLines(parentCommand))
            return null;

        // when two texts are compared directly, there is nothing above them
        return OrderedCommands.StartsTextEntry(parentCommand) && parent.Parent != null ? parent.Parent : parent;
    }
}
