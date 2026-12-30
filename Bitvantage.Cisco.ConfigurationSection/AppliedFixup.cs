/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A change that a <see cref="ConfigurationFixup" /> made while a configuration was parsed
/// </summary>
/// <param name="Fixup">The fixup that made the change</param>
/// <param name="Line">The line that was changed, or null if the change was made after the configuration was parsed</param>
/// <param name="Description">What was changed</param>
public record AppliedFixup(ConfigurationFixup Fixup, SourceLine? Line, string Description)
{
    /// <summary>
    ///     Describes the change, such as "MisplacedActivate: line 8 'neighbor 10.0.0.1 activate' moved under \router bgp 1"
    /// </summary>
    public override string ToString()
    {
        return Line == null ? $"{Fixup.Name}: {Description}" : $"{Fixup.Name}: line {Line.Number} '{Line.Command}' {Description}";
    }
}
