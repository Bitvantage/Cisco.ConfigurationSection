/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Describes what a fixup changed in a configuration
/// </summary>
internal static class ConfigurationDifference
{
    /// <summary>
    ///     Describes what was removed, added, and moved. This includes comments and the text of banners, which are ignored when configurations are compared.
    /// </summary>
    /// <param name="originalConfiguration">A copy of the configuration before it was changed</param>
    /// <param name="configuration">The configuration after it was changed</param>
    /// <returns>A description of each change</returns>
    public static List<string> Describe(ConfigurationSection originalConfiguration, ConfigurationSection configuration)
    {
        // most fixups do not change most configurations, and this is much faster than comparing them
        if (HaveSameCommands(originalConfiguration, configuration))
            return [];

        var (removedSections, remainingOriginalPaths) = FindMissingSections(originalConfiguration, configuration);
        var (addedSections, remainingPaths) = FindMissingSections(configuration, originalConfiguration);

        var descriptions = new List<string>();
        descriptions.AddRange(removedSections.Select(section => $"removed {section.Path}"));
        descriptions.AddRange(addedSections.Select(section => $"added {section.Path}"));

        if (!remainingOriginalPaths.SequenceEqual(remainingPaths))
            descriptions.Add("changed the order of the commands");

        return descriptions;
    }

    /// <summary>
    ///     Finds the sections of one configuration that are not in another one
    /// </summary>
    /// <returns>The missing sections, without the children of a section that is also missing, and the paths of all of the other sections</returns>
    private static (List<ConfigurationSection> MissingSections, List<string> RemainingPaths) FindMissingSections(ConfigurationSection configuration, ConfigurationSection otherConfiguration)
    {
        // the same path can be repeated
        var otherPathCounts = otherConfiguration
            .Descendants()
            .GroupBy(GetFullPath)
            .ToDictionary(group => group.Key, group => group.Count());

        var missingSections = new List<ConfigurationSection>();
        var allMissingSections = new HashSet<ConfigurationSection>();
        var remainingPaths = new List<string>();

        foreach (var section in configuration.Descendants())
        {
            var path = GetFullPath(section);
            var otherPathCount = otherPathCounts.GetValueOrDefault(path);

            if (otherPathCount > 0)
            {
                otherPathCounts[path] = otherPathCount - 1;
                remainingPaths.Add(path);
                continue;
            }

            allMissingSections.Add(section);

            if (!allMissingSections.Contains(section.Parent!))
                missingSections.Add(section);
        }

        return (missingSections, remainingPaths);
    }

    /// <summary>
    ///     Gets the path of a section, with all of the text if it is a banner or a macro
    /// </summary>
    private static string GetFullPath(ConfigurationSection section)
    {
        return section.Line == section.Command ? section.Path : $"{section.Path}\n{section.Line}";
    }

    private static bool HaveSameCommands(ConfigurationSection first, ConfigurationSection second)
    {
        return first
            .Descendants()
            .Select(section => (section.Line, section.Depth))
            .SequenceEqual(second.Descendants().Select(section => (section.Line, section.Depth)));
    }
}
