/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Changes how <see cref="ComparisionResult.Patch(PatchOptions)" /> handles a command that does not work like most others, such as a command that also removes other commands.
///     It is added to <see cref="PatchOptions.Fixups" />.
/// </summary>
/// <remarks>
///     The fixups are used in order, and each one sees the changes of the ones before it.
///     Every change is recorded in <see cref="PatchResult.AppliedFixups" />.
/// </remarks>
public abstract class PatchFixup
{
    /// <summary>
    ///     The name that identifies the fixup in <see cref="AppliedPatchFixup" />. The default is the name of the class.
    /// </summary>
    public virtual string Name => GetType().Name;

    /// <summary>
    ///     Called for each command that the patch removes
    /// </summary>
    /// <param name="removed">The command, and the line that removes it</param>
    public virtual void OnRemove(RemovedCommand removed)
    {
    }

    /// <summary>
    ///     Called for each command that the patch adds, which includes the ones that are added again
    /// </summary>
    /// <param name="added">The command, and the line that adds it</param>
    public virtual void OnAdd(AddedCommand added)
    {
    }

    /// <summary>
    ///     Called once, after the whole patch is generated. Use it to change the order of the patch, or to add commands that are not in either configuration.
    /// </summary>
    /// <param name="patch">
    ///     The patch, which can be changed like any other configuration. The commands that remove something are first, so a section can be in the patch twice.
    ///     A new section is marked with <see cref="SectionMembership.Second" />, unless the fixup adds it to <see cref="ComparisionContext.SectionMatch" />.
    /// </param>
    public virtual void OnPatched(ComparisionContext patch)
    {
    }
}
