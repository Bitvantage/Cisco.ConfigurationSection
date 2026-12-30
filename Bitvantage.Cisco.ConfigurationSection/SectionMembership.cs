/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco
{
    /// <summary>
    /// The configurations that a <see cref="ConfigurationSection"/> is in. A section that is in both has both flags.
    /// </summary>
    [Flags]
    public enum SectionMembership
    {
        /// <summary>
        /// The section is in the first configuration
        /// </summary>
        First = 1,

        /// <summary>
        /// The section is in the second configuration
        /// </summary>
        Second = 2,
    }
}
