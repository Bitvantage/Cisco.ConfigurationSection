/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A command that a patch removes or adds, which a <see cref="PatchFixup" /> can change
/// </summary>
public abstract class PatchCommand
{
    private readonly PatchBuilder _builder;

    private protected PatchCommand(PatchBuilder builder, ConfigurationSection section, string? patchLine)
    {
        _builder = builder;
        Section = section;
        PatchLine = patchLine;
    }

    /// <summary>
    ///     Both of the configurations, with the configurations that each section came from. It must not be changed.
    /// </summary>
    public ComparisionContext Merged => _builder.Merged;

    /// <summary>
    ///     The section of the command in <see cref="Merged" />, which gives access to its parent, its siblings, and its children
    /// </summary>
    public ConfigurationSection Section { get; }

    /// <summary>
    ///     The command, the way that it is in the configuration
    /// </summary>
    public string Command => Section.Command;

    /// <summary>
    ///     The command of the section that this command belongs to, or null if it is a top level command.
    ///     It is also known when only a part of two configurations was compared, and the parent is not in <see cref="Merged" />.
    /// </summary>
    public string? ParentCommand => _builder.GetSourceParent(Section) is { IsRoot: false } parent ? parent.Command : null;

    /// <summary>
    ///     The line that is written to the patch, or null if nothing is written
    /// </summary>
    public string? PatchLine { get; private protected set; }

    /// <summary>
    ///     Writes nothing to the patch for this command. When a command is not added, its children are not added either.
    /// </summary>
    public void Skip()
    {
        PatchLine = null;
    }

    /// <summary>
    ///     Adds a section again, with everything below it. Use it for a section that the device removes together with this command, or because of it.
    /// </summary>
    /// <remarks>
    ///     Nothing happens when the patch already adds the section, or when it is not in the second configuration.
    /// </remarks>
    /// <param name="section">A section in <see cref="Merged" /></param>
    public void Restore(ConfigurationSection section)
    {
        _builder.Restore(section);
    }

    /// <summary>
    ///     Removes a section and adds it again, with everything below it. Use it for a section that cannot be changed while it exists.
    /// </summary>
    /// <remarks>
    ///     Nothing happens when the patch already removes or adds the section. When the order of the section matters, the ones after it are also removed and added again.
    /// </remarks>
    /// <param name="section">A section in <see cref="Merged" /></param>
    public void Recreate(ConfigurationSection section)
    {
        _builder.Recreate(section);
    }
}
