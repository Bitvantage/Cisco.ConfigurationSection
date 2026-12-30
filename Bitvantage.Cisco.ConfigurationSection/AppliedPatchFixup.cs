/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A change that a <see cref="PatchFixup" /> made to a patch
/// </summary>
/// <param name="Fixup">The fixup that made the change</param>
/// <param name="Path">The path of the command that the fixup was called for, or null if the change was made after the patch was generated</param>
/// <param name="Description">What was changed</param>
public record AppliedPatchFixup(PatchFixup Fixup, string? Path, string Description)
{
    /// <summary>
    ///     Describes the change, such as "NumberedAccessListFixup: \access-list 10 permit any removed with 'no access-list 10'"
    /// </summary>
    public override string ToString()
    {
        return Path == null ? $"{Fixup.Name}: {Description}" : $"{Fixup.Name}: {Path} {Description}";
    }
}
