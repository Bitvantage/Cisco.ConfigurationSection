/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino
   
   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

[DebuggerDisplay("{Section?.Path,nq}")]
public record SectionMatchGroup(SectionMatch[] Path)
{
    public Match? Match => Path.LastOrDefault()?.Match;

    public ConfigurationSection? Section => Path.LastOrDefault()?.Section;

}