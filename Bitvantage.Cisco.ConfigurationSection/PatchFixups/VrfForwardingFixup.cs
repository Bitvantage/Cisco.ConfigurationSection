/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Adds the addresses and the other layer 3 commands of an interface again when its VRF is changed
/// </summary>
/// <remarks>
///     A device removes the addresses of an interface when it is added to a VRF, and also when it is removed from one. NX-OS removes all of the layer 3 commands.
///     A command that the device did not remove does not change when it is added again.
/// </remarks>
public partial class VrfForwardingFixup : DependentLinesFixup
{
    private const string VrfPattern = "^((ip )?vrf forwarding|vrf member) ";

    [GeneratedRegex(VrfPattern)]
    private static partial Regex VrfRegex { get; }

    // the address can also be after the name of a VRF, or the global keyword
    [GeneratedRegex(@"^ip helper-address \d")]
    private static partial Regex HelperAddressRegex { get; }

    /// <summary>
    ///     Creates the fixup
    /// </summary>
    public VrfForwardingFixup() : base(VrfPattern, "^(ip|ipv6|standby|hsrp|vrrp) (?!vrf )")
    {
        IncludeAdded = true;
    }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (!IsOnInterface(removed))
            return;

        RecreateHelperAddresses(removed);
        base.OnRemove(removed);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (!IsOnInterface(added))
            return;

        RecreateHelperAddresses(added);
        base.OnAdd(added);
    }

    /// <summary>
    ///     Removes the helper addresses before the VRF is changed.
    ///     A device keeps them, but it adds the name of the old VRF, so 'ip helper-address 10.0.0.1' becomes 'ip helper-address vrf A 10.0.0.1'.
    /// </summary>
    private static void RecreateHelperAddresses(PatchCommand command)
    {
        if (!VrfRegex.IsMatch(command.Command))
            return;

        foreach (var section in command.Section.Parent!.Children().Where(section => HelperAddressRegex.IsMatch(section.Command)).ToList())
            command.Recreate(section);
    }

    // other sections can also have a VRF, such as a group of RADIUS servers
    private static bool IsOnInterface(PatchCommand command)
    {
        return command.ParentCommand?.StartsWith("interface ", StringComparison.Ordinal) == true;
    }
}
