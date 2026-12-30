/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A line that is about to be added to a configuration, and everything that is known about it.
///     The methods change how the line is parsed, and record the change in <see cref="ConfigurationSection.AppliedFixups" />.
/// </summary>
public class LineContext
{
    private readonly FixupState _state;

    /// <summary>
    ///     The indent level that this line is parsed with if it is a comment that is changed to a command, which can be different from the level of the comment
    /// </summary>
    private readonly int _uncommentedIndentionLevel;

    /// <summary>
    ///     The sections that the line can belong to, starting with the root
    /// </summary>
    private readonly List<OpenSection> _openSections;

    /// <summary>
    ///     The fixup that is using the context, which is recorded with its changes
    /// </summary>
    internal ConfigurationFixup? CurrentFixup { get; set; }

    /// <summary>
    ///     The index of the parent in the open sections
    /// </summary>
    internal int ParentIndex { get; private set; }

    /// <summary>
    ///     The indent level that the line is parsed with
    /// </summary>
    internal int IndentionLevel { get; private set; }

    /// <summary>
    ///     The indent level that the line has in the text. The lines below it are the ones that are indented more.
    /// </summary>
    internal int BlockIndentionLevel { get; private set; }

    /// <summary>
    ///     The number of characters that the lines below this one are moved by, or null if only this line is moved
    /// </summary>
    internal int? ChildShift { get; private set; }

    internal bool IsMoved { get; private set; }

    internal bool IsRemoved { get; private set; }

    /// <summary>
    ///     True if the lines below this one that are indented more are also removed
    /// </summary>
    internal bool RemovesChildren { get; private set; }

    /// <summary>
    ///     Every line of the text that is being parsed, including blank lines and lines that were already parsed
    /// </summary>
    public IReadOnlyList<SourceLine> Lines => _state.Lines;

    /// <summary>
    ///     The index of this line in <see cref="Lines" />
    /// </summary>
    public int Index => _state.LineIndex;

    /// <summary>
    ///     This line, the way that the device wrote it
    /// </summary>
    public SourceLine Source => Lines[Index];

    /// <summary>
    ///     The lines after this one that are not blank. They are not parsed yet, so they can include the text of banners and macros.
    /// </summary>
    public IEnumerable<SourceLine> UnparsedLines => Lines.Skip(Index + 1).Where(line => line.Command.Length > 0);

    /// <summary>
    ///     The next line that is not blank, or null if this is the last one
    /// </summary>
    public SourceLine? NextLine => UnparsedLines.FirstOrDefault();

    /// <summary>
    ///     The command that is going to be added, which includes the changes that were already made to it
    /// </summary>
    public string Command { get; private set; }

    /// <summary>
    ///     The root of the configuration, which has everything that was parsed before this line
    /// </summary>
    /// <remarks>
    ///     It should only be read. Use the methods of this class, or <see cref="ConfigurationFixup.OnParsed" />, to change the configuration.
    /// </remarks>
    public ConfigurationSection Root => _openSections[0].Section;

    /// <summary>
    ///     The section that the line is going to be added to. It is the root if this is a top level command.
    /// </summary>
    public ConfigurationSection Parent => _openSections[ParentIndex].Section;

    /// <summary>
    ///     The command that was added before this line, or null if this is the first one. Comments are skipped, since they cannot have children.
    /// </summary>
    public ConfigurationSection? PreviousSection => _openSections.Count > 1 ? _openSections[^1].Section : null;

    /// <summary>
    ///     The sections that this line can belong to, starting with the top level command. These are the ancestors of the previous section, followed by the previous section.
    /// </summary>
    public IEnumerable<ConfigurationSection> OpenSections => _openSections.Skip(1).Select(openSection => openSection.Section);

    internal LineContext(FixupState state, List<OpenSection> openSections, int parentIndex, int indentionLevel, int blockIndentionLevel, int uncommentedIndentionLevel, string command)
    {
        _state = state;
        _uncommentedIndentionLevel = uncommentedIndentionLevel;
        _openSections = openSections;
        ParentIndex = parentIndex;
        IndentionLevel = indentionLevel;
        BlockIndentionLevel = blockIndentionLevel;
        Command = command;
    }

    /// <summary>
    ///     Finds a section that this line can belong to
    /// </summary>
    /// <param name="command">The exact command of the section</param>
    /// <returns>The section closest to this line, or null if there is not one</returns>
    public ConfigurationSection? FindOpen(string command)
    {
        return OpenSections.LastOrDefault(section => section.Command == command);
    }

    /// <summary>
    ///     Moves the line to another parent, as if the device had written it at the correct indent level
    /// </summary>
    /// <param name="parent">The new parent, which is the <see cref="Root" /> or one of the <see cref="OpenSections" /></param>
    /// <param name="withChildren">
    ///     True if the lines below this one that are indented more are also at the wrong indent level, and have to move by the same amount.
    ///     False if only this line is wrong.
    /// </param>
    /// <exception cref="InvalidOperationException">The line cannot belong to the parent without changing the order of the configuration. Use <see cref="ConfigurationFixup.OnParsed" /> instead</exception>
    public void MoveUnder(ConfigurationSection parent, bool withChildren = false)
    {
        var newParentIndex = _openSections.FindIndex(openSection => openSection.Section == parent);

        if (newParentIndex < 0)
            throw new InvalidOperationException("A line can only be moved under the previous section, or one of its ancestors");

        if (newParentIndex == ParentIndex)
        {
            // an earlier fixup can have moved the line without its children
            if (withChildren && IsMoved)
                ChildShift = IndentionLevel - BlockIndentionLevel;

            return;
        }

        // the top level commands are usually not indented, but the whole configuration can be
        var newIndentionLevel = parent.IsRoot ? _openSections[1].IndentionLevel : _openSections[newParentIndex].IndentionLevel + _state.GetChildIndention(parent).Length;

        // more than one fixup can move the line, and the children have to end up below its last position
        if (withChildren || ChildShift != null)
            ChildShift = newIndentionLevel - BlockIndentionLevel;

        ParentIndex = newParentIndex;
        IndentionLevel = newIndentionLevel;
        IsMoved = true;

        Record(parent.IsRoot ? "moved to the top level" : $"moved under {parent.Path}");
    }

    /// <summary>
    ///     Changes the command. A comment can be changed to a command, but not the other way around.
    ///     When a top level command is changed to 'end', the lines after it are not parsed.
    /// </summary>
    /// <param name="command">The new command</param>
    /// <exception cref="ArgumentException">The command is blank, starts with whitespace, has more than one line, or is a comment</exception>
    public void Replace(string command)
    {
        command = ConfigurationSection.ValidateCommand(command, false);

        if (command == Command)
            return;

        var isComment = ConfigurationSection.StartsWithCommentCharacter(Command);

        // the lines below it would belong to the section before it
        if (!isComment && ConfigurationSection.StartsWithCommentCharacter(command))
            throw new ArgumentException("A command cannot be changed to a comment. Use Remove() to leave it out", nameof(command));

        // the indention of a command decides which section it belongs to, and the indention of a comment does not
        if (isComment && !IsMoved && !ConfigurationSection.StartsWithCommentCharacter(command))
        {
            IndentionLevel = _uncommentedIndentionLevel;
            BlockIndentionLevel = Source.IndentionLevel;
            ParentIndex = ConfigurationSection.FindParentIndex(_openSections, IndentionLevel, command);
        }

        Command = command;

        Record($"changed to '{command}'");
    }

    /// <summary>
    ///     Leaves the line out of the configuration. The fixups after this one are not called for the line. The text of a banner or macro is always removed with it.
    /// </summary>
    /// <param name="withChildren">
    ///     True to also leave out the lines below this one that are indented more. The fixups are not called for them.
    ///     False if only this line is wrong. The lines below it are parsed as if the device had never written this line, so they can become the children of the section before it.
    /// </param>
    public void Remove(bool withChildren = false)
    {
        if (IsRemoved)
            return;

        IsRemoved = true;
        RemovesChildren = withChildren;

        Record(withChildren ? "removed with the lines below it" : "removed");
    }

    /// <summary>
    ///     Adds a command that the device left out, to the same parent as this line. Use <see cref="MoveUnder" /> to make this line its child.
    /// </summary>
    /// <param name="command">The command to add</param>
    /// <returns>The new section</returns>
    public ConfigurationSection InsertBefore(string command)
    {
        command = ConfigurationSection.ValidateCommand(command, false);

        // the rest of the configuration would be ignored
        if (Parent.IsRoot && command == "end")
            throw new ArgumentException("The end command has to be last", nameof(command));

        // line up with this line, unless there already are siblings to line up with
        var indention = Parent.LastCommandIndention ?? new string(' ', IndentionLevel - _openSections[ParentIndex].IndentionLevel);
        var newSection = Parent.AddParsedSection(command, indention, _state.Options);

        // the new section closes the ones after the parent, the same way that a line in the text does
        _openSections.RemoveRange(ParentIndex + 1, _openSections.Count - ParentIndex - 1);
        _openSections.Add(new OpenSection(IndentionLevel, newSection));

        Record($"inserted '{command}' before it");

        return newSection;
    }

    private void Record(string description)
    {
        _state.AppliedFixups.Add(new AppliedFixup(CurrentFixup!, Source, description));
    }
}
