/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     A command in a configuration, and the commands that belong to it.
///     The root holds the top level commands, and does not have a command of its own.
/// </summary>
/// <remarks>
///     It is a list of its children. Sections are always copied when they are added, so a section only ever belongs to one parent.
///     Use <see cref="Parse(string)" /> to read a configuration, and <see cref="ToString" /> to write it.
/// </remarks>
[DebuggerDisplay("{DebuggerText,nq}")]
public partial class ConfigurationSection : IList<ConfigurationSection>
{
    // the line that a device prints before the configuration, for the running and startup configuration
    [GeneratedRegex(@"^(Current configuration( with default configurations exposed)? : \d+ bytes|Using \d+ out of \d+ bytes)", RegexOptions.ExplicitCapture)]
    private static partial Regex HeaderRegex { get; }

    // the command that was typed to show the configuration, such as 'Switch#show running-config'
    [GeneratedRegex(@"^[^\s#>]+[#>]\s*(do\s+)?(sh\w*|more)\s", RegexOptions.ExplicitCapture)]
    private static partial Regex ShowCommandRegex { get; }

    // the lines that a device can print before 'Building configuration...', when terminal exec prompt timestamp is configured
    [GeneratedRegex(@"^(Load for five secs: |Time source is )")]
    private static partial Regex TimestampRegex { get; }

    // the prompt that a device prints after the configuration, such as 'Switch#'
    [GeneratedRegex(@"^[^\s#>]+[#>]$")]
    private static partial Regex PromptRegex { get; }

    private List<ConfigurationSection> _children = new();

    /// <summary>
    ///     The options that the configuration was parsed with. Only the root has them.
    /// </summary>
    private ConfigurationOptions? _options;

    /// <summary>
    ///     The index of the last child that was looked up by <see cref="IndexOf" />
    /// </summary>
    private int _lastFoundIndex;

    /// <summary>
    ///     The whitespace between the start of this section and the start of its children, or null if that is not decided yet since it never had any
    /// </summary>
    private string? _childIndention;

    /// <summary>
    ///     The whitespace that the sections of this configuration use, or null if it is not known yet. Only the root has it.
    /// </summary>
    private string? _commonChildIndention;

    /// <summary>
    ///     The whitespace before this section when it was parsed, if it does not line up with the first child of its parent
    /// </summary>
    private string? _unevenIndention;

    /// <summary>
    ///     True if any of the children were parsed from lines that do not line up
    /// </summary>
    private bool _hasUnevenChildren;

    /// <summary>
    ///     True if this is a comment that was parsed from a line without any indention, even though its parent has a command.
    ///     The indention of a comment does not mean anything, so it is written the same way.
    /// </summary>
    private bool _isUnindentedComment;

    private const string DefaultIndention = " ";

    /// <summary>
    ///     The whitespace between the start of this section and the start of its children. The first child lines up with the rest of the configuration.
    /// </summary>
    private string ChildIndention => _childIndention ?? (IsRoot ? DefaultIndention : Root.FindCommonChildIndention());

    /// <summary>
    ///     The whitespace between the start of the parent and the start of this section
    /// </summary>
    private string Indention => _unevenIndention ?? Parent?.ChildIndention ?? DefaultIndention;

    /// <summary>
    ///     The whitespace between the start of this section and the start of its last child, or null if there are no children.
    ///     A line that is parsed after the last child has to line up with it, even if the children do not line up with each other.
    /// </summary>
    internal string? LastChildIndention => _children.FindLast(child => !child._isUnindentedComment)?.Indention;

    /// <summary>
    ///     The whitespace before the last child that is a command, or null if there is not one. The indention of a comment does not mean anything.
    /// </summary>
    internal string? LastCommandIndention => _children.FindLast(child => !child.IsComment)?.Indention;

    /// <summary>
    ///     The number of characters that the children of this section are indented by, past the one that is needed to make them children.
    ///     All of the children line up, since a device reads a command that is indented more than the one before it as its child.
    ///     A section without children uses the same indention as most of the configuration.
    ///     Top level commands are never indented, so this is always zero for a root.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative</exception>
    public int AdditionalChildIndention
    {
        get => ChildIndention.Length - 1;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);

            if (IsRoot)
                return;

            _childIndention = value == AdditionalChildIndention ? ChildIndention : new string(' ', value + 1);
            Root._commonChildIndention = null;

            LineUpChildren();
        }
    }

    /// <summary>
    ///     The number of characters this section is indented by, past the one that is needed to make it a child of its parent.
    ///     Use <see cref="AdditionalChildIndention" /> of the parent to change it.
    /// </summary>
    public int AdditionalIndention => Indention.Length - 1;

    /// <summary>
    ///     The changes that <see cref="ConfigurationOptions.Fixups" /> made while the configuration was parsed. Only the root has them.
    ///     It is empty if the device generated the configuration correctly.
    /// </summary>
    public IReadOnlyList<AppliedFixup> AppliedFixups { get; private set; } = [];

    /// <summary>
    ///     The top level command that this section belongs to, which can be this section. A root returns itself.
    /// </summary>
    public ConfigurationSection BaseCommand
    {
        get
        {
            var baseCommand = this;
            while (baseCommand.Parent is { IsRoot: false }) baseCommand = baseCommand.Parent;

            return baseCommand;
        }
    }

    /// <summary>
    ///     The first line of the command, or an empty string if this is a root. Only banners and macros have more than one line, which are all in <see cref="Line" />.
    /// </summary>
    public string Command
    {
        get
        {
            // the root does not have a command
            if (Line == null)
                return string.Empty;

            // only commands such as banners have more than one line
            var lineEndIndex = Line.AsSpan().IndexOfAny('\r', '\n');

            return lineEndIndex < 0 ? Line : Line[..lineEndIndex];
        }
    }

    private string DebuggerText
    {
        get
        {
            if (!IsRoot)
                return Command;

            var hostname = _children.Find(item => item.Command.StartsWith("hostname ", StringComparison.Ordinal))?.Command["hostname ".Length..];
            var name = hostname == null ? "Configuration" : $"Configuration of {hostname}";

            return $"{name}, top level commands: {_children.Count}";
        }
    }

    /// <summary>
    ///     The number of commands from the root down to this section. A top level command has a depth of 1, and a root has a depth of 0.
    /// </summary>
    public int Depth
    {
        get
        {
            var depth = 0;

            for (var section = this; section is { IsRoot: false }; section = section.Parent)
                depth++;

            return depth;
        }
    }

    /// <summary>
    ///     True if this is a line that a device ignores, which starts with ! or #. A comment does not have children.
    /// </summary>
    public bool IsComment => StartsWithCommentCharacter(Line);

    internal static bool StartsWithCommentCharacter(ReadOnlySpan<char> line)
    {
        return line.StartsWith('!') || line.StartsWith('#');
    }

    /// <summary>
    ///     True if this is the section that holds the top level commands. A command that was removed from its parent is not a root.
    /// </summary>
    public bool IsRoot => Line == null;

    /// <summary>
    ///     Gets the first child with a command
    /// </summary>
    /// <param name="command">The first line of the command</param>
    /// <exception cref="KeyNotFoundException">There is no child with the command. Use <see cref="TryGet" /> if it might not exist</exception>
    public ConfigurationSection this[string command] => this[command, StringComparison.Ordinal];

    /// <summary>
    ///     Gets the first child with a command
    /// </summary>
    /// <param name="command">The first line of the command</param>
    /// <param name="comparisonType">How the commands are compared</param>
    /// <exception cref="KeyNotFoundException">There is no child with the command</exception>
    public ConfigurationSection this[string command, StringComparison comparisonType]
    {
        get
        {
            var section = _children.FirstOrDefault(item => item.Command.Equals(command, comparisonType));

            if (section == null)
                throw new KeyNotFoundException();

            return section;
        }
    }

    /// <summary>
    ///     The whole command, or null if this is a root. Banners and macros have more than one line.
    ///     Use <see cref="Replace(string, bool)" /> to change it.
    /// </summary>
    public string? Line { get; private set => field = NormalizeLineEndings(value); }

    /// <summary>
    ///     The section that this section belongs to, or null if this is a root or was removed from its parent
    /// </summary>
    public ConfigurationSection? Parent { get; internal set; }

    /// <summary>
    ///     The commands from the top level down to this section, such as \interface Ethernet1/1\shutdown
    /// </summary>
    public string Path
    {
        get
        {
            if (IsRoot)
                return @"\";

            var path = new StringBuilder();
            foreach (var section in AncestorsAndSelf())
            {
                path.Append(@"\");
                path.Append(section.Command);
            }

            return path.ToString();
        }
    }


    /// <summary>
    ///     The section that holds the top level commands. If this section was removed from its configuration, the topmost section that was removed with it.
    /// </summary>
    public ConfigurationSection Root
    {
        get
        {
            var currentNode = this;
            while (currentNode.Parent != null)
                currentNode = currentNode.Parent;

            return currentNode;
        }
    }

    /// <summary>
    ///     Creates an empty configuration
    /// </summary>
    public ConfigurationSection()
    {
        Parent = null;
        Line = null;
    }

    /// <summary>
    ///     Creates an empty configuration that uses the section factories of the options for the commands that are added to it.
    ///     The other options only apply to a configuration that is parsed.
    /// </summary>
    /// <param name="options">The options, which can be shared with other configurations</param>
    public ConfigurationSection(ConfigurationOptions options) : this()
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options;
    }

    /// <summary>
    ///     Creates a specialized section, which is added to a configuration by a <see cref="SectionFactory" />
    /// </summary>
    /// <remarks>
    ///     A section is copied when it is added to a configuration, together with the values of its fields. Override <see cref="OnCopied" /> if a field holds an object that can be changed, such as a list.
    /// </remarks>
    protected ConfigurationSection(string line)
    {
        ThrowIfNotCommand(line);

        Line = line;
    }

    internal ConfigurationSection(ConfigurationSection? parent, string? line)
    {
        Parent = parent;
        Line = line;
    }

    /// <summary>
    ///     Creates a section with the first factory that recognizes the command
    /// </summary>
    private static ConfigurationSection CreateSection(ConfigurationSection parent, string line, ConfigurationOptions? options)
    {
        foreach (var sectionFactory in options?.SectionFactories ?? [])
        {
            var section = sectionFactory(parent, line);

            if (section == null)
                continue;

            if (section.Parent != null || section._children.Count > 0 || section.Line != NormalizeLineEndings(line))
                throw new InvalidOperationException("A section factory has to return a new section with the same command, without a parent or children");

            section.Parent = parent;

            return section;
        }

        return new ConfigurationSection(parent, line);
    }

    /// <summary>
    ///     Checks a command that did not come from the parser, so that it is the same command after it is written and parsed again
    /// </summary>
    /// <param name="line">The command</param>
    /// <param name="isTopLevel">True if the command is added to a root</param>
    /// <returns>The command without the whitespace after it, which is ignored when a configuration is parsed</returns>
    internal static string ValidateCommand(string line, bool isTopLevel)
    {
        ThrowIfNotCommand(line);

        var command = NormalizeLineEndings(line.TrimEnd(' ', '\t', '\r', '\n'))!;

        if (!command.Contains('\n'))
            return command;

        // the lines after the first one are text, which can start with whitespace
        var firstLine = new ConfigurationLine(command, 0);

        if (TextCommands.FindTextEnd(command, firstLine.Command.ToString(), firstLine.NextPosition, isTopLevel) != command.Length)
            throw new ArgumentException("Only commands with text, such as a banner or a macro, can have more than one line, and they have to end where the text ends", nameof(line));

        return command;
    }

    /// <summary>
    ///     Blank lines are ignored when a configuration is parsed, and the whitespace before a command decides which section it belongs to
    /// </summary>
    private static void ThrowIfNotCommand(string line)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(line);

        if (line[0] is ' ' or '\t' or '\r' or '\n')
            throw new ArgumentException("A command cannot start with whitespace. Add it to the section that it belongs to instead", nameof(line));
    }

    /// <summary>
    ///     Changes the command of a specialized section and keeps its children
    /// </summary>
    /// <exception cref="InvalidOperationException">The section is a root, the command is an end command, which has to stay last, or a section with children is changed to a comment</exception>
    protected void UpdateLine(string line)
    {
        line = ValidateCommand(line, Parent is { IsRoot: true });

        if (IsRoot || Line == "end" || line == "end" || (_children.Count > 0 && StartsWithCommentCharacter(line)))
            throw new InvalidOperationException("The command cannot be changed");

        Line = line;
    }

    /// <summary>
    ///     Multi-line commands, such as banners, always use the line endings of the platform so that they can be compared and written consistently
    /// </summary>
    private static string? NormalizeLineEndings(string? line)
    {
        if (line == null || !line.Contains('\n'))
            return line;

        return line.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
    }

    void ICollection<ConfigurationSection>.Add(ConfigurationSection item)
    {
        Add(item);
    }

    /// <summary>
    ///     Removes all of the children
    /// </summary>
    public void Clear()
    {
        foreach (var child in _children)
            child.Parent = null;

        _children.Clear();
    }

    /// <summary>
    ///     Determines if a section is one of the children of this section. It does not search the children of the children.
    /// </summary>
    /// <param name="item">The section to find</param>
    public bool Contains(ConfigurationSection item)
    {
        return _children.Contains(item);
    }

    /// <summary>
    ///     Copies the references of the children to an array. The sections themselves are not copied.
    /// </summary>
    /// <param name="array">The destination</param>
    /// <param name="arrayIndex">The index in the array where the first child is placed</param>
    public void CopyTo(ConfigurationSection[] array, int arrayIndex)
    {
        _children.CopyTo(array, arrayIndex);
    }

    /// <summary>
    ///     The number of children. It does not include the children of the children.
    /// </summary>
    public int Count => _children.Count;

    /// <summary>
    ///     Always false
    /// </summary>
    public bool IsReadOnly => ((ICollection<ConfigurationSection>)_children).IsReadOnly;

    bool ICollection<ConfigurationSection>.Remove(ConfigurationSection item)
    {
        return TryRemove(item);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable)_children).GetEnumerator();
    }

    /// <summary>
    ///     Enumerates the children
    /// </summary>
    public IEnumerator<ConfigurationSection> GetEnumerator()
    {
        return _children.GetEnumerator();
    }

    /// <summary>
    ///     Gets the index of a child
    /// </summary>
    /// <param name="item">The section to find</param>
    /// <returns>The index, or -1 if the section is not one of the children</returns>
    public int IndexOf(ConfigurationSection item)
    {
        // sections are usually looked up in order, so start next to where the last one was found
        for (var index = Math.Max(_lastFoundIndex - 1, 0); index <= _lastFoundIndex + 1 && index < _children.Count; index++)
            if (ReferenceEquals(_children[index], item))
                return _lastFoundIndex = index;

        var foundIndex = _children.IndexOf(item);

        if (foundIndex >= 0)
            _lastFoundIndex = foundIndex;

        return foundIndex;
    }

    void IList<ConfigurationSection>.Insert(int index, ConfigurationSection item)
    {
        Insert(index, item);
    }

    /// <summary>
    ///     Gets a child, or replaces it with a copy of another section
    /// </summary>
    /// <param name="index">The index of the child</param>
    public ConfigurationSection this[int index]
    {
        get => _children[index];
        set => _children[index].Replace(value);
    }

    /// <summary>
    ///     Removes a child
    /// </summary>
    /// <param name="index">The index of the child</param>
    public void RemoveAt(int index)
    {
        var section = _children[index];

        _children.RemoveAt(index);
        section.Parent = null;
    }

    /// <summary>
    ///     Adds a copy of a section and its children to the end of this section. A root keeps its end command last.
    /// </summary>
    /// <param name="section">The section to copy. If it is a root, all of its children are added</param>
    /// <returns>The new copy of the section. If the section is a root, the section that its children were added to</returns>
    public ConfigurationSection Add(ConfigurationSection section)
    {
        return Insert(GetAppendIndex(), section);
    }

    /// <summary>
    ///     Adds a command to the end of this section. A root keeps its end command last.
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    /// <exception cref="ArgumentException">The command is blank, starts with whitespace, or has more than one line and is not a complete banner or macro</exception>
    public ConfigurationSection Add(string line)
    {
        return Insert(GetAppendIndex(), line);
    }

    /// <summary>
    ///     Adds a command to the end of this section, and changes the indention of all of the children. A root keeps its end command last.
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    public ConfigurationSection Add(string line, int additionalIndention)
    {
        return Insert(GetAppendIndex(), line, additionalIndention);
    }

    /// <summary>
    ///     Decides the indention of the children when the first one is added, so that it does not change with the rest of the configuration later
    /// </summary>
    private void KeepChildIndention()
    {
        // top level commands are not indented
        if (!IsRoot)
            _childIndention ??= ChildIndention;
    }

    /// <summary>
    ///     Finds the whitespace that most of the sections use for their children
    /// </summary>
    private string FindCommonChildIndention()
    {
        // the lines of a certificate, and comments, are not indented the same way as commands
        _commonChildIndention ??= DescendantsAndSelf()
            .Where(section => section is { _childIndention: not null, LastCommandIndention: not null } && !OrderedCommands.HasTextLines(section.Command))
            .CountBy(section => section._childIndention!)
            .OrderByDescending(item => item.Value)
            .Select(item => item.Key)
            .FirstOrDefault();

        // this is not kept, since it is only used until there is a section with children
        return _commonChildIndention ?? DefaultIndention;
    }

    /// <summary>
    ///     The index of this section in the children of its parent
    /// </summary>
    /// <exception cref="IndexOutOfRangeException">A clone has a parent, but is not one of its children until it is added</exception>
    private int GetSiblingIndex()
    {
        var index = Parent!.IndexOf(this);

        if (index < 0)
            throw new IndexOutOfRangeException();

        return index;
    }

    /// <summary>
    ///     A device ignores comments, so the commands after one belong to the section before it
    /// </summary>
    private void ThrowIfComment()
    {
        if (IsComment)
            throw new InvalidOperationException("A comment cannot have children");
    }

    /// <summary>
    ///     Determines if the end command of the configuration is present. Only a root can have one, any other end command belongs to something else.
    /// </summary>
    private bool HasEnd()
    {
        return IsRoot && _children.Count > 0 && _children.Last().Line == "end";
    }

    /// <summary>
    ///     The index where new children are added, which is before the end command if there is one
    /// </summary>
    private int GetAppendIndex()
    {
        return HasEnd() ? _children.Count - 1 : _children.Count;
    }

    /// <summary>
    ///     Lines up all of the children.
    ///     An uneven configuration keeps its whitespace until it is changed, since a new child can only line up with all of its siblings if they line up with each other.
    /// </summary>
    private void LineUpChildren()
    {
        if (!_hasUnevenChildren)
            return;

        foreach (var child in _children)
            child._unevenIndention = null;

        _hasUnevenChildren = false;
    }

    /// <summary>
    ///     Replaces the ordinary sections in copies from another configuration with the ones that the section factories of this configuration create.
    ///     A section that is already specialized stays the way it is.
    /// </summary>
    /// <param name="sectionClones">The copies, which are not added to the children of this section yet</param>
    private void SpecializeSections(List<ConfigurationSection> sectionClones)
    {
        var options = Root._options;

        if (options is not { SectionFactories.Count: > 0 })
            return;

        var sectionLists = new Stack<List<ConfigurationSection>>();
        sectionLists.Push(sectionClones);

        while (sectionLists.TryPop(out var sections))
            for (var index = 0; index < sections.Count; index++)
            {
                if (sections[index].GetType() == typeof(ConfigurationSection))
                    sections[index] = sections[index].Specialize(options);

                if (sections[index]._children.Count > 0)
                    sectionLists.Push(sections[index]._children);
            }
    }

    /// <summary>
    ///     Creates the section that the section factories have for this command, and moves the children of this section to it
    /// </summary>
    /// <returns>The new section, or this section if none of the factories recognize the command</returns>
    private ConfigurationSection Specialize(ConfigurationOptions options)
    {
        var section = CreateSection(Parent!, Line!, options);

        if (section.GetType() == typeof(ConfigurationSection))
            return this;

        section._children = _children;
        section._childIndention = _childIndention;
        section._unevenIndention = _unevenIndention;
        section._hasUnevenChildren = _hasUnevenChildren;
        section._isUnindentedComment = _isUnindentedComment;

        foreach (var child in _children)
            child.Parent = section;

        return section;
    }

    /// <summary>
    ///     Adds copies that were already made to the children of this section
    /// </summary>
    /// <param name="index">The index of the first copy</param>
    /// <param name="sectionClones">The copies to add. End commands are removed from the list, since they are not added at the index</param>
    private void InsertClones(int index, List<ConfigurationSection> sectionClones)
    {
        // check this first, so that nothing is added when it is not valid
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _children.Count);

        if (sectionClones.Count > 0)
            ThrowIfComment();

        SpecializeSections(sectionClones);

        if (index == _children.Count)
            index = GetAppendIndex();

        // a configuration only has one end command, and it has to be last
        var endClone = IsRoot ? sectionClones.Find(item => item.Line == "end") : null;
        if (endClone != null)
        {
            sectionClones.RemoveAll(item => item.Line == "end");

            if (!HasEnd())
                _children.Add(endClone);
        }

        if (sectionClones.Count > 0)
            KeepChildIndention();

        LineUpChildren();
        _children.InsertRange(index, sectionClones);
    }

    /// <summary>
    ///     Adds a command after this section, to the same parent
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddAfterSelf(string line)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex() + 1, line);
    }

    /// <summary>
    ///     Adds a command after this section, to the same parent, and changes the indention of all of its children
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddAfterSelf(string line, int additionalIndention)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex() + 1, line, additionalIndention);
    }

    /// <summary>
    ///     Adds a copy of a section and its children after this section, to the same parent
    /// </summary>
    /// <param name="section">The section to copy. If it is a root, all of its children are added</param>
    /// <returns>The new copy of the section. If the section is a root, the section that its children were added to</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddAfterSelf(ConfigurationSection section)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex() + 1, section);
    }

    /// <summary>
    ///     Adds a command before this section, to the same parent
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddBeforeSelf(string line)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex(), line);
    }

    /// <summary>
    ///     Adds a command before this section, to the same parent, and changes the indention of all of its children
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddBeforeSelf(string line, int additionalIndention)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex(), line, additionalIndention);
    }

    /// <summary>
    ///     Adds a copy of a section and its children before this section, to the same parent
    /// </summary>
    /// <param name="section">The section to copy. If it is a root, all of its children are added</param>
    /// <returns>The new copy of the section. If the section is a root, the section that its children were added to</returns>
    /// <exception cref="IndexOutOfRangeException">This section does not have a parent</exception>
    public ConfigurationSection AddBeforeSelf(ConfigurationSection section)
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        return Parent.Insert(GetSiblingIndex(), section);
    }

    /// <summary>
    ///     Adds a command to the start of this section, and changes the indention of all of the children
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    public ConfigurationSection AddFirst(string line, int additionalIndention)
    {
        return Insert(0, line, additionalIndention);
    }

    /// <summary>
    ///     Adds a command to the start of this section
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    public ConfigurationSection AddFirst(string line)
    {
        return Insert(0, line);
    }

    /// <summary>
    ///     Adds a copy of a section and its children to the start of this section
    /// </summary>
    /// <param name="section">The section to copy. If it is a root, all of its children are added</param>
    /// <returns>The new copy of the section. If the section is a root, the section that its children were added to</returns>
    public ConfigurationSection AddFirst(ConfigurationSection section)
    {
        return Insert(0, section);
    }

    /// <summary>
    ///     Adds copies of sections and their children to the end of this section. A root keeps its end command last.
    /// </summary>
    /// <param name="sections">The sections to copy. The children of a root are added in its place</param>
    public void AddRange(IEnumerable<ConfigurationSection> sections)
    {
        // clone everything first, the sections can be the children of this section
        var sectionClones = sections
            .SelectMany(section => section.Clone(this))
            .ToList();

        InsertClones(GetAppendIndex(), sectionClones);
    }

    /// <summary>
    ///     Adds a copy of a section to the same place that it has in its own configuration.
    ///     The ancestors of the section that are missing are added without their other children.
    /// </summary>
    /// <remarks>
    ///     <see cref="Add(ConfigurationSection)" /> never adds ancestors, since the section can be added to any parent
    /// </remarks>
    /// <returns>The new copy of the section. If the section is a root its children are added instead, and this section is returned</returns>
    /// <exception cref="InvalidOperationException">This section is not a root. The first ancestor is a top level command, so it can only be added to a root</exception>
    public ConfigurationSection AddWithAncestors(ConfigurationSection section)
    {
        if (!IsRoot)
            throw new InvalidOperationException("Ancestors can only be added to a root");

        var parent = this;

        foreach (var ancestor in section.Ancestors())
        {
            var existingSection = parent.FindByLine(ancestor.Line!);

            if (existingSection == null)
            {
                var ancestorClones = new List<ConfigurationSection> { ancestor.CloneWithoutChildren(parent) };
                parent.InsertClones(parent.GetAppendIndex(), ancestorClones);
                existingSection = ancestorClones.FirstOrDefault() ?? parent._children.Last();
            }

            parent = existingSection;
        }

        return parent.Add(section);
    }

    /// <summary>
    ///     The sections that this section belongs to, starting with the top level command. It does not include the root.
    /// </summary>
    public IEnumerable<ConfigurationSection> Ancestors()
    {
        // the closest ancestor is found first, but it is returned last
        var stack = new Stack<ConfigurationSection>();

        for (var section = Parent; section is { IsRoot: false }; section = section.Parent)
            stack.Push(section);

        while (stack.TryPop(out var section))
            yield return section;
    }

    /// <summary>
    ///     The sections that this section belongs to, starting with the top level command, followed by this section. It is empty for a root.
    /// </summary>
    public IEnumerable<ConfigurationSection> AncestorsAndSelf()
    {
        if (IsRoot)
            return Enumerable.Empty<ConfigurationSection>();

        return Ancestors().Concat(new[] { this });
    }

    /// <summary>
    ///     Converts the children to JSON. A command without children is a string, and a command with children is an object with a single property that holds an array.
    /// </summary>
    public JsonArray AsJson()
    {
        var rootArray = new JsonArray();
        var sectionQueue = new Queue<(ConfigurationSection Section, JsonArray SiblingArray)>();

        foreach (var child in _children)
            sectionQueue.Enqueue((child, rootArray));

        while (sectionQueue.TryDequeue(out var current))
        {
            // a section without children is a string
            if (current.Section._children.Count == 0)
            {
                current.SiblingArray.Add(JsonValue.Create(current.Section.Line));
                continue;
            }

            // a section with children is an object with a single property that holds the children
            var childArray = new JsonArray();
            current.SiblingArray.Add(new JsonObject { [current.Section.Line!] = childArray });

            foreach (var child in current.Section._children)
                sectionQueue.Enqueue((child, childArray));
        }

        return rootArray;
    }

    /// <summary>
    ///     The children of this section. It does not include the children of the children.
    /// </summary>
    public IEnumerable<ConfigurationSection> Children()
    {
        return _children.AsEnumerable();
    }

    /// <summary>
    ///     This section, followed by its children
    /// </summary>
    public IEnumerable<ConfigurationSection> ChildrenAndSelf()
    {
        return new[] { this }.Concat(_children);
    }

    /// <summary>
    ///     Copies this section and everything below it. A root is copied as a list of its children.
    /// </summary>
    /// <param name="newParent">The parent of the copies. The copies are not added to its children</param>
    public List<ConfigurationSection> Clone(ConfigurationSection newParent)
    {
        if (IsRoot)
            return CloneChildren(newParent);

        return new List<ConfigurationSection>(new[] { CloneSelf(newParent) });
    }

    /// <summary>
    ///     Copies the children of this section and everything below them
    /// </summary>
    /// <param name="parent">The parent of the copies. The copies are not added to its children</param>
    public List<ConfigurationSection> CloneChildren(ConfigurationSection parent)
    {
        return _children.ConvertAll(child => child.CloneSelf(parent));
    }

    /// <summary>
    ///     Copies this section and everything below it
    /// </summary>
    /// <param name="parent">The parent of the copy, which is ignored if this section is a root. The copy is not added to its children</param>
    public ConfigurationSection CloneSelf(ConfigurationSection parent)
    {
        // a copy of the root of a configuration is also a root, so it does not have a parent
        var selfClone = CloneWithoutChildren(IsRoot ? null : parent);

        if (_children.Count == 0)
            return selfClone;

        // the sections that have children that still need to be cloned
        var sectionsToClone = new Stack<(ConfigurationSection Original, ConfigurationSection Clone)>();
        sectionsToClone.Push((this, selfClone));

        while (sectionsToClone.TryPop(out var current))
        {
            current.Clone._hasUnevenChildren = current.Original._hasUnevenChildren;

            foreach (var child in current.Original._children)
            {
                var childClone = child.CloneWithoutChildren(current.Clone);
                childClone._unevenIndention = child._unevenIndention;

                current.Clone._children.Add(childClone);

                if (child._children.Count > 0)
                    sectionsToClone.Push((child, childClone));
            }
        }

        return selfClone;
    }

    private ConfigurationSection CloneWithoutChildren(ConfigurationSection? parent)
    {
        // a copy of a specialized section has the same type
        var clone = (ConfigurationSection)MemberwiseClone();

        clone.Parent = parent;
        clone._children = new List<ConfigurationSection>();
        clone._lastFoundIndex = 0;
        clone._unevenIndention = null;
        clone._hasUnevenChildren = false;
        clone._commonChildIndention = null;
        clone.OnCopied();

        return clone;
    }

    /// <summary>
    ///     Called on every new copy of this section, before its children are added.
    ///     The fields of the copy refer to the same objects as the fields of the original. Override it to replace the ones that should not be shared, such as a list.
    /// </summary>
    protected virtual void OnCopied()
    {
    }

    /// <summary>
    ///     Determines if there is a section with a path. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="commands">The exact command for each level of the path</param>
    public bool Contains(params string[] commands)
    {
        return Find(commands).Any();
    }

    /// <summary>
    ///     Everything below this section, in the order that it is written in the configuration
    /// </summary>
    public IEnumerable<ConfigurationSection> Descendants()
    {
        // the stack returns the last section first, so children are added in reverse to keep the order of the configuration
        var stack = new Stack<ConfigurationSection>();

        for (var childIndex = _children.Count - 1; childIndex >= 0; childIndex--)
            stack.Push(_children[childIndex]);

        while (stack.TryPop(out var section))
        {
            yield return section;

            for (var childIndex = section._children.Count - 1; childIndex >= 0; childIndex--)
                stack.Push(section._children[childIndex]);
        }
    }

    /// <summary>
    ///     This section and everything below it, in the order that it is written in the configuration
    /// </summary>
    public IEnumerable<ConfigurationSection> DescendantsAndSelf()
    {
        return new[] { this }.Concat(Descendants());
    }

    /// <summary>
    ///     Finds the sections with a path. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="commands">The exact command for each level of the path</param>
    /// <returns>The sections that match the last command</returns>
    public ConfigurationSection[] Find(params string[] commands)
    {
        if (commands.Length == 0)
            return Array.Empty<ConfigurationSection>();

        var matches = new List<ConfigurationSection>();

        FindPath(commands, 0, _children, matches);

        return matches.ToArray();
    }

    /// <summary>
    ///     Finds the sections that match the rest of a path
    /// </summary>
    /// <param name="commands">The command for each level of the path</param>
    /// <param name="level">The level that the sections are compared with</param>
    /// <param name="sections">The sections to compare</param>
    /// <param name="matches">The sections that match the last command are added to this list</param>
    private void FindPath(string[] commands, int level, List<ConfigurationSection> sections, List<ConfigurationSection> matches)
    {
        foreach (var section in sections)
            if (commands[level] == section.Command)
            {
                if (level == commands.Length - 1)
                    matches.Add(section);
                else
                    FindPath(commands, level + 1, section._children, matches);
            }
    }

    /// <summary>
    ///     Gets the first child with a command, or adds the command if there is not one
    /// </summary>
    /// <param name="line">The whole command, including every line of a banner or macro</param>
    public ConfigurationSection GetOrAdd(string line)
    {
        return FindByLine(line) ?? Add(line);
    }

    /// <summary>
    ///     Gets the first child with a command, or adds the command if there is not one
    /// </summary>
    /// <param name="line">The whole command, including every line of a banner or macro</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of this section. It is only changed if the command is added</param>
    public ConfigurationSection GetOrAdd(string line, int additionalIndention)
    {
        return FindByLine(line) ?? Add(line, additionalIndention);
    }

    private ConfigurationSection? FindByLine(string line)
    {
        var command = ValidateCommand(line, IsRoot);

        return _children.Find(item => item.Line == command);
    }

    /// <summary>
    ///     Adds a command at an index, and changes the indention of all of the children
    /// </summary>
    /// <param name="index">The index of the new section</param>
    /// <param name="line">The command to add</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    public ConfigurationSection Insert(int index, string line, int additionalIndention)
    {
        // check this first, so that nothing is added when it is not valid
        ArgumentOutOfRangeException.ThrowIfNegative(additionalIndention);

        var newSection = Insert(index, line);
        AdditionalChildIndention = additionalIndention;

        return newSection;
    }

    /// <summary>
    ///     Adds a command at an index
    /// </summary>
    /// <param name="index">The index of the new section</param>
    /// <param name="line">The command to add</param>
    /// <returns>The new section, or the existing end command if a second one is added to a root</returns>
    public ConfigurationSection Insert(int index, string line)
    {
        return InsertSection(index, CreateSection(this, ValidateCommand(line, IsRoot), Root._options));
    }

    /// <summary>
    ///     Adds an ordinary section with the same command as another section, without its children
    /// </summary>
    internal ConfigurationSection AddCopy(ConfigurationSection section)
    {
        return AddCopy(section.Line!);
    }

    /// <summary>
    ///     Adds an ordinary section with a command that was already checked
    /// </summary>
    internal ConfigurationSection AddCopy(string line)
    {
        return InsertSection(GetAppendIndex(), new ConfigurationSection(this, line));
    }

    /// <summary>
    ///     Adds a new section to the children of this section
    /// </summary>
    /// <returns>The new section, or the existing end command if a second one is added</returns>
    private ConfigurationSection InsertSection(int index, ConfigurationSection newSection)
    {
        ThrowIfComment();

        // everything after the end command is ignored when a configuration is parsed
        // so there can only be one, and it has to be last
        if (IsRoot && newSection.Line == "end")
        {
            if (HasEnd())
                return _children.Last();

            index = _children.Count;
        }
        else if (index == _children.Count)
            index = GetAppendIndex();

        KeepChildIndention();
        _children.Insert(index, newSection);
        LineUpChildren();

        return newSection;
    }

    /// <summary>
    ///     Adds a copy of a section and its children at an index
    /// </summary>
    /// <param name="index">The index of the new section</param>
    /// <param name="section">The section to copy. If it is a root, all of its children are added</param>
    /// <returns>The new copy of the section. If the section is a root, the section that its children were added to</returns>
    public ConfigurationSection Insert(int index, ConfigurationSection section)
    {
        var sectionClones = section.Clone(this);
        InsertClones(index, sectionClones);

        if (section.IsRoot)
            return this;

        // a second end command is not added, so return the one that is already there
        return sectionClones.FirstOrDefault() ?? _children.Last();
    }

    /// <summary>
    ///     Finds the sections with a path that matches regular expressions, and keeps the match of each level. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="patterns">A regular expression for each level of the path</param>
    /// <returns>The matches of every level, for each section that matches the last pattern</returns>
    public SectionMatchGroup[] Match([StringSyntax(StringSyntaxAttribute.Regex)] params string[] patterns)
    {
        var regularExpressions = patterns
            // these are only used once, so compiling them would take longer than matching them
            .Select(item => new Regex(item))
            .ToArray();

        var matches = SearchChildren(regularExpressions, _children);

        return matches;
    }

    /// <summary>
    ///     Finds the sections with a path that matches regular expressions, and keeps the match of each level. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="patterns">A regular expression for each level of the path</param>
    /// <returns>The matches of every level, for each section that matches the last pattern</returns>
    public SectionMatchGroup[] Match(params Regex[] patterns)
    {
        var matches = SearchChildren(patterns, _children);
        return matches;
    }

    /// <summary>
    ///     Gets the section after this one that has the same parent
    /// </summary>
    /// <exception cref="IndexOutOfRangeException">This is the last child, or it does not have a parent</exception>
    public ConfigurationSection Next()
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        var index = Parent.IndexOf(this);

        if (index < 0 || index == Parent._children.Count - 1)
            throw new IndexOutOfRangeException();

        return Parent._children[index + 1];
    }

    /// <summary>
    ///     Gets the section after this one that has the same parent, or null if there is not one
    /// </summary>
    public ConfigurationSection? NextOrDefault()
    {
        if (Parent == null)
            return null;

        var index = Parent.IndexOf(this);

        if (index < 0 || index == Parent._children.Count - 1)
            return null;

        return Parent._children[index + 1];
    }

    /// <summary>
    ///     Reads the text that follows a banner or macro command
    /// </summary>
    /// <returns>The command and all of its text</returns>
    private static string ReadText(string configuration, string command, int position, int endPosition)
    {
        var text = new StringBuilder(command);

        while (position < endPosition)
        {
            var line = new ConfigurationLine(configuration, position);
            position = line.NextPosition;

            // the leading and trailing whitespace is part of the text
            text.Append(Environment.NewLine);
            text.Append(line.Text);
        }

        // anything after the closing delimiter is not part of the text
        return text.ToString().TrimEnd(' ', '\t');
    }

    /// <summary>
    ///     Parses the text of a configuration, such as the output of 'show running-config'
    /// </summary>
    /// <param name="configuration">The text of the configuration</param>
    /// <returns>The root, which holds the top level commands</returns>
    public static ConfigurationSection Parse(string configuration)
    {
        return Parse(configuration, new ConfigurationOptions());
    }

    /// <summary>
    ///     Parses the text of a configuration, such as the output of 'show running-config'
    /// </summary>
    /// <param name="configuration">The text of the configuration</param>
    /// <param name="options">Controls how the configuration is parsed</param>
    /// <returns>The root, which holds the top level commands</returns>
    public static ConfigurationSection Parse(string configuration, ConfigurationOptions options)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(options);

        // a byte order mark is not part of the first command
        if (configuration.StartsWith('\uFEFF'))
            configuration = configuration[1..];

        // some programs only write a carriage return at the end of each line
        if (configuration.Contains('\r') && !configuration.Contains('\n'))
            configuration = configuration.Replace('\r', '\n');

        var root = new ConfigurationSection { _options = options };

        // the root is indented less than any line, so it is never closed
        var openSections = new List<OpenSection> { new(-1, root) };

        // the fixups can look at the whole text, so it is only split into lines when there are any
        var fixupState = options.Fixups.Count > 0 ? new FixupState(options, configuration, ReadLines(configuration)) : null;

        var isHeader = true;
        var indention = " ";
        var position = 0;

        // the line after the comments that are being parsed
        var nextCommandPosition = -1;
        var nextCommandLevel = 0;
        var previousCommentLevel = 0;

        while (position < configuration.Length)
        {
            var line = new ConfigurationLine(configuration, position);
            var linePosition = position;
            position = line.NextPosition;

            if (line.Command.IsWhiteSpace())
                continue;

            // skip the lines that a device prints before the configuration
            if (isHeader)
            {
                if (line.Command.StartsWith("Building configuration...") || ShowCommandRegex.IsMatch(line.Command) || TimestampRegex.IsMatch(line.Command))
                    continue;

                isHeader = false;

                if (HeaderRegex.IsMatch(line.Command))
                    continue;
            }

            // skip the prompt after the configuration, which is only there if the configuration does not have an end command
            if (line.Command[^1] is '#' or '>' && PromptRegex.IsMatch(line.Command) && configuration.AsSpan(position).IsWhiteSpace())
                break;

            var command = line.Command.ToString();
            var indentionLevel = line.Indention.Length;
            var isMoved = false;

            // comments are often not indented, even if the commands around them are
            // so a comment belongs to the same section as the next command, unless it is indented more
            if (StartsWithCommentCharacter(command))
            {
                if (nextCommandPosition < position)
                {
                    (nextCommandPosition, nextCommandLevel) = FindNextCommand(configuration, position);
                    previousCommentLevel = int.MaxValue;
                }

                // comments stay in order, so a comment cannot go back to a section that the comment before it is not in
                indentionLevel = Math.Max(Math.Min(indentionLevel, previousCommentLevel), nextCommandLevel);
                previousCommentLevel = indentionLevel;
            }

            var parentIndex = FindParentIndex(openSections, indentionLevel, command);
            var sourceTextEndPosition = -1;

            if (fixupState != null)
            {
                // the text of a banner is never commands, even if a fixup removes the banner or changes it to another command
                sourceTextEndPosition = TextCommands.FindTextEnd(configuration, command, position, openSections[parentIndex].Section.IsRoot);

                var lineContext = fixupState.ApplyToLine(openSections, linePosition, indentionLevel, command);

                if (lineContext == null || lineContext.IsRemoved)
                {
                    position = Math.Max(position, sourceTextEndPosition);
                    continue;
                }

                command = lineContext.Command;
                indentionLevel = lineContext.IndentionLevel;
                parentIndex = lineContext.ParentIndex;
                isMoved = lineContext.IsMoved;
            }

            var isComment = StartsWithCommentCharacter(command);

            // a fixup can move a comment, or change it to a command that can have the comments after it
            if (!isComment)
                previousCommentLevel = int.MaxValue;
            else if (isMoved)
                previousCommentLevel = indentionLevel;

            if (options.RemoveComments && isComment)
                continue;

            var parent = openSections[parentIndex];

            // the quit command can be indented less than the certificate that it closes
            indentionLevel = Math.Max(indentionLevel, parent.IndentionLevel);

            // a comment does not have children, and does not end the section that it is in
            if (isComment)
            {
                parent.Section.AddParsedComment(command, isMoved ? null : line.Indention.ToString(), parent.IndentionLevel, new string(' ', Math.Max(indentionLevel - parent.IndentionLevel, 1)), options);
                continue;
            }

            // the sections after the parent cannot have any more children
            openSections.RemoveRange(parentIndex + 1, openSections.Count - parentIndex - 1);

            // text without a delimiter, or that is never closed, is treated like any other command
            var textEndPosition = TextCommands.FindTextEnd(configuration, command, position, parent.Section.IsRoot);
            if (textEndPosition >= 0)
            {
                command = ReadText(configuration, command, position, textEndPosition);
                position = textEndPosition;
            }
            else
                position = Math.Max(position, sourceTextEndPosition);

            // a line that was moved lines up with its new siblings, and does not keep its own whitespace
            if (isMoved)
                indention = fixupState!.GetChildIndention(parent.Section);
            // top level commands are not indented
            else if (!parent.Section.IsRoot)
            {
                // a line that was moved together with the line above it can need more whitespace than it has
                var indentionLength = indentionLevel - parent.IndentionLevel;
                var parentIndention = indentionLength > line.Indention.Length ? new string(' ', indentionLength) : line.Indention[^indentionLength..];

                // most sections have the same indention as the section before it
                if (!parentIndention.SequenceEqual(indention))
                    indention = parentIndention.ToString();
            }

            var section = parent.Section.AddParsedSection(command, indention, options);
            openSections.Add(new OpenSection(indentionLevel, section));

            // anything after the end command is not part of the configuration
            if (parent.Section.IsRoot && command == "end")
                break;
        }

        if (fixupState != null)
        {
            fixupState.ApplyToConfiguration(root);
            root.AppliedFixups = fixupState.AppliedFixups;
        }

        return root;
    }

    /// <summary>
    ///     Finds the section that a line belongs to by its indention
    /// </summary>
    /// <returns>The index of the parent in the open sections</returns>
    internal static int FindParentIndex(List<OpenSection> openSections, int indentionLevel, string command)
    {
        if (command == "quit" && FindTextIndex(openSections, indentionLevel) is var textIndex and >= 0)
            return textIndex;

        // the parent is the closest open section that is indented less than the line
        var parentIndex = openSections.Count - 1;
        while (openSections[parentIndex].IndentionLevel >= indentionLevel)
            parentIndex--;

        return parentIndex;
    }

    /// <summary>
    ///     Finds the certificate or public key that a quit command closes. The command belongs to it, even if it is not indented more.
    /// </summary>
    /// <returns>The index in the open sections, or -1 if there is not one, or if its parent is also closed</returns>
    private static int FindTextIndex(List<OpenSection> openSections, int indentionLevel)
    {
        for (var index = openSections.Count - 1; index > 0 && openSections[index - 1].Section == openSections[index].Section.Parent; index--)
            if (OrderedCommands.HasTextLines(openSections[index].Section.Command))
                return openSections[index - 1].IndentionLevel < indentionLevel ? index : -1;

        return -1;
    }

    /// <summary>
    ///     Finds the first line that is not blank or a comment
    /// </summary>
    /// <param name="configuration">The text of the configuration</param>
    /// <param name="position">The start of the line to search from</param>
    /// <returns>The start of the line and its indent level, or the end of the configuration if there is not one</returns>
    private static (int Position, int IndentionLevel) FindNextCommand(string configuration, int position)
    {
        while (position < configuration.Length)
        {
            var line = new ConfigurationLine(configuration, position);

            if (!line.Command.IsWhiteSpace() && !StartsWithCommentCharacter(line.Command))
                return (position, line.Indention.Length);

            position = line.NextPosition;
        }

        return (configuration.Length, 0);
    }

    /// <summary>
    ///     Adds a comment to the end of this section while a configuration is parsed
    /// </summary>
    /// <param name="command">The comment</param>
    /// <param name="sourceIndention">The whitespace before the comment, or null if it was moved</param>
    /// <param name="indentionLevel">The indent level of this section</param>
    /// <param name="defaultIndention">The whitespace that lines the comment up with the command after it</param>
    /// <param name="options">The options that the configuration is parsed with</param>
    private void AddParsedComment(string command, string? sourceIndention, int indentionLevel, string defaultIndention, ConfigurationOptions options)
    {
        // a comment that is indented more than the command before it looks like its child, which happens when a fixup inserts that command
        if (_children.Count > 0 && !_children[^1].IsComment && sourceIndention?.Length > indentionLevel + _children[^1].Indention.Length)
            sourceIndention = null;

        // the whitespace can only be kept if it is more than what this section has, or if there is none
        if (sourceIndention?.Length > indentionLevel && !IsRoot)
            AddParsedSection(command, sourceIndention[indentionLevel..], options);
        else if (sourceIndention?.Length == 0 && !IsRoot)
        {
            var comment = CreateSection(this, command, options);
            comment._isUnindentedComment = true;
            _children.Add(comment);
        }
        else
            AddParsedSection(command, LastChildIndention ?? defaultIndention, options);
    }

    /// <summary>
    ///     Adds a section to the end of this one while a configuration is parsed, and keeps the whitespace before it
    /// </summary>
    internal ConfigurationSection AddParsedSection(string command, string indention, ConfigurationOptions options)
    {
        var section = CreateSection(this, command, options);

        // top level commands are not indented, and the first child sets the indention of all of the children
        if (!IsRoot && LastChildIndention == null)
            _childIndention = indention;
        else if (!IsRoot && _childIndention != indention)
        {
            section._unevenIndention = indention;
            _hasUnevenChildren = true;
        }

        _children.Add(section);

        return section;
    }

    /// <summary>
    ///     Splits the text of a configuration into lines
    /// </summary>
    private static List<SourceLine> ReadLines(string configuration)
    {
        var lines = new List<SourceLine>();

        for (var position = 0; position < configuration.Length;)
        {
            var line = new ConfigurationLine(configuration, position);

            lines.Add(new SourceLine(lines.Count + 1, line.Text.ToString(), line.Indention.Length, line.Command.ToString()) { Position = position });
            position = line.NextPosition;
        }

        return lines;
    }

    /// <summary>
    ///     Gets the section before this one that has the same parent
    /// </summary>
    /// <exception cref="IndexOutOfRangeException">This is the first child, or it does not have a parent</exception>
    public ConfigurationSection Previous()
    {
        if (Parent == null)
            throw new IndexOutOfRangeException();

        var index = Parent.IndexOf(this);

        if (index <= 0)
            throw new IndexOutOfRangeException();

        return Parent._children[index - 1];
    }

    /// <summary>
    ///     Gets the section before this one that has the same parent, or null if there is not one
    /// </summary>
    public ConfigurationSection? PreviousOrDefault()
    {
        if (Parent == null)
            return null;

        var index = Parent.IndexOf(this);

        if (index <= 0)
            return null;

        return Parent._children[index - 1];
    }

    /// <summary>
    ///     Removes a child
    /// </summary>
    /// <param name="section">The section to remove</param>
    /// <returns>This section, which is the parent of the section that was removed</returns>
    /// <exception cref="KeyNotFoundException">The section is not one of the children</exception>
    public ConfigurationSection Remove(ConfigurationSection section)
    {
        if (!TryRemove(section))
            throw new KeyNotFoundException();

        return this;
    }

    /// <summary>
    ///     Removes every child with a command
    /// </summary>
    /// <param name="command">The first line of the command</param>
    /// <returns>This section, which is the parent of the sections that were removed</returns>
    /// <exception cref="KeyNotFoundException">There is no child with the command</exception>
    public ConfigurationSection Remove(string command)
    {
        if (!TryRemove(command))
            throw new KeyNotFoundException();

        return this;
    }

    /// <summary>
    ///     Removes this section from its parent
    /// </summary>
    /// <returns>The section that was the parent of this section</returns>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection RemoveSelf()
    {
        // keep the parent, it is cleared when this section is removed
        var parent = Parent ?? throw new InvalidOperationException("A section without a parent cannot be removed");

        parent.TryRemove(this);

        return parent;
    }

    /// <summary>
    ///     Replaces this section, and its children, with a copy of another section
    /// </summary>
    /// <param name="section">The section to copy. If it is a root then all of its children are copied</param>
    /// <returns>The first section that was inserted</returns>
    /// <exception cref="ArgumentException">The section is a root without any children</exception>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection Replace(ConfigurationSection section)
    {
        if (Parent == null)
            throw new InvalidOperationException("A section without a parent cannot be replaced");

        var childIndex = GetSiblingIndex();
        var parent = Parent;

        var sectionClones = section.Clone(parent);
        if (sectionClones.Count == 0)
            throw new ArgumentException("There are no sections to replace this section with", nameof(section));

        // remove this section first, since it can be the end command and there can only be one
        RemoveSelf();
        parent.InsertClones(childIndex, sectionClones);

        // nothing is inserted at the index when the only new section is an end command
        return sectionClones.FirstOrDefault() ?? parent._children.Last();
    }

    /// <summary>
    ///     Replaces this section with a new command. The children of this section are removed.
    ///     Use <see cref="Replace(string, bool)" /> to keep the children, such as when an interface is renamed.
    /// </summary>
    /// <param name="line">The new command</param>
    /// <returns>The section that was inserted</returns>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection Replace(string line)
    {
        return Replace(line, false);
    }

    /// <summary>
    ///     Replaces this section with a new command
    /// </summary>
    /// <param name="line">The new command</param>
    /// <param name="keepChildren">True to copy the children of this section to the new section, false to remove them</param>
    /// <returns>The section that was inserted</returns>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection Replace(string line, bool keepChildren)
    {
        if (Parent == null)
            throw new InvalidOperationException("A section without a parent cannot be replaced");

        // keep the parent, it is cleared when this node is removed
        var parent = Parent;

        // get the index of this node
        var childIndex = GetSiblingIndex();

        // create a new node to replace this node
        var newSection = CreateSection(parent, ValidateCommand(line, parent.IsRoot), Root._options);
        newSection._childIndention = _childIndention;

        // optionally copy children to the replacement node
        if (keepChildren)
            newSection.AddRange(this);

        // remove this node from its parent
        RemoveSelf();

        // insert the replacement node in this nodes place
        return parent.InsertSection(childIndex, newSection);
    }

    /// <summary>
    ///     Replaces this section with a new command, and changes the indention of all of the children of its parent. The children of this section are removed.
    ///     Use <see cref="Replace(string, int, bool)" /> to keep the children, such as when an interface is renamed.
    /// </summary>
    /// <param name="line">The new command</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <returns>The section that was inserted</returns>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection Replace(string line, int additionalIndention)
    {
        return Replace(line, additionalIndention, false);
    }

    /// <summary>
    ///     Replaces this section with a new command, and changes the indention of all of the children of its parent
    /// </summary>
    /// <param name="line">The new command</param>
    /// <param name="additionalIndention">The new <see cref="AdditionalChildIndention" /> of the parent, which applies to all of its children</param>
    /// <param name="keepChildren">True to copy the children of this section to the new section, false to remove them</param>
    /// <returns>The section that was inserted</returns>
    /// <exception cref="InvalidOperationException">This section does not have a parent</exception>
    public ConfigurationSection Replace(string line, int additionalIndention, bool keepChildren)
    {
        // check this first, so that nothing is replaced when it is not valid
        ArgumentOutOfRangeException.ThrowIfNegative(additionalIndention);

        var newSection = Replace(line, keepChildren);
        newSection.Parent!.AdditionalChildIndention = additionalIndention;

        return newSection;
    }

    /// <summary>
    ///     Finds the sections with a path that matches regular expressions. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="patterns">A regular expression for each level of the path</param>
    /// <returns>The sections that match the last pattern</returns>
    public ConfigurationSection[] Search([StringSyntax(StringSyntaxAttribute.Regex)] params string[] patterns)
    {
        return Match(patterns).Select(item => item.Section!).ToArray();
    }

    /// <summary>
    ///     Finds the sections with a path that matches regular expressions. The first one is matched with the children of this section, the next one with their children, and so on.
    /// </summary>
    /// <param name="patterns">A regular expression for each level of the path</param>
    /// <returns>The sections that match the last pattern</returns>
    public ConfigurationSection[] Search(params Regex[] patterns)
    {
        return Match(patterns).Select(item => item.Section!).ToArray();
    }

    /// <summary>
    ///     Finds the sections with a path that matches regular expressions, starting from a list of sections instead of the children of this section
    /// </summary>
    /// <param name="patterns">A regular expression for each level of the path</param>
    /// <param name="sections">The sections that are matched with the first pattern</param>
    /// <returns>The matches of every level, for each section that matches the last pattern</returns>
    public SectionMatchGroup[] SearchChildren(Regex[] patterns, List<ConfigurationSection> sections)
    {
        if (patterns.Length == 0)
            return Array.Empty<SectionMatchGroup>();

        List<SectionMatchGroup> matches = new();

        // the matches of the levels above the current section
        var matchedPath = new Stack<SectionMatch>();

        // the stack returns the last section first, so sections are added in reverse to search them in the order of the configuration
        var sectionsToSearch = new Stack<(ConfigurationSection Section, int Depth)>(sections.Select(section => (item: section, 0)).Reverse());

        while (sectionsToSearch.TryPop(out var current))
        {
            // remove the matches that belong to a section that was searched before this one
            while (matchedPath.Count > current.Depth)
                matchedPath.Pop();

            var match = patterns[current.Depth].Match(current.Section.Command);
            if (match.Success)
            {
                matchedPath.Push(new SectionMatch(match, current.Section));

                // if the maximum depth has been reached, add the history to the match list
                if (current.Depth == patterns.Length - 1)
                    matches.Add(new SectionMatchGroup(matchedPath.Reverse().ToArray()));
                // otherwise push any children onto the stack
                else
                    foreach (var child in current.Section.Children().Reverse())
                        sectionsToSearch.Push((child, current.Depth + 1));
            }
        }

        return matches.ToArray();
    }

    /// <summary>
    ///     Determines if this is a comment that is written the way it was parsed, which is without any indention.
    ///     Without a command after it, it would belong to another section when the text is parsed again.
    /// </summary>
    private bool IsWrittenWithoutIndention()
    {
        return _isUnindentedComment && Parent!._children.FindIndex(Parent.IndexOf(this) + 1, sibling => !sibling.IsComment) >= 0;
    }

    /// <summary>
    ///     Gets the command the way that it can be typed on a device
    /// </summary>
    private string GetTypedLine()
    {
        return TextCommands.ReplaceDisplayedDelimiter(Line!, Parent?.IsRoot ?? true, true);
    }

    /// <summary>
    ///     Writes this section and everything below it as the text of a configuration
    /// </summary>
    /// <remarks>
    ///     A device displays the delimiter of a banner as ^C, but it does not read a ^C that is pasted as one character.
    ///     Such a banner is written with a delimiter that can be typed, such as ^, and without the lines of the letter C that are left from pasting it before.
    /// </remarks>
    public override string ToString()
    {
        var output = new StringBuilder();

        if (!IsRoot)
            output.AppendLine(GetTypedLine());

        var indentions = new Stack<string>();

        foreach (var section in Descendants())
        {
            // collect the indention of each parent, up to this section or a top level command
            for (var current = section; current != this && !current.Parent!.IsRoot; current = current.Parent)
                indentions.Push(current.Indention);

            if (section.IsWrittenWithoutIndention())
                indentions.Clear();

            while (indentions.TryPop(out var indention))
                output.Append(indention);

            output.AppendLine(section.GetTypedLine());
        }

        return output.ToString();
    }

    /// <summary>
    ///     Adds a command to the end of this section, unless there already is a child with the same command
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <returns>True if the command was added</returns>
    public bool TryAdd(string line)
    {
        return TryAdd(line, out _);
    }

    /// <summary>
    ///     Adds a command, unless there already is a child with the same command
    /// </summary>
    /// <param name="line">The command to add</param>
    /// <param name="section">The new section, or the existing one if nothing was added</param>
    /// <returns>True if the command was added</returns>
    public bool TryAdd(string line, out ConfigurationSection section)
    {
        var existingSection = FindByLine(line);
        section = existingSection ?? Add(line);

        return existingSection == null;
    }

    /// <summary>
    ///     Adds a copy of a section and its children, unless there already is a child with the same command
    /// </summary>
    /// <param name="section">The section to copy</param>
    /// <returns>True if the section was added</returns>
    /// <exception cref="ArgumentException">The section is a root, which does not have a command</exception>
    public bool TryAdd(ConfigurationSection section)
    {
        return TryAdd(section, out _);
    }

    /// <summary>
    ///     Adds a copy of a section and its children, unless there already is a child with the same command
    /// </summary>
    /// <param name="section">The section to copy</param>
    /// <param name="newSection">The new section, or the existing one if nothing was added</param>
    /// <returns>True if the section was added</returns>
    /// <exception cref="ArgumentException">The section is a root, which does not have a command</exception>
    public bool TryAdd(ConfigurationSection section, out ConfigurationSection newSection)
    {
        if (section.IsRoot)
            throw new ArgumentException("A root does not have a command", nameof(section));

        var existingSection = FindByLine(section.Line!);
        newSection = existingSection ?? Add(section);

        return existingSection == null;
    }

    /// <summary>
    ///     Gets the first child with a command
    /// </summary>
    /// <param name="command">The first line of the command</param>
    /// <param name="section">The child, or null if there is not one</param>
    /// <returns>True if there is a child with the command</returns>
    public bool TryGet(string command, [NotNullWhen(true)] out ConfigurationSection? section)
    {
        var foundSection = _children.FirstOrDefault(item => item.Command == command);

        if (foundSection == null)
        {
            section = null;
            return false;
        }

        section = foundSection;
        return true;
    }

    /// <summary>
    ///     Removes a child
    /// </summary>
    /// <param name="section">The section to remove</param>
    /// <returns>True if the section was one of the children</returns>
    public bool TryRemove(ConfigurationSection section)
    {
        var index = IndexOf(section);

        if (index < 0)
            return false;

        RemoveAt(index);

        return true;
    }

    /// <summary>
    ///     Removes every child with a command
    /// </summary>
    /// <param name="command">The first line of the command</param>
    /// <returns>True if anything was removed</returns>
    public bool TryRemove(string command)
    {
        // remove all of the matching sections in a single pass
        var removedCount = _children.RemoveAll(section =>
        {
            if (section.Command != command)
                return false;

            section.Parent = null;

            return true;
        });

        return removedCount > 0;
    }

    /// <summary>
    ///     Compares two configurations.
    ///     The order of the commands is ignored, except for the commands that a device evaluates in order, such as the entries of access lists and community lists, and the classes of policy maps.
    ///     Comments, and the delimiters of banners, are also ignored.
    /// </summary>
    /// <param name="first">The configuration to compare from, such as the current one</param>
    /// <param name="second">The configuration to compare to, such as the intended one</param>
    public static ComparisionResult Compare(ConfigurationSection first, ConfigurationSection second)
    {
        var mergedSection = new ConfigurationSection();
        var memberships = new Dictionary<ConfigurationSection, SectionMembership>();
        var sectionsToMerge = new Queue<(ConfigurationSection Source, ConfigurationSection Destination)>();
        var sectionsInSecondOrder = new List<ConfigurationSection>();

        // copy the first configuration section, which marks everything as unique to it
        // a section is marked again when it is also found in the second one
        sectionsToMerge.Enqueue((first, mergedSection));

        while (sectionsToMerge.TryDequeue(out var parent))
            foreach (var sourceSection in GetCommands(parent.Source))
            {
                var destinationSection = parent.Destination.AddCopy(sourceSection);
                memberships[destinationSection] = SectionMembership.First;

                if (sourceSection._children.Count > 0)
                    sectionsToMerge.Enqueue((sourceSection, destinationSection));
            }

        // merge the second configuration section
        sectionsToMerge.Enqueue((second, mergedSection));

        while (sectionsToMerge.TryDequeue(out var parent))
        {
            var sourceSections = GetCommands(parent.Source).ToList();
            var matchingIndexes = FindMatchingIndexes(parent.Source, sourceSections, parent.Destination);

            // when every section has a match there is nothing to add
            if (Array.IndexOf(matchingIndexes, -1) < 0)
            {
                for (var sourceIndex = 0; sourceIndex < sourceSections.Count; sourceIndex++)
                {
                    var matchingSection = parent.Destination._children[matchingIndexes[sourceIndex]];
                    memberships[matchingSection] = SectionMembership.Both;
                    sectionsInSecondOrder.Add(matchingSection);

                    if (sourceSections[sourceIndex]._children.Count > 0)
                        sectionsToMerge.Enqueue((sourceSections[sourceIndex], matchingSection));
                }

                continue;
            }

            // new sections are added to a linked list, since adding each of them to the children would move all of the children after it
            var destinationSections = new LinkedList<ConfigurationSection>(parent.Destination._children);
            var destinationNodes = GetNodes(destinationSections).ToArray();
            var endNode = parent.Destination.HasEnd() ? destinationSections.Last : null;

            LinkedListNode<ConfigurationSection>? previousNode = null;
            var previousGroupNodes = new Dictionary<string, LinkedListNode<ConfigurationSection>>();
            Dictionary<string, LinkedListNode<ConfigurationSection>>? firstGroupNodes = null;

            for (var sourceIndex = 0; sourceIndex < sourceSections.Count; sourceIndex++)
            {
                var sourceSection = sourceSections[sourceIndex];
                var group = OrderedCommands.GetGroup(parent.Source, sourceSection.Command);

                LinkedListNode<ConfigurationSection> destinationNode;
                if (matchingIndexes[sourceIndex] >= 0)
                {
                    destinationNode = destinationNodes[matchingIndexes[sourceIndex]];
                    memberships[destinationNode.Value] = SectionMembership.Both;
                }
                else
                {
                    // there was no matching section, add the new section after the section that it follows in the second configuration section
                    // when the order matters, that is the section that it follows in its group, or the start of the group if it is the first one
                    var newSection = new ConfigurationSection(parent.Destination, sourceSection.Line);

                    if (mergedSection == parent.Destination && newSection.Line == "end")
                        destinationNode = destinationSections.AddLast(newSection);
                    else if (group != null && previousGroupNodes.TryGetValue(group, out var previousGroupNode))
                        destinationNode = destinationSections.AddAfter(previousGroupNode, newSection);
                    else if (group != null && (firstGroupNodes ??= GetFirstGroupNodes(parent.Source, destinationNodes)).TryGetValue(group, out var firstGroupNode))
                        destinationNode = destinationSections.AddBefore(firstGroupNode, newSection);
                    else if (previousNode != null)
                        destinationNode = destinationSections.AddAfter(previousNode, newSection);
                    else if (endNode != null)
                        destinationNode = destinationSections.AddBefore(endNode, newSection);
                    else
                        destinationNode = destinationSections.AddLast(newSection);

                    memberships[newSection] = SectionMembership.Second;
                }

                previousNode = destinationNode;
                sectionsInSecondOrder.Add(destinationNode.Value);

                if (sourceSection._children.Count > 0)
                    sectionsToMerge.Enqueue((sourceSection, destinationNode.Value));

                if (group != null)
                    previousGroupNodes[group] = destinationNode;
            }

            parent.Destination._children.Clear();
            parent.Destination._children.AddRange(destinationSections);
        }

        return new ComparisionResult(new ComparisionContext(mergedSection, memberships), first, sectionsInSecondOrder);

        // the children that are not comments
        static IEnumerable<ConfigurationSection> GetCommands(ConfigurationSection section)
        {
            return section._children.Where(item => !item.IsComment);
        }

        // the first node of every group, such as the first entry of each access list
        static Dictionary<string, LinkedListNode<ConfigurationSection>> GetFirstGroupNodes(ConfigurationSection source, LinkedListNode<ConfigurationSection>[] nodes)
        {
            var firstNodes = new Dictionary<string, LinkedListNode<ConfigurationSection>>();

            foreach (var node in nodes)
                if (OrderedCommands.GetGroup(source, node.Value.Command) is { } group)
                    firstNodes.TryAdd(group, node);

            return firstNodes;
        }

        static IEnumerable<LinkedListNode<ConfigurationSection>> GetNodes(LinkedList<ConfigurationSection> sections)
        {
            for (var node = sections.First; node != null; node = node.Next)
                yield return node;
        }
    }

    /// <summary>
    ///     Finds the child of the destination that matches each of the source sections
    /// </summary>
    /// <returns>The index of the matching child for each source section, or -1 if there is not one</returns>
    private static int[] FindMatchingIndexes(ConfigurationSection source, List<ConfigurationSection> sourceSections, ConfigurationSection destination)
    {
        // the index of the first child with each line
        // a line can be repeated, so each index leads to the index of the next child with the same line
        var firstIndexes = new Dictionary<string, int>(destination._children.Count);
        var nextIndexes = new int[destination._children.Count];

        for (var index = destination._children.Count - 1; index >= 0; index--)
        {
            var line = TextCommands.GetComparisonKey(destination._children[index].Line!, source.IsRoot);

            nextIndexes[index] = firstIndexes.GetValueOrDefault(line, -1);
            firstIndexes[line] = index;
        }

        var matchingIndexes = new int[sourceSections.Count];
        var isOrdered = false;

        for (var sourceIndex = 0; sourceIndex < sourceSections.Count; sourceIndex++)
        {
            var line = TextCommands.GetComparisonKey(sourceSections[sourceIndex].Line!, source.IsRoot);
            var matchingIndex = firstIndexes.GetValueOrDefault(line, -1);

            matchingIndexes[sourceIndex] = matchingIndex;

            // the next section with the same line matches the next child with the same line
            if (matchingIndex >= 0)
                firstIndexes[line] = nextIndexes[matchingIndex];

            isOrdered = isOrdered || OrderedCommands.GetGroup(source, sourceSections[sourceIndex].Command) != null;
        }

        if (!isOrdered)
            return matchingIndexes;

        // when the order matters, a section that moved is not a match
        var orderedGroups = Enumerable.Range(0, sourceSections.Count)
            .Where(sourceIndex => matchingIndexes[sourceIndex] >= 0)
            .GroupBy(sourceIndex => OrderedCommands.GetGroup(source, sourceSections[sourceIndex].Command))
            .Where(group => group.Key != null);

        foreach (var group in orderedGroups)
        {
            var sourceIndexes = group.ToList();
            var sectionsInOrder = FindLongestIncreasingSubsequence(sourceIndexes.ConvertAll(sourceIndex => matchingIndexes[sourceIndex]));

            for (var groupIndex = 0; groupIndex < sourceIndexes.Count; groupIndex++)
                if (!sectionsInOrder[groupIndex])
                    matchingIndexes[sourceIndexes[groupIndex]] = -1;
        }

        return matchingIndexes;
    }

    /// <summary>
    ///     Finds the fewest values that need to be skipped so that the remaining values are in increasing order
    /// </summary>
    /// <returns>True for each value that is part of the subsequence, false if it has to be skipped</returns>
    private static bool[] FindLongestIncreasingSubsequence(List<int> values)
    {
        // the index of the smallest value that ends a subsequence of each length
        // a smaller value is always better, since more of the values after it are larger
        var lastIndexes = new List<int>();
        var previousIndexes = new int[values.Count];

        for (var index = 0; index < values.Count; index++)
        {
            var low = 0;
            var high = lastIndexes.Count;

            while (low < high)
            {
                var middle = (low + high) / 2;

                if (values[lastIndexes[middle]] < values[index])
                    low = middle + 1;
                else
                    high = middle;
            }

            previousIndexes[index] = low > 0 ? lastIndexes[low - 1] : -1;

            if (low == lastIndexes.Count)
                lastIndexes.Add(index);
            else
                lastIndexes[low] = index;
        }

        // walk back from the end of the longest subsequence
        var isIncluded = new bool[values.Count];

        for (var index = lastIndexes.Count > 0 ? lastIndexes[^1] : -1; index >= 0; index = previousIndexes[index])
            isIncluded[index] = true;

        return isIncluded;
    }
}
