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
    internal static class OrderedCommands
    {
        private static readonly Regex OrderedParentRegex = new(@"^((ip|ipv6|mac|arp) access-list|policy-map) ", RegexOptions.Compiled | RegexOptions.ExplicitCapture);
        private static readonly Regex NumberedAccessListRegex = new(@"^access-list \d+$", RegexOptions.Compiled);
        private static readonly Regex AccessListRegex = new(@"^access-list \S+", RegexOptions.Compiled);

        /// <summary>
        /// Determines if removing one command of a group removes all of them.
        /// On IOS, 'no access-list 10 permit any' removes access list 10.
        /// </summary>
        public static bool IsRemovedAsGroup(string group)
        {
            return NumberedAccessListRegex.IsMatch(group);
        }

        /// <summary>
        /// Gets the name of the group of siblings that a section is ordered in
        /// </summary>
        /// <returns>The name of the group, or null if the order of the section does not matter</returns>
        public static string? GetGroup(ConfigurationSection section)
        {
            if (section.Parent == null)
                return null;

            var command = section.Command;

            // the entries of a numbered access list are top level commands
            if (section.Parent.IsRoot)
            {
                var accessListMatch = AccessListRegex.Match(command);

                return accessListMatch.Success ? accessListMatch.Value : null;
            }

            // an entry with a sequence number is ordered by the number, and not by where it is in the configuration
            if (char.IsDigit(command[0]))
                return null;

            return OrderedParentRegex.IsMatch(section.Parent.Command) ? section.Parent.Command : null;
        }
    }
}
