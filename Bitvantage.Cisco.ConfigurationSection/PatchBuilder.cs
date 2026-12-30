/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Generates the commands that change one configuration to another one
/// </summary>
internal class PatchBuilder
{
    private readonly ConfigurationSection _comparedSection;
    private readonly List<ConfigurationSection> _sectionsInSecondOrder;
    private readonly IReadOnlyList<PatchFixup> _fixups;

    /// <summary>
    ///     The commands that the patch removes and adds. A command that is replaced by itself, such as a class that is moved, is in both.
    /// </summary>
    private readonly Dictionary<ConfigurationSection, RemovedCommand> _removedCommands = new();
    private readonly Dictionary<ConfigurationSection, AddedCommand> _addedCommands = new();

    /// <summary>
    ///     The commands that the fixups were not called for yet
    /// </summary>
    private readonly Queue<PatchCommand> _pendingCommands = new();

    /// <summary>
    ///     The lines that the fixups changed the removal of a command to, and the section that they are in
    /// </summary>
    private readonly HashSet<(ConfigurationSection Parent, string Line)> _removalLines = new();

    /// <summary>
    ///     The start of the new commands of each section, which is filled in when it is needed
    /// </summary>
    private readonly Dictionary<ConfigurationSection, HashSet<string>> _newCommandPrefixes = new();

    /// <summary>
    ///     The sections that the current fixup added or removed again
    /// </summary>
    private readonly List<(ConfigurationSection Section, string Description)> _changedSections = new();

    private readonly List<AppliedPatchFixup> _appliedFixups = new();

    /// <summary>
    ///     The commands that a fixup skipped in a section, which are recorded together since a certificate has a lot of lines
    /// </summary>
    private readonly Dictionary<(PatchFixup Fixup, ConfigurationSection Parent, bool IsRemoved), (int RecordIndex, int CommandCount)> _skippedCommands = new();

    /// <summary>
    ///     The removal lines that are recorded, since the same line can remove every entry of an access list
    /// </summary>
    private readonly HashSet<(PatchFixup Fixup, ConfigurationSection Parent, string Line)> _recordedRemovalLines = new();

    /// <param name="merged">The union of both configurations</param>
    /// <param name="comparedSection">The section that was compared, which the root of the merged configuration stands for</param>
    /// <param name="sectionsInSecondOrder">The merged sections that are in the second configuration, with the children of each section in the order of the second configuration</param>
    /// <param name="options">The fixups to use</param>
    public PatchBuilder(ComparisionContext merged, ConfigurationSection comparedSection, List<ConfigurationSection> sectionsInSecondOrder, PatchOptions options)
    {
        Merged = merged;
        _comparedSection = comparedSection;
        _sectionsInSecondOrder = sectionsInSecondOrder;
        _fixups = options.Fixups;
    }

    public ComparisionContext Merged { get; }

    public PatchResult Build()
    {
        FindChanges();

        while (_pendingCommands.TryDequeue(out var command))
            ApplyFixups(command);

        var patch = new ComparisionContext(new ConfigurationSection(), new Dictionary<ConfigurationSection, SectionMembership>());

        // the commands that remove something have to come first
        WriteRemovedCommands(patch);
        WriteAddedCommands(patch);

        foreach (var fixup in _fixups)
            ApplyToPatch(fixup, patch);

        return new PatchResult(patch, _appliedFixups);
    }

    /// <summary>
    ///     Gets the parent that a merged section has in its own configuration.
    ///     The root of the merged configuration stands for the section that was compared, such as an access list.
    /// </summary>
    public ConfigurationSection GetSourceParent(ConfigurationSection section)
    {
        return section.Parent == Merged.Section ? _comparedSection : section.Parent!;
    }

    /// <summary>
    ///     Adds a section again after the device removed it
    /// </summary>
    public void Restore(ConfigurationSection section)
    {
        ThrowIfNotMerged(section);

        if (Add(section))
            _changedSections.Add((section, "added again"));
    }

    /// <summary>
    ///     Removes a section and adds it again
    /// </summary>
    public void Recreate(ConfigurationSection section)
    {
        // when two certificates are compared directly, the patch only has the text
        if (section == Merged.Section)
        {
            foreach (var child in section.Children())
                Restore(child);

            return;
        }

        ThrowIfNotMerged(section);

        if (Merged.SectionMatch[section] != SectionMembership.Both || _removedCommands.ContainsKey(section))
            return;

        Move(section);
        _changedSections.Add((section, "removed and added again"));

        // a new command is added to the end, so the commands that belong after it also have to be moved
        if (GetGroup(section) is not { } group)
            return;

        foreach (var sibling in section.Parent!.Children().SkipWhile(sibling => sibling != section))
            if (Merged.SectionMatch[sibling] == SectionMembership.Both && GetGroup(sibling) == group)
                Move(sibling);
    }

    /// <summary>
    ///     Remembers a line that removes a command
    /// </summary>
    /// <returns>True if the line is new in the section</returns>
    public bool AddRemovalLine(ConfigurationSection section, string line)
    {
        return _removalLines.Add((section.Parent!, line));
    }

    private void ThrowIfNotMerged(ConfigurationSection section)
    {
        ArgumentNullException.ThrowIfNull(section);

        if (!Merged.SectionMatch.ContainsKey(section))
            throw new ArgumentException("The section is not in the merged configuration", nameof(section));
    }

    private string? GetGroup(ConfigurationSection section)
    {
        return OrderedCommands.GetGroup(GetSourceParent(section), section.Command);
    }

    private void Remove(ConfigurationSection section)
    {
        if (_removedCommands.ContainsKey(section))
            return;

        var command = new RemovedCommand(this, section, GetRemovalLine(section));
        _removedCommands.Add(section, command);
        _pendingCommands.Enqueue(command);
    }

    /// <summary>
    ///     Adds a section with everything below it, except for what is not in the second configuration
    /// </summary>
    /// <returns>True if the section was not added before</returns>
    private bool Add(ConfigurationSection section)
    {
        if (Merged.SectionMatch[section] == SectionMembership.First || _addedCommands.ContainsKey(section))
            return false;

        foreach (var addedSection in section.DescendantsAndSelf())
        {
            if (Merged.SectionMatch[addedSection] == SectionMembership.First || _addedCommands.ContainsKey(addedSection))
                continue;

            var command = new AddedCommand(this, addedSection);
            _addedCommands.Add(addedSection, command);
            _pendingCommands.Enqueue(command);
        }

        return true;
    }

    private void Move(ConfigurationSection section)
    {
        Remove(section);
        Add(section);
    }

    /// <summary>
    ///     Finds everything that has to be removed or added to get from one configuration to the other one
    /// </summary>
    private void FindChanges()
    {
        var sectionsToMove = FindSectionsToMove();
        var sections = Merged.Section.Descendants().ToList();

        foreach (var section in sections)
        {
            var membership = Merged.SectionMatch[section];

            if (membership == SectionMembership.First)
                Remove(section);
            else if (membership == SectionMembership.Second)
                Add(section);
            else if (sectionsToMove.Contains(section))
                Move(section);
        }
    }

    /// <summary>
    ///     Finds the sections that are in both, but have to be removed and added again to end up in the right order.
    ///     New commands are added to the end, so the commands that belong after a new command have to be moved.
    /// </summary>
    private HashSet<ConfigurationSection> FindSectionsToMove()
    {
        return Merged
            .Section
            .Descendants()
            .Select(section => (Section: section, Group: GetGroup(section)))
            .Where(item => item.Group != null)
            .GroupBy(item => (item.Section.Parent, item.Group), item => item.Section)
            .SelectMany(orderedGroup => orderedGroup.SkipWhile(section => Merged.SectionMatch[section] != SectionMembership.Second))
            .Where(section => Merged.SectionMatch[section] == SectionMembership.Both)
            .ToHashSet();
    }

    /// <summary>
    ///     Gets the line that removes most commands
    /// </summary>
    /// <returns>The line, or null if there is nothing to remove</returns>
    private string? GetRemovalLine(ConfigurationSection section)
    {
        var command = section.Command;

        if (!command.StartsWith("no ", StringComparison.Ordinal))
            return $"no {command}";

        var positiveCommand = command[3..];

        // the positive form is replaced by a new command, such as 'no description' by 'description test'
        if (!_newCommandPrefixes.TryGetValue(section.Parent!, out var prefixes))
            _newCommandPrefixes.Add(section.Parent!, prefixes = GetNewCommandPrefixes(section.Parent!));

        return prefixes.Contains(positiveCommand) ? null : positiveCommand;
    }

    /// <summary>
    ///     Gets the start of every command that is new in a section, up to each of its words.
    ///     For 'description test' these are 'description' and 'description test'.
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
    ///     Lets every fixup change a command, and records what they did
    /// </summary>
    private void ApplyFixups(PatchCommand command)
    {
        foreach (var fixup in _fixups)
        {
            var previousLine = command.PatchLine;
            _changedSections.Clear();

            if (command is RemovedCommand removedCommand)
                fixup.OnRemove(removedCommand);
            else
                fixup.OnAdd((AddedCommand)command);

            if (command.PatchLine != previousLine)
                RecordLine(fixup, command);

            foreach (var (section, description) in _changedSections)
                _appliedFixups.Add(new AppliedPatchFixup(fixup, section.Path, $"{description} because of {command.Section.Path}"));
        }
    }

    /// <summary>
    ///     Records that a fixup changed the line of a command
    /// </summary>
    private void RecordLine(PatchFixup fixup, PatchCommand command)
    {
        var isRemoved = command is RemovedCommand;
        var action = isRemoved ? "removed" : "added";
        var parent = command.Section.Parent!;

        if (command.PatchLine is { } line)
        {
            // the text of a banner is not part of the description
            if (!isRemoved || _recordedRemovalLines.Add((fixup, parent, line)))
                _appliedFixups.Add(new AppliedPatchFixup(fixup, command.Section.Path, $"{action} with '{line.Split('\n', '\r')[0]}'"));

            return;
        }

        var key = (fixup, parent, isRemoved);

        if (_skippedCommands.TryGetValue(key, out var skipped))
        {
            _skippedCommands[key] = skipped with { CommandCount = skipped.CommandCount + 1 };
            _appliedFixups[skipped.RecordIndex] = new AppliedPatchFixup(fixup, parent.IsRoot ? null : parent.Path, $"{skipped.CommandCount + 1} commands not {action}");
        }
        else
        {
            _skippedCommands.Add(key, (_appliedFixups.Count, 1));
            _appliedFixups.Add(new AppliedPatchFixup(fixup, command.Section.Path, $"not {action}"));
        }
    }

    /// <summary>
    ///     Lets a fixup change the whole patch, and records what it did
    /// </summary>
    private void ApplyToPatch(PatchFixup fixup, ComparisionContext patch)
    {
        Action<ComparisionContext> onPatched = fixup.OnPatched;

        // most fixups do not change the whole patch, and then there is nothing to copy or compare
        if (onPatched.Method.DeclaringType == typeof(PatchFixup))
            return;

        var originalSection = patch.Section.CloneSelf(patch.Section);

        fixup.OnPatched(patch);

        foreach (var description in ConfigurationDifference.Describe(originalSection, patch.Section))
            _appliedFixups.Add(new AppliedPatchFixup(fixup, null, description));

        var sections = patch.Section.Descendants().ToHashSet();

        foreach (var section in sections)
            patch.SectionMatch.TryAdd(section, SectionMembership.Second);

        foreach (var section in patch.SectionMatch.Keys.Where(section => !sections.Contains(section)).ToList())
            patch.SectionMatch.Remove(section);
    }

    /// <summary>
    ///     Writes the commands that remove something, in reverse order.
    ///     The children are removed before their parent, and the commands before the ones that they depend on.
    /// </summary>
    private void WriteRemovedCommands(ComparisionContext patch)
    {
        var patchSections = new Dictionary<ConfigurationSection, ConfigurationSection>();
        var writtenLines = new HashSet<(ConfigurationSection Parent, string Line)>();

        foreach (var section in Merged.Section.Descendants().Reverse())
        {
            if (!_removedCommands.TryGetValue(section, out var command) || command.PatchLine is not { } line)
                continue;

            // the same line can remove more than one command, such as the entries of an access list
            if (!writtenLines.Add((section.Parent!, line)))
                continue;

            var parent = patch.Section;
            foreach (var ancestor in section.Ancestors())
                parent = GetOrAddPatchSection(patch, patchSections, parent, ancestor, ancestor.Line!, Merged.SectionMatch[ancestor]);

            patch.SectionMatch[parent.Add(line)] = SectionMembership.First;
        }
    }

    /// <summary>
    ///     Writes the commands that add something
    /// </summary>
    private void WriteAddedCommands(ComparisionContext patch)
    {
        if (_addedCommands.Count == 0)
            return;

        // the sections are written again, since everything has to come after the commands that remove something
        var patchSections = new Dictionary<ConfigurationSection, ConfigurationSection>();

        foreach (var section in GetSectionsInSecondOrder())
        {
            if (!_addedCommands.ContainsKey(section))
                continue;

            var ancestors = section.AncestorsAndSelf().ToList();

            if (ancestors.Exists(ancestor => _addedCommands.TryGetValue(ancestor, out var command) && command.PatchLine == null))
                continue;

            var parent = patch.Section;
            foreach (var ancestor in ancestors)
                parent = _addedCommands.TryGetValue(ancestor, out var command)
                    ? GetOrAddPatchSection(patch, patchSections, parent, ancestor, command.PatchLine!, SectionMembership.Second)
                    : GetOrAddPatchSection(patch, patchSections, parent, ancestor, ancestor.Line!, Merged.SectionMatch[ancestor]);
        }
    }

    /// <summary>
    ///     Gets the section of a patch that belongs to a merged section, and adds it if it is not there yet
    /// </summary>
    private static ConfigurationSection GetOrAddPatchSection(ComparisionContext patch, Dictionary<ConfigurationSection, ConfigurationSection> patchSections, ConfigurationSection parent, ConfigurationSection section, string line, SectionMembership membership)
    {
        if (patchSections.TryGetValue(section, out var patchSection))
            return patchSection;

        patchSection = parent.AddCopy(line);
        patchSections.Add(section, patchSection);
        patch.SectionMatch[patchSection] = membership;

        return patchSection;
    }

    /// <summary>
    ///     Gets the sections of the second configuration, in an order where a command comes after the commands that it depends on.
    ///     For example, 'neighbor 10.0.0.1 activate' in an address family has to come after 'neighbor 10.0.0.1 remote-as 65001'.
    /// </summary>
    /// <remarks>
    ///     The children of a section are in the order of the second configuration. The top level commands are in the order of the merged configuration.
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
}
