/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   This program is free software: you can redistribute it and/or modify
   it under the terms of the GNU Affero General Public License as published by
   the Free Software Foundation, either version 3 of the License, or
   (at your option) any later version.

   This program is distributed in the hope that it will be useful,
   but WITHOUT ANY WARRANTY; without even the implied warranty of
   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
   GNU Affero General Public License for more details.

   You should have received a copy of the GNU Affero General Public License
   along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

namespace Bitvantage.Cisco
{
    public class ComparisionResult
    {
        internal ComparisionResult(ComparisionContext merged)
        {
            Merged = merged;
        }

        /// <summary>
        /// The union of the First and Second <see cref="ConfigurationSection"/>. Contains every <see cref="ConfigurationSection"/> from both the First and Second <see cref="ConfigurationSection"/>.
        /// </summary>
        public ComparisionContext Merged { get; }

        /// <summary>
        /// <see cref="ConfigurationSection"/> that are unique to the First <see cref="ConfigurationSection"/>
        /// </summary>
        public ComparisionContext UniqueToFirst()
        {
            return GenerateDeltaSection(SectionMembership.First);
        }

        /// <summary>
        /// <see cref="ConfigurationSection"/> that are unique to the Second <see cref="ConfigurationSection"/>
        /// </summary>
        public ComparisionContext UniqueToSecond()
        {
            return GenerateDeltaSection(SectionMembership.Second);
        }

        /// <summary>
        /// The intersection of <see cref="ConfigurationSection"/> that are common to both the First <see cref="ConfigurationSection"/> and the Second <see cref="ConfigurationSection"/>
        /// </summary>
        public ComparisionContext CommonToBoth()
        {
            return GenerateDeltaSection(SectionMembership.First | SectionMembership.Second);
        }

        /// <summary>
        /// Differences between the First <see cref="ConfigurationSection"/> and the Second <see cref="ConfigurationSection"/>
        /// </summary>
        public ComparisionContext Differences()
        {
            return GenerateDeltaSection(SectionMembership.First, SectionMembership.Second);
        }

        /// <summary>
        /// Generates a <see cref="ConfigurationSection"/> that transforms the First <see cref="ConfigurationSection"/> to the Second <see cref="ConfigurationSection"/>.
        /// Due to various inconsistencies in the configuration file structure the generated <see cref="ConfigurationSection"/> may not actually work. 
        /// </summary>
        public ComparisionContext Patch()
        {
            // select sections that are unique to the first ConfigurationSection
            // reverse the order
            var sections = Merged
                .Section
                .Descendants()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.First)
                .Reverse();

            var result = new ConfigurationSection();
            var matchTypes = new Dictionary<ConfigurationSection, SectionMembership>();
            var sectionHistory = new Dictionary<ConfigurationSection, ConfigurationSection>();
            foreach (var section in sections)
            {
                var removalCommand = GetRemovalCommand(section);
                if (removalCommand == null)
                    continue;

                // ensure that the context is correct by rendering parent nodes
                var parent = result;
                foreach (var ancestor in section.Ancestors())
                {
                    if (!sectionHistory.TryGetValue(ancestor, out var historicParent))
                    {
                        parent = parent.Add(ancestor.Line!);
                        sectionHistory.Add(ancestor, parent);

                        // the parent can be in both, even if the command that is removed is not
                        matchTypes[parent] = Merged.SectionMatch[ancestor];
                    }
                    else
                        parent = historicParent;

                }

                var sectionToRemove = parent.Add(removalCommand);
                matchTypes[sectionToRemove] = SectionMembership.First;
            }

            // add sections that are unique to the second ConfigurationSection
            sectionHistory.Clear();
            sections = Merged
                .Section
                .Descendants()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.Second);

            foreach (var section in sections)
            {
                // ensure that the context is correct by rendering parent nodes
                var parent = result;
                foreach (var ancestor in section.AncestorsAndSelf())
                {
                    if (!sectionHistory.TryGetValue(ancestor, out var historicParent))
                    {
                        parent = parent.Add(ancestor.Line!);
                        sectionHistory.Add(ancestor, parent);

                        matchTypes[parent] = Merged.SectionMatch[ancestor];
                    }
                    else
                        parent = historicParent;

                }
            } 
            
            return new ComparisionContext(result, matchTypes);

        }

        /// <summary>
        /// Gets the command that removes a <see cref="ConfigurationSection"/>
        /// </summary>
        /// <returns>The command, or null if there is nothing to remove</returns>
        private string? GetRemovalCommand(ConfigurationSection section)
        {
            var command = section.Command;

            // these mark the end of the configuration, a certificate, or a section such as an address family, and cannot be negated
            if (command is "end" or "quit" || command.StartsWith("exit", StringComparison.Ordinal))
                return null;

            if (!command.StartsWith("no ", StringComparison.Ordinal))
                return $"no {command}";

            var positiveCommand = command[3..];

            // the positive form needs an address, so there is nothing to remove
            if (positiveCommand == "ip address")
                return null;

            // the positive form is replaced by a new command, such as 'no description' by 'description test'
            var isReplaced = section
                .Parent!
                .Children()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.Second)
                .Any(item => item.Command == positiveCommand || item.Command.StartsWith($"{positiveCommand} ", StringComparison.Ordinal));

            return isReplaced ? null : positiveCommand;
        }

        private ComparisionContext GenerateDeltaSection(params SectionMembership[] mask)
        {
            // walk the merged ConfigurationSection

            var mergedSection = new ConfigurationSection();
            var matchTypes = new Dictionary<ConfigurationSection, SectionMembership>();

            // construct a new ConfigurationSection that contains the matched nodes and ancestors
            var sectionMapping = new Dictionary<ConfigurationSection, ConfigurationSection>();

            foreach (var sourceSection in Merged.Section.Descendants())
            {
                if (mask.Any(item => item == Merged.SectionMatch[sourceSection]))
                {
                    // add all ancestors and self to the results
                    ConfigurationSection? parent = mergedSection;
                    foreach (var section in sourceSection.AncestorsAndSelf())
                    {
                        if (!sectionMapping.TryGetValue(section, out var currentSection))
                        {
                            currentSection = parent.Add(section.Line!);
                            sectionMapping.Add(section, currentSection);
                            matchTypes.Add(currentSection, Merged.SectionMatch[section]);
                        }

                        parent = currentSection;
                    }
                }
            }

            return new ComparisionContext(mergedSection, matchTypes);
        }

    }

}
