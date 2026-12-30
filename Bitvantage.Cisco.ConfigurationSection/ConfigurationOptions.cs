/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Controls how a configuration is parsed
/// </summary>
public class ConfigurationOptions
{
    /// <summary>
    ///     True to leave out the lines that start with ! or #. The text of banners and macros is never changed.
    ///     The default is to keep them.
    /// </summary>
    public bool RemoveComments { get; init; }
}
