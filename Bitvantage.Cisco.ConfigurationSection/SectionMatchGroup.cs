/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino
   
   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     The sections of a path that matches a sequence of regular expressions
/// </summary>
/// <param name="Path">The match of each level, starting with the first regular expression</param>
[DebuggerDisplay("{Section?.Path,nq}")]
public record SectionMatchGroup(SectionMatch[] Path)
{
    /// <summary>
    ///     The match of the last regular expression
    /// </summary>
    public Match? Match => Path.LastOrDefault()?.Match;

    /// <summary>
    ///     The section that matches the last regular expression
    /// </summary>
    public ConfigurationSection? Section => Path.LastOrDefault()?.Section;
}