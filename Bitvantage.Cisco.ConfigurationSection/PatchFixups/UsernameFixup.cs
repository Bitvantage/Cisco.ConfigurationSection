/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Changes the password of a user without removing the user first, so the user can log in all the time.
///     When the user has to be removed, the user is added again directly after it.
/// </summary>
/// <remarks>
///     A new password replaces the old one, but it cannot replace a secret, and an option that is left out stays.
///     A device removes the whole user when any of the commands of the user is negated.
/// </remarks>
public partial class UsernameFixup : PatchFixup
{
    [GeneratedRegex(@"^username (?<name>\S+) ")]
    private static partial Regex UserRegex { get; }

    // the options are before the password on IOS, and after it on NX-OS
    [GeneratedRegex(@"^username \S+ (?<options>.*?)(?<password>nopassword|(password|secret) (\d+ )?\S+)(?<otherOptions>.*)$")]
    private static partial Regex PasswordRegex { get; }

    [GeneratedRegex(@"\bprivilege \d+ ")]
    private static partial Regex PrivilegeRegex { get; }

    [GeneratedRegex(@"^no username (?<name>\S+)$")]
    private static partial Regex RemovalRegex { get; }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (removed.ParentCommand != null || UserRegex.Match(removed.Command) is not { Success: true } match)
            return;

        var newSections = removed.Section.Parent!.Children()
            .Where(section => section.Command.StartsWith(match.Value, StringComparison.Ordinal) && removed.Merged.SectionMatch[section] != SectionMembership.First)
            .ToList();

        if (newSections.Exists(section => CanReplace(removed.Command, section.Command)))
        {
            removed.Skip();
            return;
        }

        // everything else of the user is removed together with the command
        removed.Replace($"no username {match.Groups["name"].Value}");
        newSections.ForEach(removed.Restore);
    }

    /// <inheritdoc />
    public override void OnPatched(ComparisionContext patch)
    {
        foreach (var removal in patch.Section.Children().Where(section => patch.SectionMatch[section] == SectionMembership.First).ToList())
        {
            if (RemovalRegex.Match(removal.Command) is not { Success: true } match)
                continue;

            var newSection = patch.Section.Children().FirstOrDefault(section => patch.SectionMatch[section] == SectionMembership.Second && section.Command.StartsWith($"username {match.Groups["name"].Value} ", StringComparison.Ordinal));

            if (newSection == null)
                continue;

            var command = removal.Command;
            removal.RemoveSelf();
            patch.SectionMatch.Add(newSection.AddBeforeSelf(command), SectionMembership.First);
        }
    }

    /// <summary>
    ///     Determines if a new command replaces everything of an old command
    /// </summary>
    private static bool CanReplace(string oldCommand, string newCommand)
    {
        var oldMatch = PasswordRegex.Match(oldCommand);
        var newMatch = PasswordRegex.Match(newCommand);

        if (!oldMatch.Success || !newMatch.Success)
            return false;

        var oldType = GetPasswordType(oldMatch);

        // a user without a password can get either of them
        if (oldType != "nopassword" && oldType != GetPasswordType(newMatch))
            return false;

        var oldOptions = oldMatch.Groups["options"].Value;
        var newOptions = newMatch.Groups["options"].Value;

        // another privilege level replaces the old one
        if (PrivilegeRegex.IsMatch(newOptions))
            oldOptions = PrivilegeRegex.Replace(oldOptions, "");

        return oldMatch.Groups["otherOptions"].Value == newMatch.Groups["otherOptions"].Value
               && oldOptions.Split(' ').All(newOptions.Split(' ').Contains);
    }

    private static string GetPasswordType(Match match)
    {
        return match.Groups["password"].Value.Split(' ')[0];
    }
}
