/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Adds the addresses and the other layer 3 commands of an interface again when its VRF is changed
/// </summary>
/// <remarks>
///     A device removes the addresses of an interface when it is added to a VRF, and also when it is removed from one. NX-OS removes all of the layer 3 commands.
///     A command that the device did not remove does not change when it is added again.
/// </remarks>
public class VrfForwardingFixup : DependentLinesFixup
{
    /// <summary>
    ///     Creates the fixup
    /// </summary>
    public VrfForwardingFixup() : base("^((ip )?vrf forwarding|vrf member) ", "^(ip|ipv6|standby|hsrp|vrrp) (?!vrf )")
    {
        IncludeAdded = true;
    }

    /// <inheritdoc />
    public override void OnRemove(RemovedCommand removed)
    {
        if (IsOnInterface(removed))
            base.OnRemove(removed);
    }

    /// <inheritdoc />
    public override void OnAdd(AddedCommand added)
    {
        if (IsOnInterface(added))
            base.OnAdd(added);
    }

    // other sections can also have a VRF, such as a group of RADIUS servers
    private static bool IsOnInterface(PatchCommand command)
    {
        return command.ParentCommand?.StartsWith("interface ", StringComparison.Ordinal) == true;
    }
}
