/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text;

namespace Bitvantage.Cisco
{
    /// <summary>
    /// A configuration where every <see cref="ConfigurationSection"/> is marked with the configurations that it came from
    /// </summary>
    public record ComparisionContext
    {
        /// <summary>
        /// Creates a configuration from sections that are already marked
        /// </summary>
        /// <param name="section">The root of the configuration</param>
        /// <param name="sectionMatch">The configurations that each section below the root came from</param>
        public ComparisionContext(ConfigurationSection section, Dictionary<ConfigurationSection, SectionMembership> sectionMatch)
        {
            Section = section;
            SectionMatch = sectionMatch;
        }

        /// <summary>
        /// The root of the configuration
        /// </summary>
        public ConfigurationSection Section { get; init; }

        /// <summary>
        /// The configurations that each <see cref="ConfigurationSection"/> below the root came from. In a patch, the commands that remove something are marked with <see cref="SectionMembership.First"/>.
        /// </summary>
        public Dictionary<ConfigurationSection, SectionMembership> SectionMatch { get; init; }

        /// <summary>
        /// Writes the configuration with a marker before each line, which is &lt; for the first configuration, &gt; for the second configuration, and a space for both
        /// </summary>
        public sealed override string ToString()
        {
            var stringBuilder = new StringBuilder();

            foreach (var section in Section.Descendants())
            {
                var membership = SectionMatch[section];
                var linePrefix = membership switch
                {
                    SectionMembership.First => '<',
                    SectionMembership.Second => '>',
                    SectionMembership.First | SectionMembership.Second => ' ',
                    _ => throw new ArgumentOutOfRangeException()
                };

                // a banner or macro has more than one line, and each of them needs a marker
                var indentionLevel = section.Depth - 1;
                var stringReader = new StringReader(section.Line!);

                string? line;
                while ((line = stringReader.ReadLine()) != null)
                    stringBuilder.Append(linePrefix).Append(' ').Append(' ', indentionLevel).AppendLine(line);
            }

            return stringBuilder.ToString();
        }
    }
}
