/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco
{
    /// <summary>
    /// The result of comparing two configurations with <see cref="ConfigurationSection.Compare"/>
    /// </summary>
    public class ComparisionResult
    {
        /// <summary>
        /// The section that was compared, which can be any section and not only a root
        /// </summary>
        private readonly ConfigurationSection _comparedSection;

        /// <summary>
        /// The merged sections that are in the second configuration. The children of each section are in the order of the second configuration.
        /// </summary>
        private readonly List<ConfigurationSection> _sectionsInSecondOrder;

        internal ComparisionResult(ComparisionContext merged, ConfigurationSection comparedSection, List<ConfigurationSection> sectionsInSecondOrder)
        {
            Merged = merged;
            _comparedSection = comparedSection;
            _sectionsInSecondOrder = sectionsInSecondOrder;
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
            return GenerateDeltaSection(SectionMembership.Both);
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
        /// <para>
        /// A command is removed before the command that replaces it is added. New commands are always added to the end of a section. When an entry is added to the middle of an access list, the entries after it are removed and added again.
        /// The access list is incomplete while the patch is applied.
        /// </para>
        /// <para>
        /// A device displays the delimiter of a banner as ^C, but reads a ^C that is pasted as a ^ followed by the letter C. The new banners in a patch have a different delimiter, such as ^.
        /// </para>
        /// <para>
        /// Removing a command can also remove other commands on the device. For example, 'no neighbor 10.0.0.1 remote-as 65001' removes every command of that neighbor, and the patch does not add them again.
        /// After the patch is applied, read the configuration from the device and compare it again, until the patch is empty. The configure replace command of IOS also makes more than one pass.
        /// </para>
        /// </remarks>
        public ComparisionContext Patch()
        {
            var sectionsToMove = FindSectionsToMove();

            // select sections that are unique to the first ConfigurationSection
            // reverse the order, so that children are removed before their parent, and commands are removed before the ones that they depend on
            var sections = Merged
                .Section
                .Descendants()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.First || sectionsToMove.Contains(item))
                .Reverse();

            var patch = new ConfigurationSection();
            var memberships = new Dictionary<ConfigurationSection, SectionMembership>();
            var patchSections = new Dictionary<ConfigurationSection, ConfigurationSection>();
            var removedGroups = new HashSet<string>();
            var newCommandPrefixes = new Dictionary<ConfigurationSection, HashSet<string>>();
            foreach (var section in sections)
            {
                var removalCommand = GetRemovalCommand(section, newCommandPrefixes);
                if (removalCommand == null)
                    continue;

                // removing one entry removes all of them
                var group = OrderedCommands.GetGroup(GetSourceParent(section), section.Command);
                if (group != null && OrderedCommands.IsRemovedAsGroup(group))
                {
                    if (!removedGroups.Add(group))
                        continue;

                    removalCommand = $"no {group}";
                }

                // ensure that the context is correct by rendering parent nodes
                var parent = patch;
                foreach (var ancestor in section.Ancestors())
                {
                    if (!patchSections.TryGetValue(ancestor, out var existingParent))
                    {
                        parent = parent.AddCopy(ancestor);
                        patchSections.Add(ancestor, parent);

                        // the parent can be in both, even if the command that is removed is not
                        memberships[parent] = Merged.SectionMatch[ancestor];
                    }
                    else
                        parent = existingParent;
                }

                var sectionToRemove = parent.Add(removalCommand);
                memberships[sectionToRemove] = SectionMembership.First;
            }

            // add sections that are unique to the second ConfigurationSection
            // the commands that remove something have to come first, so start again with new parents
            patchSections.Clear();
            sections = GetSectionsInSecondOrder()
                .Where(item => Merged.SectionMatch[item] == SectionMembership.Second || (sectionsToMove.Count > 0 && Merged.SectionMatch[item] != SectionMembership.First && item.AncestorsAndSelf().Any(sectionsToMove.Contains)));

            foreach (var section in sections)
            {
                // ensure that the context is correct by rendering parent nodes
                var parent = patch;
                foreach (var ancestor in section.AncestorsAndSelf())
                {
                    if (!patchSections.TryGetValue(ancestor, out var existingParent))
                    {
                        parent = parent.AddCopy(TextCommands.ReplaceDisplayedDelimiter(ancestor.Line!, GetSourceParent(ancestor).IsRoot, false));
                        patchSections.Add(ancestor, parent);

                        memberships[parent] = ancestor == section ? SectionMembership.Second : Merged.SectionMatch[ancestor];
                    }
                    else
                        parent = existingParent;
                }
            }

            return new ComparisionContext(patch, memberships);
        }

        /// <summary>
        /// Gets the parent that a merged section has in its own configuration.
        /// The root of the merged configuration stands for the section that was compared, such as an access list.
        /// </summary>
        private ConfigurationSection GetSourceParent(ConfigurationSection section)
        {
            return section.Parent == Merged.Section ? _comparedSection : section.Parent!;
        }

        /// <summary>
        /// Gets the sections of the second configuration, in an order where a command comes after the commands that it depends on.
        /// For example, 'neighbor 10.0.0.1 activate' in an address family has to come after 'neighbor 10.0.0.1 remote-as 65001'.
        /// </summary>
        /// <remarks>
        /// The children of a section are in the order of the second configuration. The top level commands are in the order of the merged configuration.
        /// </remarks>
        private IEnumerable<ConfigurationSection> GetSectionsInSecondOrder()
        {
            var positions = new Dictionary<ConfigurationSection, int>(_sectionsInSecondOrder.Count);
            foreach (var section in _sectionsInSecondOrder)
                positions.Add(section, positions.Count);

            var remainingSections = new Stack<ConfigurationSection>();
            remainingSections.Push(Merged.Section);

            while (remainingSections.TryPop(out var section))
            {
                if (section != Merged.Section)
                    yield return section;

                var children = section.Children().Where(positions.ContainsKey);

                if (section != Merged.Section || !_comparedSection.IsRoot)
                    children = children.OrderBy(child => positions[child]);

                // the last one that is pushed is the first one that is returned
                foreach (var child in children.Reverse())
                    remainingSections.Push(child);
            }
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
                .Select(section => (Section: section, Group: OrderedCommands.GetGroup(GetSourceParent(section), section.Command)))
                .Where(item => item.Group != null)
                .GroupBy(item => (item.Section.Parent, item.Group), item => item.Section);

            foreach (var orderedGroup in orderedGroups)
            {
                // a certificate cannot be changed, so it has to be removed and added again
                if (OrderedCommands.HasTextLines(orderedGroup.Key.Group!))
                {
                    if (orderedGroup.All(section => Merged.SectionMatch[section] == SectionMembership.Both))
                        continue;

                    // when two certificates are compared directly, the patch only has the text
                    if (orderedGroup.Key.Parent == Merged.Section)
                        sectionsToMove.UnionWith(orderedGroup.Where(section => Merged.SectionMatch[section] != SectionMembership.First));
                    else if (Merged.SectionMatch[orderedGroup.Key.Parent!] == SectionMembership.Both)
                        sectionsToMove.Add(orderedGroup.Key.Parent!);

                    continue;
                }

                // new commands are added to the end, so the commands that belong after a new command have to be moved
                var sectionsAfterNew = orderedGroup
                    .SkipWhile(section => Merged.SectionMatch[section] != SectionMembership.Second)
                    .Where(section => Merged.SectionMatch[section] == SectionMembership.Both)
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
        /// <param name="section">The section to remove</param>
        /// <param name="newCommandPrefixes">The start of the new commands of each parent, which is filled in when it is needed</param>
        /// <returns>The command, or null if there is nothing to remove</returns>
        private string? GetRemovalCommand(ConfigurationSection section, Dictionary<ConfigurationSection, HashSet<string>> newCommandPrefixes)
        {
            var command = section.Command;
            var sourceParent = GetSourceParent(section);

            // the text of a certificate is removed together with the certificate
            if (OrderedCommands.HasTextLines(sourceParent.Command))
                return null;

            // a banner is removed without its text
            if (TextCommands.GetName(command, sourceParent.IsRoot) is { } textCommandName)
                return $"no {textCommandName}";

            // these mark the end of the configuration, a certificate, or a section such as an address family, and cannot be negated
            if (command is "end" or "quit" or "exit" || command.StartsWith("exit-", StringComparison.Ordinal))
                return null;

            if (!command.StartsWith("no ", StringComparison.Ordinal))
                return $"no {command}";

            var positiveCommand = command[3..];

            // the positive form needs an address, so there is nothing to remove
            if (positiveCommand == "ip address")
                return null;

            // the positive form is replaced by a new command, such as 'no description' by 'description test'
            if (!newCommandPrefixes.TryGetValue(section.Parent!, out var prefixes))
                newCommandPrefixes.Add(section.Parent!, prefixes = GetNewCommandPrefixes(section.Parent!));

            return prefixes.Contains(positiveCommand) ? null : positiveCommand;
        }

        /// <summary>
        /// Gets the start of every command that is new in a section, up to each of its words.
        /// For 'description test' these are 'description' and 'description test'.
        /// </summary>
        private HashSet<string> GetNewCommandPrefixes(ConfigurationSection parent)
        {
            var prefixes = new HashSet<string>();

            foreach (var section in parent.Children().Where(item => Merged.SectionMatch[item] == SectionMembership.Second))
            {
                var command = section.Command;
                prefixes.Add(command);

                for (var wordEndIndex = command.IndexOf(' '); wordEndIndex >= 0; wordEndIndex = command.IndexOf(' ', wordEndIndex + 1))
                    prefixes.Add(command[..wordEndIndex]);
            }

            return prefixes;
        }

        /// <summary>
        /// Creates a configuration from the sections with one of the memberships, and the ancestors that are needed to give them context
        /// </summary>
        private ComparisionContext GenerateDeltaSection(params SectionMembership[] includedMemberships)
        {
            var mergedSection = new ConfigurationSection();
            var memberships = new Dictionary<ConfigurationSection, SectionMembership>();

            // construct a new ConfigurationSection that contains the matched nodes and ancestors
            var sectionMapping = new Dictionary<ConfigurationSection, ConfigurationSection> { [Merged.Section] = mergedSection };
            var missingSections = new Stack<ConfigurationSection>();

            foreach (var sourceSection in Merged.Section.Descendants())
            {
                if (Array.IndexOf(includedMemberships, Merged.SectionMatch[sourceSection]) < 0)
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
                    parent = parent.AddCopy(missingSection);
                    sectionMapping[missingSection] = parent;
                    memberships[parent] = Merged.SectionMatch[missingSection];
                }
            }

            return new ComparisionContext(mergedSection, memberships);
        }
    }
}
