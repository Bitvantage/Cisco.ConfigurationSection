/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     The fixups that come with the library
/// </summary>
public static class PatchFixups
{
    /// <summary>
    ///     The fixups that a patch uses by default
    /// </summary>
    public static IReadOnlyList<PatchFixup> BuiltIn { get; } =
    [
        new CertificateFixup(),
        new SectionEndFixup(),
        new IpAddressFixup(),
        new BannerFixup(),
        new UsernameFixup(),
        new PasswordFixup(),
        new NumberedAccessListFixup(),
        new AllowedVlanFixup(),
        new BgpNeighborFixup(),
        new VrfForwardingFixup(),
        new IpSlaFixup(),
        new ShutdownFixup(),
        new AddressFamilyExitFixup()
    ];
}
