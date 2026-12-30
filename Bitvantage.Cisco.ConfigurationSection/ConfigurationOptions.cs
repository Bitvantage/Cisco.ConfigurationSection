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

    /// <summary>
    ///     Creates specialized sections, such as <see cref="RangeSection" />, for the commands that they recognize.
    ///     The first factory that returns a section is used. The factories are also used for the commands that are added after the configuration is parsed.
    /// </summary>
    public IReadOnlyList<SectionFactory> SectionFactories { get; init; } = [];

    /// <summary>
    ///     Repairs configurations that a device generated incorrectly. The fixups are used in order, and each one sees the changes of the ones before it.
    /// </summary>
    public IReadOnlyList<ConfigurationFixup> Fixups { get; init; } = [];
}
