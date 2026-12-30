/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Creates a specialized section for a command
/// </summary>
/// <param name="parent">The section that the new section is going to be added to</param>
/// <param name="line">The command</param>
/// <returns>A new section with the same command, or null if the command is not recognized</returns>
public delegate ConfigurationSection? SectionFactory(ConfigurationSection parent, string line);
