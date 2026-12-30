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
        /// Removing a command can also remove other commands on the device. For example, 'no neighbor 10.0.0.1 remote-as 65001' removes every command of that neighbor. The patch adds them again when one of the <see cref="PatchOptions.Fixups"/> knows about it.
        /// The built-in fixups do not know about every command that does this. After the patch is applied, read the configuration from the device and compare it again, until the patch is empty. The configure replace command of IOS also makes more than one pass.
        /// </para>
        /// </remarks>
        public PatchResult Patch()
        {
            return Patch(new PatchOptions());
        }

        /// <inheritdoc cref="Patch()"/>
        /// <param name="options">The fixups to use, which can be different from the built-in ones</param>
        public PatchResult Patch(PatchOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            return new PatchBuilder(Merged, _comparedSection, _sectionsInSecondOrder, options).Build();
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
