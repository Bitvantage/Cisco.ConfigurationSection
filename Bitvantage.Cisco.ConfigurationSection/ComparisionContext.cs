/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text;

namespace Bitvantage.Cisco
{
    public record ComparisionContext
    {
        public ComparisionContext(ConfigurationSection Section, Dictionary<ConfigurationSection, SectionMembership> SectionMatch)
        {
            this.Section = Section;
            this.SectionMatch = SectionMatch;
        }

        public ConfigurationSection Section { get; init; }
        public Dictionary<ConfigurationSection, SectionMembership> SectionMatch { get; init; }


        public override string ToString()
        {
            var stringBuilder = new StringBuilder();

            foreach (var section in Section.Descendants())
            {
                var type = SectionMatch[section];
                var linePrefix = type switch
                {
                    SectionMembership.First => '<',
                    SectionMembership.Second => '>',
                    SectionMembership.First | SectionMembership.Second => ' ',
                    _ => throw new ArgumentOutOfRangeException()
                };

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
