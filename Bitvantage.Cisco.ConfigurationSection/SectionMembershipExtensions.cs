/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco
{
    internal static class SectionMembershipExtensions
    {
        extension(SectionMembership)
        {
            /// <summary>
            /// The section is in the first and the second configuration
            /// </summary>
            public static SectionMembership Both => SectionMembership.First | SectionMembership.Second;
        }
    }
}
