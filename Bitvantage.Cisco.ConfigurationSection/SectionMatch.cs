/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino
   
   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     A section that matches a regular expression
/// </summary>
/// <param name="Match">The match, which has the groups that were captured from the command</param>
/// <param name="Section">The section that matches</param>
public record SectionMatch(Match Match, ConfigurationSection Section);