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
    ///     The indent level of the line that was removed together with the lines below it, or null if the current line is not one of them
    /// </summary>
    private int? _removedIndentionLevel;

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

    public FixupState(ConfigurationOptions options, string configuration, List<SourceLine> lines)
    {
        Options = options;
        Lines = lines;
        _defaultIndention = new string(' ', FindIndentionStep(configuration, lines));
    }

    /// <summary>
    ///     Lets every fixup change the line at a position
    /// </summary>
    /// <returns>The line with the changes, or null if it was removed together with the line above it</returns>
    public LineContext? ApplyToLine(List<OpenSection> openSections, int position, int indentionLevel, string command)
    {
        while (Lines[LineIndex].Position < position)
            LineIndex++;

        // the removed lines also end at the first line that is not indented more
        if (indentionLevel > _removedIndentionLevel)
            return null;

        _removedIndentionLevel = null;

        // a block ends at the first line that is not indented more than the line that it was moved with
        while (_shiftedBlocks.TryPeek(out var shiftedBlock) && indentionLevel <= shiftedBlock.IndentionLevel)
            _shiftedBlocks.Pop();

        var shiftedIndentionLevel = indentionLevel + GetShift(indentionLevel);
        var sourceIndentionLevel = Lines[LineIndex].IndentionLevel;

        var parentIndex = ConfigurationSection.FindParentIndex(openSections, shiftedIndentionLevel, command);

        // the quit command can be indented less than the certificate that it closes
        shiftedIndentionLevel = Math.Max(shiftedIndentionLevel, openSections[parentIndex].IndentionLevel);

        var context = new LineContext(this, openSections, parentIndex, shiftedIndentionLevel, indentionLevel, sourceIndentionLevel + GetShift(sourceIndentionLevel), command);

        foreach (var fixup in Options.Fixups)
        {
            context.CurrentFixup = fixup;
            fixup.OnLine(context);

            if (context.IsRemoved)
                break;
        }

        if (context.RemovesChildren)
            _removedIndentionLevel = context.BlockIndentionLevel;

        // a block also ends when a line in it is moved out of it, or when a comment that is not in it is changed to a command
        while (_shiftedBlocks.TryPeek(out var openBlock) && (context.IndentionLevel <= openBlock.ShiftedIndentionLevel || context.BlockIndentionLevel <= openBlock.IndentionLevel))
            _shiftedBlocks.Pop();

        if (context.ChildShift is { } childShift)
            _shiftedBlocks.Push(new ShiftedBlock(context.BlockIndentionLevel, context.IndentionLevel, childShift));

        return context;
    }

    /// <summary>
    ///     Gets the number of characters that a line is moved by, which depends on the innermost block that the line is in
    /// </summary>
    private int GetShift(int indentionLevel)
    {
        return _shiftedBlocks.FirstOrDefault(block => block.IndentionLevel < indentionLevel).Shift;
    }

    /// <summary>
    ///     Lets every fixup change the whole configuration
    /// </summary>
    public void ApplyToConfiguration(ConfigurationSection configuration)
    {
        // most fixups only change lines, and then there is nothing to copy or compare
        var fixups = Options.Fixups.Where(OverridesOnParsed).ToList();
        if (fixups.Count == 0)
            return;

        var originalConfiguration = configuration.CloneSelf(configuration);

        foreach (var fixup in fixups)
        {
            fixup.OnParsed(configuration);

            // most fixups do not change most configurations, and this is much faster than comparing them
            if (HaveSameCommands(originalConfiguration, configuration))
                continue;

            RecordDifferences(fixup, originalConfiguration, configuration);
            originalConfiguration = configuration.CloneSelf(configuration);
        }
    }

    private static bool OverridesOnParsed(ConfigurationFixup fixup)
    {
        Action<ConfigurationSection> onParsed = fixup.OnParsed;

        return onParsed.Method.DeclaringType != typeof(ConfigurationFixup);
    }

    /// <summary>
    ///     Gets the whitespace between a section and its children, so that a new child lines up with the ones that are already there
    /// </summary>
    public string GetChildIndention(ConfigurationSection section)
    {
        return section.LastCommandIndention ?? _defaultIndention;
    }

    /// <summary>
    ///     Records what a fixup removed, added, and moved. This includes comments and the text of banners, which are ignored when configurations are compared.
    /// </summary>
    private void RecordDifferences(ConfigurationFixup fixup, ConfigurationSection originalConfiguration, ConfigurationSection configuration)
    {
        var (removedSections, remainingOriginalPaths) = FindMissingSections(originalConfiguration, configuration);
        var (addedSections, remainingPaths) = FindMissingSections(configuration, originalConfiguration);

        foreach (var section in removedSections)
            AppliedFixups.Add(new AppliedFixup(fixup, null, $"removed {section.Path}"));

        foreach (var section in addedSections)
            AppliedFixups.Add(new AppliedFixup(fixup, null, $"added {section.Path}"));

        if (!remainingOriginalPaths.SequenceEqual(remainingPaths))
            AppliedFixups.Add(new AppliedFixup(fixup, null, "changed the order of the commands"));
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

    /// <summary>
    ///     Finds the number of characters that the configuration uses for each level.
    ///     This is the largest number that almost all of the differences between a line and the line that it belongs to are a multiple of.
    /// </summary>
    /// <remarks>
    ///     A line at the wrong level still differs by a multiple of it. The most common difference can be too large, since the children of a line that is not indented enough differ by two levels.
    /// </remarks>
    private static int FindIndentionStep(string configuration, List<SourceLine> lines)
    {
        var lineCounts = new Dictionary<int, int>();
        var openIndentionLevels = new Stack<int>();
        var textEndPosition = 0;
        int? textIndentionLevel = null;

        for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            var line = lines[lineIndex];

            // the indention of text and comments does not mean anything
            if (line.Position < textEndPosition || line.Command.Length == 0 || ConfigurationSection.StartsWithCommentCharacter(line.Command))
                continue;

            if (line.IndentionLevel > textIndentionLevel)
                continue;

            textIndentionLevel = OrderedCommands.HasTextLines(line.Command) ? line.IndentionLevel : null;

            while (openIndentionLevels.TryPeek(out var indentionLevel) && indentionLevel >= line.IndentionLevel)
                openIndentionLevels.Pop();

            var isTopLevel = !openIndentionLevels.TryPeek(out var parentIndentionLevel);

            if (!isTopLevel)
            {
                var step = line.IndentionLevel - parentIndentionLevel;
                lineCounts[step] = lineCounts.GetValueOrDefault(step) + 1;
            }

            openIndentionLevels.Push(line.IndentionLevel);

            var nextPosition = lineIndex + 1 < lines.Count ? lines[lineIndex + 1].Position : configuration.Length;
            textEndPosition = TextCommands.FindTextEnd(configuration, line.Command, nextPosition, isTopLevel);
        }

        var minimumLineCount = lineCounts.Values.Sum() * 0.9;

        return lineCounts
            .Keys
            .OrderDescending()
            .FirstOrDefault(step => lineCounts.Where(item => item.Key % step == 0).Sum(item => item.Value) >= minimumLineCount, 1);
    }

    /// <summary>
    ///     The lines that are indented more than a line that was moved together with its children
    /// </summary>
    /// <param name="IndentionLevel">The indent level of the line that was moved, the way that the device wrote it</param>
    /// <param name="ShiftedIndentionLevel">The indent level that the line was moved to</param>
    /// <param name="Shift">The number of characters that the lines below it are moved by</param>
    private readonly record struct ShiftedBlock(int IndentionLevel, int ShiftedIndentionLevel, int Shift);
}
