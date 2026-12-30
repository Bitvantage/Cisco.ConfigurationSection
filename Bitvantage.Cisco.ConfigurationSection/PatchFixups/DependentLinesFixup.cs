/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Adds the commands again that a device removes together with another command.
///     For example, 'no neighbor 10.0.0.1 remote-as 65001' removes every command that starts with 'neighbor 10.0.0.1'.
/// </summary>
public partial class DependentLinesFixup : PatchFixup
{
    // a name in braces, but not a quantifier such as {2} or a Unicode category such as \p{Lu}
    [GeneratedRegex(@"(?<!\\[pP])\{(?<name>[A-Za-z_]\w*)\}")]
    private static partial Regex PlaceholderRegex { get; }

    private readonly Regex _commandRegex;
    private readonly string _dependentPattern;

    /// <summary>
    ///     Creates a fixup from two regular expressions
    /// </summary>
    /// <param name="commandPattern">Matches the command that other commands depend on, such as '^neighbor (?&lt;peer&gt;\S+) remote-as '</param>
    /// <param name="dependentPattern">
    ///     Matches the commands that depend on it, such as '^neighbor {peer} '. A name in braces stands for the text of the group with that name in the other expression.
    ///     The commands can be in the same section, or in the sections below it such as an address family.
    /// </param>
    /// <exception cref="ArgumentException">A regular expression is not valid, or a name in braces is not the name of a group</exception>
    public DependentLinesFixup([StringSyntax(StringSyntaxAttribute.Regex)] string commandPattern, string dependentPattern)
    {
        ArgumentNullException.ThrowIfNull(commandPattern);
        ArgumentNullException.ThrowIfNull(dependentPattern);

        _commandRegex = new Regex(commandPattern);
        _dependentPattern = dependentPattern;

        var groupNames = _commandRegex.GetGroupNames();

        foreach (Match placeholder in PlaceholderRegex.Matches(dependentPattern))
            if (!groupNames.Contains(placeholder.Groups["name"].Value))
                throw new ArgumentException($"The command pattern does not have a group with the name {placeholder.Groups["name"].Value}", nameof(dependentPattern));

        // an invalid expression should fail here, and not when a patch needs it
        _ = CreateDependentRegex(_commandRegex.Match(""));
    }

    /// <summary>
    ///     True if the device also removes the commands when the command that they depend on is added. The default is false.
    /// </summary>
    public bool IncludeAdded { get; init; }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        RestoreDependentLines(removed);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (IncludeAdded)
            RestoreDependentLines(added);
    }

    /// <summary>
    ///     Determines if the commands in a section can depend on a command that is next to the section. The default is always true.
    /// </summary>
    /// <param name="section">The section, such as an address family</param>
    protected virtual bool CanHaveDependentLines(ConfigurationSection section)
    {
        return true;
    }

    private void RestoreDependentLines(PatchCommand command)
    {
        // nothing is lost when the command stays the way that it is
        if (command.PatchLine == null || _commandRegex.Match(command.Command) is not { Success: true } match)
            return;

        RestoreLines(command, CreateDependentRegex(match));
    }

    /// <summary>
    ///     Adds the commands again that match a regular expression, and are in the same section as a command or in the sections below it
    /// </summary>
    /// <param name="command">The command that the other commands depend on</param>
    /// <param name="dependentRegex">Matches the commands that the device removes</param>
    protected void RestoreLines(PatchCommand command, Regex dependentRegex)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(dependentRegex);

        var remainingSections = new Stack<ConfigurationSection>(command.Section.Parent!.Children().Where(section => section != command.Section).Reverse());

        while (remainingSections.TryPop(out var section))
        {
            // a section is added again with everything below it
            if (dependentRegex.IsMatch(section.Command))
                command.Restore(section);
            else if (section.Count > 0 && CanHaveDependentLines(section))
                foreach (var child in section.Children().Reverse())
                    remainingSections.Push(child);
        }
    }

    /// <summary>
    ///     Replaces the names in braces with the text that they stand for
    /// </summary>
    private Regex CreateDependentRegex(Match match)
    {
        return new Regex(PlaceholderRegex.Replace(_dependentPattern, placeholder => Regex.Escape(match.Groups[placeholder.Groups["name"].Value].Value)));
    }
}
