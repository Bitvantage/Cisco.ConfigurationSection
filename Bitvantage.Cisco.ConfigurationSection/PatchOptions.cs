/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Controls how a patch is generated
/// </summary>
public class PatchOptions
{
    /// <summary>
    ///     Handles the commands that do not work like most others. The fixups are used in order, and each one sees the changes of the ones before it.
    ///     The default is <see cref="PatchFixups.BuiltIn" />.
    /// </summary>
    public IReadOnlyList<PatchFixup> Fixups { get; init; } = PatchFixups.BuiltIn;
}
