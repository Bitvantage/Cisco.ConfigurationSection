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
        // a device uses the first entry or class that matches a packet
        private static readonly string[] OrderedParentPrefixes = { "ip access-list ", "ipv6 access-list ", "mac access-list ", "arp access-list ", "policy-map " };

        [GeneratedRegex(@"^access-list \d+$")]
        private static partial Regex NumberedAccessListRegex { get; }

        private const string AccessListPrefix = "access-list ";

        /// <summary>
        /// Determines if the children of a command are the text of a certificate, and not commands
        /// </summary>
        public static bool IsCertificate(string command)
        {
            return command.StartsWith("certificate ", StringComparison.Ordinal);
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
            // the entries of a numbered access list are top level commands
            if (parent.IsRoot)
            {
                if (!command.StartsWith(AccessListPrefix, StringComparison.Ordinal))
                    return null;

                var nameEndIndex = command.IndexOf(' ', AccessListPrefix.Length);

                return nameEndIndex < 0 ? command : command[..nameEndIndex];
            }

            // the lines of a certificate are a single value
            if (IsCertificate(parent.Command))
                return parent.Command;

            // an entry with a sequence number is ordered by the number, and not by where it is in the configuration
            if (char.IsDigit(command[0]))
                return null;

            var parentCommand = parent.Command;
            foreach (var prefix in OrderedParentPrefixes)
                if (parentCommand.StartsWith(prefix, StringComparison.Ordinal))
                    return parentCommand;

            return null;
        }
    }
}
