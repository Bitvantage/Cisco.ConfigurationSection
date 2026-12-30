/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Removes an IP SLA operation and adds it again when one of its commands is changed. An operation cannot be changed after it is scheduled.
///     The device removes the schedule and the reactions of an operation together with it, so they are also added again.
/// </summary>
public partial class IpSlaFixup() : DependentLinesFixup(OperationPattern, @"^ip sla [a-z]\S* {operation}( |$)")
{
    private const string OperationPattern = @"^ip sla (?<operation>\d+)$";

    [GeneratedRegex(OperationPattern)]
    private static partial Regex OperationRegex { get; }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        base.OnRemove(removed);

        if (FindOperation(removed) is not { } operation)
            return;

        // everything is removed together with the operation
        removed.Skip();
        removed.Recreate(operation);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        base.OnAdd(added);

        if (FindOperation(added) is { } operation)
            added.Recreate(operation);
    }

    /// <summary>
    ///     Finds the operation that a command is a part of
    /// </summary>
    private static ConfigurationSection? FindOperation(PatchCommand command)
    {
        return command.Section.Ancestors().FirstOrDefault(section => OperationRegex.IsMatch(section.Command));
    }
}
