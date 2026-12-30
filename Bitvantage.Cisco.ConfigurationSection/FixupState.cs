/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Keeps track of the fixups while a configuration is parsed
/// </summary>
internal class FixupState
{
    /// <summary>
    ///     The blocks that were moved together with the line above them, starting with the outermost one
    /// </summary>
    private readonly Stack<ShiftedBlock> _shiftedBlocks = new();

    /// <summary>
    ///     The whitespace that this configuration uses for each level
    /// </summary>
    private readonly string _defaultIndention;

    public ConfigurationOptions Options { get; }

    public List<SourceLine> Lines { get; }

    /// <summary>
    ///     The index of the line that is being parsed
    /// </summary>
    public int LineIndex { get; private set; }

    public List<AppliedFixup> AppliedFixups { get; } = new();

    public FixupState(ConfigurationOptions options, List<SourceLine> lines)
    {
        Options = options;
        Lines = lines;
        _defaultIndention = new string(' ', FindIndentionStep(lines));
    }

    /// <summary>
    ///     Lets every fixup change the line at a position
    /// </summary>
    public LineContext ApplyToLine(List<OpenSection> openSections, int position, int indentionLevel, string command)
    {
        while (Lines[LineIndex].Position < position)
            LineIndex++;

        // a block ends at the first line that is not indented more than the line that it was moved with
        while (_shiftedBlocks.TryPeek(out var shiftedBlock) && indentionLevel <= shiftedBlock.IndentionLevel)
            _shiftedBlocks.Pop();

        var currentShift = _shiftedBlocks.TryPeek(out var currentBlock) ? currentBlock.Shift : 0;
        var shiftedIndentionLevel = indentionLevel + currentShift;

        var context = new LineContext(this, openSections, ConfigurationSection.FindParentIndex(openSections, shiftedIndentionLevel, command), shiftedIndentionLevel, Lines[LineIndex].IndentionLevel + currentShift, command);

        foreach (var fixup in Options.Fixups)
        {
            context.CurrentFixup = fixup;
            fixup.OnLine(context);

            if (context.IsRemoved)
                break;
        }

        // a block also ends when a line in it is moved out of it
        while (_shiftedBlocks.TryPeek(out var openBlock) && context.IndentionLevel <= openBlock.ShiftedIndentionLevel)
            _shiftedBlocks.Pop();

        if (context.ChildShift != 0)
            _shiftedBlocks.Push(new ShiftedBlock(indentionLevel, context.IndentionLevel, currentShift + context.ChildShift));

        return context;
    }

    /// <summary>
    ///     Lets every fixup change the whole configuration
    /// </summary>
    public void ApplyToConfiguration(ConfigurationSection configuration)
    {
        var originalConfiguration = configuration.CloneSelf(configuration);

        foreach (var fixup in Options.Fixups)
        {
            fixup.OnParsed(configuration);

            // most fixups do not change most configurations, and this is much faster than comparing them
            if (HaveSameCommands(originalConfiguration, configuration))
                continue;

            RecordDifferences(fixup, originalConfiguration, configuration);
            originalConfiguration = configuration.CloneSelf(configuration);
        }
    }

    /// <summary>
    ///     Gets the whitespace between a section and its children, so that a new child lines up with the ones that are already there
    /// </summary>
    public string GetChildIndention(ConfigurationSection section)
    {
        return section.LastChildIndention ?? _defaultIndention;
    }

    private void RecordDifferences(ConfigurationFixup fixup, ConfigurationSection originalConfiguration, ConfigurationSection configuration)
    {
        var differences = ConfigurationSection.Compare(originalConfiguration, configuration).Merged;
        var recordedCount = AppliedFixups.Count;

        foreach (var section in differences.Section.Descendants())
        {
            var membership = differences.SectionMatch[section];

            if (membership == SectionMembership.Both)
                continue;

            // the children of a section that was added or removed are not separate changes
            if (section.Parent is { IsRoot: false } parent && differences.SectionMatch[parent] == membership)
                continue;

            AppliedFixups.Add(new AppliedFixup(fixup, null, $"{(membership == SectionMembership.First ? "removed" : "added")} {section.Path}"));
        }

        // the comparison ignores these
        if (AppliedFixups.Count == recordedCount)
            AppliedFixups.Add(new AppliedFixup(fixup, null, "changed the comments or the order of the commands"));
    }

    private static bool HaveSameCommands(ConfigurationSection first, ConfigurationSection second)
    {
        return first
            .Descendants()
            .Select(section => (section.Line, section.Depth))
            .SequenceEqual(second.Descendants().Select(section => (section.Line, section.Depth)));
    }

    /// <summary>
    ///     Finds the number of characters that the configuration uses for each level.
    ///     This is the largest number that almost all of the indented lines are a multiple of.
    /// </summary>
    /// <remarks>
    ///     A line at the wrong level is still a multiple of it. The lines that are not a multiple are usually the text of a banner.
    /// </remarks>
    private static int FindIndentionStep(List<SourceLine> lines)
    {
        var indentionLevels = lines
            .Where(line => line.Command.Length > 0 && line.IndentionLevel > 0)
            .GroupBy(line => line.IndentionLevel)
            .Select(group => (IndentionLevel: group.Key, LineCount: group.Count()))
            .ToList();

        var minimumLineCount = indentionLevels.Sum(level => level.LineCount) * 0.9;

        return indentionLevels
            .Select(level => level.IndentionLevel)
            .OrderDescending()
            .FirstOrDefault(step => indentionLevels.Where(level => level.IndentionLevel % step == 0).Sum(level => level.LineCount) >= minimumLineCount, 1);
    }

    /// <summary>
    ///     The lines that are indented more than a line that was moved together with its children
    /// </summary>
    /// <param name="IndentionLevel">The indent level of the line that was moved, the way that the device wrote it</param>
    /// <param name="ShiftedIndentionLevel">The indent level that the line was moved to</param>
    /// <param name="Shift">The number of characters that the lines below it are moved by</param>
    private readonly record struct ShiftedBlock(int IndentionLevel, int ShiftedIndentionLevel, int Shift);
}
