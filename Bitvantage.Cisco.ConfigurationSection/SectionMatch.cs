/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino
   
   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

public record SectionMatch(Match Match, ConfigurationSection Section);