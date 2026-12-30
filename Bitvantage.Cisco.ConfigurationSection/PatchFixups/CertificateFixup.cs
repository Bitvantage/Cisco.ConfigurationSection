/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Removes a certificate or a public key and adds it again when its text is changed. The lines of the text are not commands, so they cannot be changed one by one.
/// </summary>
public class CertificateFixup : PatchFixup
{
    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (!IsText(removed))
            return;

        // the text is removed together with the certificate
        removed.Skip();
        removed.Recreate(removed.Section.Parent!);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (IsText(added))
            added.Recreate(added.Section.Parent!);
    }

    private static bool IsText(PatchCommand command)
    {
        return command.ParentCommand is { } parentCommand && OrderedCommands.HasTextLines(parentCommand);
    }
}
