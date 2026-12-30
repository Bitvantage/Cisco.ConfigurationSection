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
        /// <remarks>
        /// New commands are always added to the end of a section. When an entry is added to the middle of an access list, the entries after it are removed and added again.
        /// The access list is incomplete while the patch is applied.
        /// </remarks>
        public ComparisionContext Patch()
        {
            var sectionsToMove = FindSectionsToMove();

            // select sections that are unique to the first ConfigurationSection
            // reverse the order
            var sections = Merged
                .Section
                .Descendants()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.First || sectionsToMove.Contains(item))
                .Reverse();

            var result = new ConfigurationSection();
            var matchTypes = new Dictionary<ConfigurationSection, SectionMembership>();
            var sectionHistory = new Dictionary<ConfigurationSection, ConfigurationSection>();
            var removedGroups = new HashSet<string>();
            foreach (var section in sections)
            {
                var removalCommand = GetRemovalCommand(section);
                if (removalCommand == null)
                    continue;

                // removing one entry removes all of them
                var group = OrderedCommands.GetGroup(section.Parent!, section.Command);
                if (group != null && OrderedCommands.IsRemovedAsGroup(group))
                {
                    if (!removedGroups.Add(group))
                        continue;

                    removalCommand = $"no {group}";
                }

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
                .Where(item => Merged.SectionMatch[item] == SectionMembership.Second || (sectionsToMove.Count > 0 && Merged.SectionMatch[item] != SectionMembership.First && item.AncestorsAndSelf().Any(sectionsToMove.Contains)));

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

                        matchTypes[parent] = ancestor == section ? SectionMembership.Second : Merged.SectionMatch[ancestor];
                    }
                    else
                        parent = historicParent;

                }
            } 
            
            return new ComparisionContext(result, matchTypes);

        }

        /// <summary>
        /// Finds the sections that are in both, but have to be removed and added again to end up in the right order
        /// </summary>
        private HashSet<ConfigurationSection> FindSectionsToMove()
        {
            var sectionsToMove = new HashSet<ConfigurationSection>();

            var orderedGroups = Merged
                .Section
                .Descendants()
                .Select(section => (Section: section, Group: OrderedCommands.GetGroup(section.Parent!, section.Command)))
                .Where(item => item.Group != null)
                .GroupBy(item => (item.Section.Parent, item.Group), item => item.Section);

            foreach (var orderedGroup in orderedGroups)
            {
                // new commands are added to the end, so the commands that belong after a new command have to be moved
                var sectionsAfterNew = orderedGroup
                    .SkipWhile(section => Merged.SectionMatch[section] != SectionMembership.Second)
                    .Where(section => Merged.SectionMatch[section] == (SectionMembership.First | SectionMembership.Second))
                    .ToList();

                // when the entries can only be removed together, all of them have to be added again
                if (OrderedCommands.IsRemovedAsGroup(orderedGroup.Key.Group!) && (sectionsAfterNew.Count > 0 || orderedGroup.Any(section => Merged.SectionMatch[section] == SectionMembership.First)))
                    sectionsToMove.UnionWith(orderedGroup.Where(section => Merged.SectionMatch[section] != SectionMembership.First));
                else
                    sectionsToMove.UnionWith(sectionsAfterNew);
            }

            return sectionsToMove;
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
            var sectionMapping = new Dictionary<ConfigurationSection, ConfigurationSection> { [Merged.Section] = mergedSection };
            var missingSections = new Stack<ConfigurationSection>();

            foreach (var sourceSection in Merged.Section.Descendants())
            {
                if (Array.IndexOf(mask, Merged.SectionMatch[sourceSection]) < 0)
                    continue;

                // find the closest ancestor that is already in the results
                var section = sourceSection;
                while (!sectionMapping.ContainsKey(section))
                {
                    missingSections.Push(section);
                    section = section.Parent!;
                }

                // add the ancestors that are missing, and self, to the results
                var parent = sectionMapping[section];
                while (missingSections.TryPop(out var missingSection))
                {
                    parent = parent.Add(missingSection.Line!);
                    sectionMapping[missingSection] = parent;
                    matchTypes[parent] = Merged.SectionMatch[missingSection];
                }
            }

            return new ComparisionContext(mergedSection, matchTypes);
        }

    }

}
