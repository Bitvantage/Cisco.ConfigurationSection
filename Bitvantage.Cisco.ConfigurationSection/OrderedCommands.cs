/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco
{
    /// <summary>
    /// Identifies the commands that a device evaluates in order, such as the entries of an access list.
    /// The order of all other commands does not change how a device behaves.
    /// </summary>
    internal static partial class OrderedCommands
    {
        // a device uses the first entry that matches a packet
        private static readonly string[] OrderedParentPrefixes = { "ip access-list ", "ipv6 access-list ", "mac access-list ", "arp access-list " };

        private const string PolicyMapPrefix = "policy-map ";

        [GeneratedRegex(@"^access-list \d+$")]
        private static partial Regex NumberedAccessListRegex { get; }

        // the entries of these lists are top level commands, which start with the name of the list
        private static readonly string[] TopLevelListPrefixes = { "access-list ", "ip as-path access-list ", "ip community-list ", "ip extcommunity-list ", "ip large-community-list " };

        // the words that can be before the name of a community list
        private static readonly string[] CommunityListTypes = { "standard ", "expanded " };

        private static readonly string[] SequenceNumberPrefixes = { "seq ", "sequence " };

        /// <summary>
        /// Determines if the lines below a command are text, such as the hexadecimal numbers of a certificate or a public key, and not commands
        /// </summary>
        public static bool HasTextLines(string command)
        {
            return command.StartsWith("certificate ", StringComparison.Ordinal) || command is "key-string" or "http-raw-request";
        }

        /// <summary>
        /// Determines if removing one command of a group removes all of them.
        /// On IOS, 'no access-list 10 permit any' removes access list 10.
        /// </summary>
        public static bool IsRemovedAsGroup(string group)
        {
            return NumberedAccessListRegex.IsMatch(group);
        }

        /// <summary>
        /// Gets the name of the group of siblings that a command is ordered in
        /// </summary>
        /// <returns>The name of the group, or null if the order of the command does not matter</returns>
        public static string? GetGroup(ConfigurationSection parent, string command)
        {
            if (parent.IsRoot)
                return GetTopLevelGroup(command);

            // the lines are a single value, such as a certificate
            if (HasTextLines(parent.Command))
                return parent.Command;

            if (HasSequenceNumber(command))
                return null;

            var parentCommand = parent.Command;

            // a device also uses the first class that matches, but the other commands of a policy map are not ordered
            // the default class is always last, no matter where it was added
            if (parentCommand.StartsWith(PolicyMapPrefix, StringComparison.Ordinal))
                return command.StartsWith("class ", StringComparison.Ordinal) && !command.EndsWith(" class-default", StringComparison.Ordinal) ? parentCommand : null;

            foreach (var prefix in OrderedParentPrefixes)
                if (parentCommand.StartsWith(prefix, StringComparison.Ordinal))
                    return parentCommand;

            return null;
        }

        /// <summary>
        /// Gets the start of a top level command that is an entry of a list, up to the name of the list
        /// </summary>
        private static string? GetTopLevelGroup(string command)
        {
            var prefix = Array.Find(TopLevelListPrefixes, item => command.StartsWith(item, StringComparison.Ordinal));

            if (prefix == null)
                return null;

            var nameIndex = prefix.Length;

            if (prefix.EndsWith("community-list ", StringComparison.Ordinal))
                nameIndex += Array.Find(CommunityListTypes, type => command.AsSpan(nameIndex).StartsWith(type))?.Length ?? 0;

            var nameEndIndex = command.IndexOf(' ', nameIndex);

            // a command without anything after the name is not an entry
            return nameEndIndex < 0 || HasSequenceNumber(command.AsSpan(nameEndIndex + 1)) ? null : command[..nameEndIndex];
        }

        /// <summary>
        /// An entry with a sequence number is ordered by the number, and not by where it is in the configuration.
        /// The number can be after a keyword, such as 'sequence 10' in an IPv6 access list.
        /// </summary>
        private static bool HasSequenceNumber(ReadOnlySpan<char> entry)
        {
            foreach (var prefix in SequenceNumberPrefixes)
                if (entry.StartsWith(prefix))
                    return true;

            return char.IsDigit(entry[0]);
        }
    }
}
