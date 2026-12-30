/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A section that can still have children while a configuration is parsed
/// </summary>
internal readonly record struct OpenSection(int IndentionLevel, ConfigurationSection Section);
