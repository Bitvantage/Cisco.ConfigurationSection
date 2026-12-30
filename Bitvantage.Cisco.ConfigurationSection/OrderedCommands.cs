/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   This program is free software: you can redistribute it and/or modify
   it under the terms of the GNU Affero General Public License as published by
   the Free Software Foundation, either version 3 of the License, or
   (at your option) any later version.

   This program is distributed in the hope that it will be useful,
   but WITHOUT ANY WARRANTY; without even the implied warranty of
   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
   GNU Affero General Public License for more details.

   You should have received a copy of the GNU Affero General Public License
   along with this program.  If not, see <http://www.gnu.org/licenses/>.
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
        private static readonly string[] OrderedParentPrefixes = { "ip access-list ", "ipv6 access-list ", "mac access-list ", "arp access-list ", "policy-map " };
        [GeneratedRegex(@"^access-list \d+$")]
        private static partial Regex NumberedAccessListRegex { get; }

        private const string AccessListPrefix = "access-list ";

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
