/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     The commands that change one configuration to another one
/// </summary>
public record PatchResult : ComparisionContext
{
    internal PatchResult(ComparisionContext patch, IReadOnlyList<AppliedPatchFixup> appliedFixups) : base(patch)
    {
        AppliedFixups = appliedFixups;
    }

    /// <summary>
    ///     The changes that the fixups made to the patch
    /// </summary>
    public IReadOnlyList<AppliedPatchFixup> AppliedFixups { get; }
}
