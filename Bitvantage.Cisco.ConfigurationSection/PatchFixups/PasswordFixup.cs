/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Changes a password or a key without removing the old one first, since the new one replaces it.
///     Without the key of a TACACS server, for example, the device could refuse the rest of the patch.
/// </summary>
/// <remarks>
///     The passwords of users are handled by <see cref="UsernameFixup" />. The key of 'ip ospf message-digest-key' is not included, since a device does not accept a new key until the old one is removed.
/// </remarks>
public class PasswordFixup : PatchFixup
{
    /// <summary>
    ///     The commands that have a password, and the start of the section that they are in, which is null for a top level command
    /// </summary>
    private static readonly (string? ParentPrefix, Regex CommandRegex)[] PasswordCommands =
    [
        (null, CreateRegex(@"enable (password|secret)( level \d+)?")),
        (null, CreateRegex(@"(tacacs|radius)-server (host \S+ (.+ )?)?key")),
        ("tacacs server ", CreateRegex("key")),
        ("radius server ", CreateRegex("key")),
        ("line ", CreateRegex("password")),
        ("router bgp ", CreateRegex(@"neighbor \S+ password")),
        ("address-family ", CreateRegex(@"neighbor \S+ password")),
        ("key ", CreateRegex("key-string")),
        ("interface ", CreateRegex("ip ospf authentication-key")),
        ("interface ", CreateRegex(@"standby \d+ authentication md5 key-string"))
    ];

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        foreach (var (parentPrefix, commandRegex) in PasswordCommands)
        {
            if (parentPrefix == null ? removed.ParentCommand != null : removed.ParentCommand?.StartsWith(parentPrefix, StringComparison.Ordinal) != true)
                continue;

            if (commandRegex.Match(removed.Command) is not { Success: true } match)
                continue;

            if (removed.Section.Parent!.Children().Any(section => IsReplacement(section, commandRegex, match)))
                removed.Skip();

            return;
        }

        bool IsReplacement(ConfigurationSection section, Regex commandRegex, Match match)
        {
            return removed.Merged.SectionMatch[section] == SectionMembership.Second && commandRegex.Match(section.Command).Groups["name"].Value == match.Groups["name"].Value;
        }
    }

    /// <summary>
    ///     Creates a regular expression for a command that ends with a password, which can have the number of its encryption type before it
    /// </summary>
    private static Regex CreateRegex(string namePattern)
    {
        return new Regex($@"^(?<name>{namePattern}) (\d+ )?\S+$");
    }
}
