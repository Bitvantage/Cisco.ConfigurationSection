# Bitvantage.Cisco.ConfigurationSection
Facilitate parsing configuration files from Cisco routers and switches into a document object model (DOM) enabling network administrators and developers to easily read, query, and modify the structured data from Cisco device configurations.
## Installing via NuGet Package Manager
```
PM> NuGet\Install-Package Bitvantage.Cisco.ConfigurationSection
```

## Quick Start
The Parse() method reads the text of a configuration, such as the output of show running-config.
```csharp
var configuration = """
        !
        ! Last configuration change at 01:15:54 UTC Thu Jun 13 2024 by admin
        !
        version 15.2
        service timestamps debug datetime msec
        service timestamps log datetime msec
        service password-encryption
        service compress-config
        !
        interface GigabitEthernet0/1
         description Uplink to Core Switch
         ip address 192.168.1.1 255.255.255.0
        !
        interface GigabitEthernet0/2
         description Spare
         no ip address
         shutdown
        !
        """;

var configurationSection = ConfigurationSection.Parse(configuration);
```

### Checking if a Command Exists
The Contains() method checks for a command by its path. The following example checks if password encryption is enabled, and if an interface is shut down.
```csharp
var isPasswordEncrypted = configurationSection.Contains("service password-encryption"); // true
var isShutdown = configurationSection.Contains("interface GigabitEthernet0/2", "shutdown"); // true
```

The Search() method finds nodes by regular expression, so the same check can be made for every interface.
```csharp
foreach (var interfaceSection in configurationSection.Search("^interface "))
{
    var state = interfaceSection.Contains("shutdown") ? "shut down" : "not shut down";

    Console.WriteLine($"{interfaceSection.Command} is {state}");
}
```
```
interface GigabitEthernet0/1 is not shut down
interface GigabitEthernet0/2 is shut down
```

A device can leave out a command that is set to its default. On a platform where interfaces are shut down by default, look for the no shutdown command instead.

### Reading a Value
The TryGet() method gets a node if it exists, and the Match() method reads the values in a command with the groups of a regular expression.
```csharp
if (configurationSection.TryGet("interface GigabitEthernet0/1", out var uplink))
{
    var descriptionMatch = uplink.Match("^description (?<description>.+)$").FirstOrDefault();
    var addressMatch = uplink.Match(@"^ip address (?<address>\S+) (?<mask>\S+)$").FirstOrDefault();

    // these are null if the interface does not have the command
    var description = descriptionMatch?.Match?.Groups["description"].Value; // Uplink to Core Switch
    var address = addressMatch?.Match?.Groups["address"].Value; // 192.168.1.1
}
```

### Changing the Configuration
Nodes can be added and removed, and the ToString() method writes the updated configuration.
```csharp
configurationSection
    .Add("class-map type control subscriber match-all DOT1X")
    .Add("match method dot1x");

configurationSection.Remove("service compress-config");

var updatedConfiguration = configurationSection.ToString();
```

## Working with Nodes
Each configuration command is represented by a node in a tree with sub-commands represented as child nodes. For example:
```
configuration
├── interface GigabitEthernet0/1
│   ├── description Uplink to Core Switch
│   ├── ip address 192.168.1.1 255.255.255.0
│   ├── speed 1000
│   └── duplex full
├── interface GigabitEthernet0/2
│   ├── description Connection to Server
│   ├── ip address 192.168.1.2 255.255.255.0
│   ├── speed 1000
│   └── duplex full
├── vlan10
│   └── name Sales
├── vlan20
│   └── name Engineering
└── ip route 100.0.0.0 255.255.255.0 gigabitEthernet 0/1
```

### Programmatically Building a Configuration
A ConfigurationSection section, more or less, acts as a list that contains children, when you add a child node to a node, the added node is returned.
```csharp
var configuration = new ConfigurationSection();

configuration
    .Add("interface GigabitEthernet0/1")
    .Add("ip address 192.168.1.1 255.255.255.0").Parent!
    .Add("speed 1000").Parent!
    .Add("duplex full");

configuration
    .Add("interface GigabitEthernet0/2")
    .Add("ip address 192.168.1.2 255.255.255.0").Parent!
    .Add("speed 1000").Parent!
    .Add("duplex full");
```

The TryAdd() method only adds a command that is not there yet. It returns false and leaves the configuration alone when the command already exists.
```csharp
var isAdded = configuration.TryAdd("ip routing");
```

A command cannot start with whitespace, since the parent of the node decides how the command is indented. Only commands with text, such as banners and macros, can have more than one line. The text after the first line can start with whitespace, and has to end with the closing delimiter.
```csharp
configuration.Add("""
    banner motd ^
       Authorized access only
    ^
    """);
```

A device displays the delimiter of every banner as ^C, no matter which character was typed. When that output is pasted back, the device uses the ^ character as the delimiter and adds the letter C to the text. The ToString() method replaces ^C with a delimiter that can be typed. This is ^ unless the text contains that character or starts with the letter C. It also removes a first line that only has the letter C, which is left from pasting the banner before.

### Copying a Node to Another Configuration
A node is copied when it is added to another node, and the new copy is returned. The Add() method adds the copy to the node that it is called on. The AddWithAncestors() method adds the copy to the same place that the original has in its own configuration, and creates the parents that are missing.
```csharp
var source = ConfigurationSection.Parse("""
    router bgp 65000
     bgp log-neighbor-changes
     address-family ipv4
      network 10.0.0.0
    """);

var destination = new ConfigurationSection();

// adds router bgp 65000, address-family ipv4, and network 10.0.0.0
destination.AddWithAncestors(source["router bgp 65000"]["address-family ipv4"]["network 10.0.0.0"]);
```

### Removing a Node
The parent is returned when a node is removed.
```csharp
configuration["interface GigabitEthernet0/1"]
    .Remove("speed 1000")
    .Remove("duplex full")
    .Add("shutdown");
```

### Changing the Indentation
All of the children of a node have the same indentation, which is a property of the parent. A value of zero indents the children by one space. A node that does not have any children yet uses the same indentation as the rest of the configuration.
```csharp
configuration["interface GigabitEthernet0/1"].AdditionalChildIndention = 1;
```

### Updating a Node
The command of an ordinary node does not change after the node is created. The Replace() method replaces the node with a new one.
```csharp
var configuration = ConfigurationSection.Parse("""
    interface GigabitEthernet0/1
     ip address 192.168.1.1 255.255.255.0
     speed 1000
     duplex full
    !
    interface GigabitEthernet0/2
     ip address 192.168.1.2 255.255.255.0
     speed 1000
     duplex full
    !
    """);

configuration["interface GigabitEthernet0/2"]["ip address 192.168.1.2 255.255.255.0"].Replace("ip address 192.168.100.2 255.255.255.0");
```

The children of the replaced node are removed unless keepChildren is set. For example to rename an interface and keep its configuration:
```csharp
configuration["interface GigabitEthernet0/2"].Replace("interface GigabitEthernet0/3", keepChildren: true);
```

## Adding a Node
```csharp
var configuration = ConfigurationSection.Parse("""
    interface GigabitEthernet0/1
        ip address 192.168.1.1 255.255.255.0
        speed 1000
        duplex full
    !
    interface GigabitEthernet0/2
        ip address 192.168.1.2 255.255.255.0
        speed 1000
        duplex full
    !
    """);

foreach (var configurationSection in configuration.Search("^interface GigabitEthernet")) 
    configurationSection.AddFirst("description Ethernet port");
```

### Getting a Child Node By Exact Name
```csharp
// gets the first matching child node; throws an exception if the node does not exist
var childNode1 = configurationSection["spanning-tree mode rapid-pvst"];

// tries to get the first matching child node
var success = configurationSection.TryGet("spanning-tree mode rapid-pvst", out var childNode2);
```

### Finding Child Nodes by Exact Name
To find nodes by exact match use the Find() method. Multiple names can be specified, which correspond to the node path.

```csharp
var matchingNodes = configurationSection.Find("interface GigabitEthernet1/0","ip address 10.255.0.4 255.255.255.254");
```

### Searching Child Nodes by Regular Expression
To search for nodes by a regular expression use the Search() method. Multiple regular expressions can be specified, which correspond to the path of the node.

For example to find GigabitEthernet interfaces that have an IPv4 address set:
```csharp
var matchingNodes = configurationSection.Search(@"^interface GigabitEthernet\d+/\d+", @"^ip address \d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3} \d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}$");
```

### Matching Child Nodes by Regular Expression
To find nodes by regular expression and retain the matched groups for future use, use the Match() method. Multiple regular expressions can be specified, which correspond to the path of the node.
```csharp
var sectionMatches = configurationSection.Match(@"^interface (?<interface>GigabitEthernet\d+/\d+)$", @"^ip address (?<address>\d+\.\d+\.\d+\.\d+) (?<mask>\d+\.\d+\.\d+\.\d+)$");

var interfaces = sectionMatches
    .Select(item => new
    {
        Interface = item.Path[0].Match.Groups["interface"].Value,
        Address = IPAddress.Parse(item.Match!.Groups["address"].Value),
        Mask = IPAddress.Parse(item.Match!.Groups["mask"].Value)
    }).ToList();
```

## Comparing Configurations
The static Compare() method compares two configurations. The order of the commands only matters when a device evaluates them in order, such as the entries of an access list. Comments and the delimiters of banners are ignored.
```csharp
var current = ConfigurationSection.Parse("""
    interface GigabitEthernet0/1
     description Spare
     ip address 192.168.1.1 255.255.255.0
     shutdown
    """);

var intended = ConfigurationSection.Parse("""
    interface GigabitEthernet0/1
     description Uplink to Core Switch
     ip address 192.168.1.1 255.255.255.0
    """);

var comparison = ConfigurationSection.Compare(current, intended);

Console.WriteLine(comparison.Differences());
```
```
  interface GigabitEthernet0/1
<  description Spare
<  shutdown
>  description Uplink to Core Switch
```

### Generating a Patch
The Patch() method generates the commands that change the first configuration to the second one. A command is removed before the command that replaces it is added. The Section property has the commands without the markers.
```csharp
var commands = comparison.Patch().Section.ToString();
```
```
interface GigabitEthernet0/1
 no shutdown
 no description Spare
interface GigabitEthernet0/1
 description Uplink to Core Switch
```

The new banners in a patch never use ^C as the delimiter, so the patch can be pasted to a device.

Removing a command can also remove other commands on the device. For example, no neighbor 10.0.0.1 remote-as 65001 removes every command of that neighbor. A patch fixup adds the lost commands again, and the built-in fixups cover the most common cases. The configure replace command of IOS solves this problem by making more than one pass. Read the configuration from the device after a patch is applied, and compare it again until the patch is empty.

A device asks a question before it removes some of the commands. Examples are no username, no crypto pki trustpoint, and the removal of a certificate. The device reads the next line of a pasted patch as the answer. Send the patch one line at a time and answer the questions, or copy the patch from a file to the running configuration. The device still asks some of the questions while it copies a file, but does not read the next line of the patch as the answer. The file prompt quiet command does not turn off these questions.

Some changes also need time. A device removes the route distinguisher of a VRF in the background, which can take more than a minute. The device does not accept the new one until then, so wait before the next pass.

Always review a patch before applying it. The device does not have the removed commands until the patch adds them again, and an access list is incomplete during that time.

### Changing How a Patch Handles a Command
Some commands do not work like most others when they are removed or added. A patch fixup is a class that handles one of these cases. The following fixups are built in.

| Fixup | Description |
| --- | --- |
| CertificateFixup | Removes a certificate, a public key, or an HTTP request and adds it again when its text changes |
| SectionEndFixup | Does not remove commands such as exit-address-family, since they cannot be negated |
| IpAddressFixup | Removes the secondary addresses of an interface before the primary address, and does not remove no ip address |
| BannerFixup | Removes a banner without its text, and adds a banner with a delimiter that can be typed |
| UsernameFixup | Changes a password without removing the user when possible, and adds a user that has to be removed again right away |
| PasswordFixup | Changes other passwords and keys without removing the old one, such as the key of a TACACS server |
| NumberedAccessListFixup | Adds every entry of a numbered access list again after an entry is removed |
| AllowedVlanFixup | Replaces the whole VLAN list of a trunk, since a device allows every VLAN when a part of the list is removed |
| BgpNeighborFixup | Adds the commands of a BGP neighbor or the members of a peer group again after a remote-as or peer-group command is removed |
| VrfForwardingFixup | Adds the addresses and other layer 3 commands of an interface again after its VRF changes |
| IpSlaFixup | Removes an IP SLA operation and adds it again with its schedule, since a scheduled operation cannot be changed |
| ShutdownFixup | Does not send no shutdown when the patch also removes the interface or the BGP neighbor |
| AddressFamilyExitFixup | Leaves an address family before the next command of the router |

The Fixups option of the Patch() method replaces the list. The following example leaves out one of the built-in fixups and adds a custom one.
```csharp
var patch = comparison.Patch(new PatchOptions
{
    Fixups =
    [
        .. PatchFixups.BuiltIn.Where(fixup => fixup is not VrfForwardingFixup),
        new LoggingConsoleFixup()
    ]
});
```

The fixups are used in order, and each fixup sees the changes of the ones before it. A custom fixup at the end of the list can change what a built-in fixup did.

### Adding Lost Commands Again
The DependentLinesFixup class handles a command that takes other commands with it, and only needs two regular expressions. The first one matches the command, and the second one matches the commands that depend on it. A name in braces stands for the text of the group with that name in the first expression.
```csharp
new DependentLinesFixup(@"^neighbor (?<neighbor>\S+) remote-as ", "^neighbor {neighbor} ")
```

This example is a simplified version of the built-in BgpNeighborFixup.

The dependent commands can be in the same node as the command, or in the nodes below it such as an address family. Set the IncludeAdded property to true when the device also removes the commands after the first command is added.

### Writing a Patch Fixup
A patch fixup inherits from PatchFixup and overrides one or more of its methods.

| Method | Description |
| --- | --- |
| OnRemove() | Called for each command that the patch removes |
| OnAdd() | Called for each command that the patch adds, including the commands that are added again |
| OnPatched() | Called once with the whole patch, which can be changed like any other configuration |

The following fixup changes the command that restores the default level of the console log.
```csharp
public class LoggingConsoleFixup : PatchFixup
{
    public override void OnRemove(RemovedCommand removed)
    {
        if (removed.Command.StartsWith("logging console "))
            removed.Replace("logging console debugging");
    }
}
```

The RemovedCommand and AddedCommand classes have the following properties and methods.

| Member | Description |
| --- | --- |
| Command | The command, the way that it is in the configuration |
| ParentCommand | The command of the node that the command belongs to, or null at the top level |
| Section | The node of the command, which gives access to the rest of both configurations |
| Merged | Both configurations, with the configurations that each node came from |
| PatchLine | The line that is written to the patch, or null when nothing is written |
| Replace() | Changes the line that is written to the patch |
| Skip() | Writes nothing to the patch for the command |
| Restore() | Adds another node again, because the device loses it |
| Recreate() | Removes another node and adds it again, because the device cannot change it |

An IP SLA operation cannot be changed after it is scheduled. The following fixup removes the whole operation and adds it again when one of its commands changes. It is a simplified version of the built-in IpSlaFixup, which also adds the schedule again.
```csharp
public class ScheduledOperationFixup : PatchFixup
{
    public override void OnRemove(RemovedCommand removed)
    {
        if (!IsPartOfOperation(removed))
            return;

        removed.Skip();
        removed.Recreate(removed.Section.Parent!);
    }

    public override void OnAdd(AddedCommand added)
    {
        if (IsPartOfOperation(added))
            added.Recreate(added.Section.Parent!);
    }

    private static bool IsPartOfOperation(PatchCommand command)
    {
        return command.ParentCommand?.StartsWith("ip sla ") == true;
    }
}
```

The patch then has the following commands.
```
no ip sla 1
ip sla 1
 icmp-echo 10.0.0.1
 frequency 20
```

### Checking What Was Changed in a Patch
Every change that a fixup makes is recorded in the AppliedFixups property of the patch.
```csharp
foreach (var appliedFixup in patch.AppliedFixups)
    Console.WriteLine(appliedFixup);
```
```
BgpNeighborFixup: \router bgp 65000\neighbor 10.0.0.1 description Core added again because of \router bgp 65000\neighbor 10.0.0.1 remote-as 65001
BgpNeighborFixup: \router bgp 65000\address-family ipv4\neighbor 10.0.0.1 activate added again because of \router bgp 65000\neighbor 10.0.0.1 remote-as 65001
```

## Parsing Options
Comments are part of the configuration by default. A comment never has children, so the commands after a comment belong to the same node as the commands before it. The RemoveComments option leaves out the lines that start with ! or #, and does not change the text of banners.
```csharp
var configuration = ConfigurationSection.Parse(text, new ConfigurationOptions { RemoveComments = true });
```

### Working with Ranges, Passwords, and Interfaces
A section factory creates a specialized node for the commands that it recognizes. The library has factories for lists of numbers, passwords, and interfaces. All other commands are ordinary nodes.
```csharp
var options = new ConfigurationOptions
{
    SectionFactories = [InterfaceSection.TryCreate, PasswordSection.TryCreate, RangeSection.AllowedVlans]
};

var configuration = ConfigurationSection.Parse("""
    enable secret 9 $9$abc
    interface GigabitEthernet0/1
     switchport trunk allowed vlan 10,20-22
     switchport trunk allowed vlan add 30
     shutdown
    """, options);

foreach (var interfaceSection in configuration.OfType<InterfaceSection>())
{
    interfaceSection.Description = $"Uplink {interfaceSection.Name}";
    interfaceSection.IsShutdown = false;
}

// the numbers include the VLANs from every command that the list is spread over
var allowedVlans = configuration.Descendants().OfType<RangeSection>().First();
allowedVlans.Update(allowedVlans.Numbers.Append(40));
```

The section factories are also used for the nodes that are added later, and the constructor of ConfigurationSection accepts the same options for a configuration that is built from scratch.

RangeSection.CreateFactory() creates a factory for other commands that end with a list of numbers. A factory for a new type of node is a function that returns an instance of a class that inherits from ConfigurationSection, or null when it does not recognize the command.

## Repairing Mangled Configurations
Some software versions generate a configuration with a command at the wrong indent level. The device still accepts the command the normal way, but the parser uses the indentation to find the parent of each command. A fixup is a class that corrects these mistakes while the configuration is parsed. The ToString() method writes the corrected configuration.

### Writing a Fixup
A fixup inherits from ConfigurationFixup and overrides the OnLine() method, which is called for each line before the line is added to the tree. In the following configuration, the device wrote the neighbor command one level too shallow.
```
version 16.9
router bgp 65000
 neighbor 10.0.0.1 remote-as 65001
 address-family ipv4
  neighbor 10.0.0.1 activate
 exit-address-family
 address-family vpnv4
 neighbor 10.0.0.1 activate
 exit-address-family
```

This fixup moves the command to the address family that it belongs to. The conditions limit the fixup to the version and the address family that have the problem.
```csharp
public class MisplacedActivateFixup : ConfigurationFixup
{
    public override void OnLine(LineContext line)
    {
        if (!line.Command.StartsWith("neighbor ") || !line.Command.EndsWith(" activate"))
            return;

        if (line.Root.Contains("version 16.9") && line.FindOpen("address-family vpnv4") is { } addressFamily)
            line.MoveUnder(addressFamily);
    }
}
```

Fixups are part of the parsing options. They are used in order, and each fixup sees the changes of the ones before it.
```csharp
var options = new ConfigurationOptions { Fixups = [new MisplacedActivateFixup()] };
var configuration = ConfigurationSection.Parse(text, options);
```

### Deciding if a Line Is Wrong
The same command can be valid at more than one level, so a fixup can look at everything before and after the line. The LineContext class has the following properties and methods.

| Member | Description |
| --- | --- |
| Command | The command, with the changes that were already made to it |
| Source | The line as the device wrote it, with its line number and indentation |
| Parent | The node that the line is going to be added to |
| PreviousSection | The node that was added before the line |
| OpenSections | The nodes that the line can belong to, which are the previous node and its ancestors |
| FindOpen() | Finds one of the open nodes by its command |
| Root | The root of the tree, with everything that was parsed before the line |
| NextLine | The next line that is not blank |
| UnparsedLines | All of the lines after this one that are not blank |
| Lines and Index | Every line of the text, and the position of this line |

The following fixup needs the next line to recognize the problem. A switchport command at the top level belongs to the interface before it when the next line is indented.
```csharp
public class MisplacedSwitchportFixup : ConfigurationFixup
{
    public override void OnLine(LineContext line)
    {
        if (line.Command != "switchport" || line.NextLine?.IndentionLevel is null or 0)
            return;

        if (line.PreviousSection?.BaseCommand is { } section && section.Command.StartsWith("interface "))
            line.MoveUnder(section);
    }
}
```

### Changing a Line
The LineContext class has a method for each type of change.

| Method | Description |
| --- | --- |
| MoveUnder() | Moves the line to the root or to one of the open nodes |
| Replace() | Changes the command |
| Remove() | Leaves the line out of the configuration |
| InsertBefore() | Adds a command that the device left out, and returns the new node |

The MoveUnder() method only moves a single line by default. The lines below it keep their own indentation, and are added to the tree as if the device had written the moved line at the correct level. The number of spaces for each level comes from the rest of the configuration. Set withChildren to true when the lines below it are also at the wrong level.
```csharp
line.MoveUnder(policyMap, withChildren: true);
```

The Remove() method also only removes a single line by default. The lines below it stay in the configuration, and can become the children of the node before it. Set withChildren to true to remove those lines too.

A line can only move to a node that is still open, since any other move changes the order of the configuration. The OnParsed() method can make those changes.

### Changing the Whole Configuration
The OnParsed() method is called once after all of the lines are parsed. The tree can be changed with the same methods as any other configuration.
```csharp
public class DuplicateLoggingFixup : ConfigurationFixup
{
    public override void OnParsed(ConfigurationSection configuration)
    {
        foreach (var duplicate in configuration.Find("logging buffered 4096").Skip(1))
            duplicate.RemoveSelf();
    }
}
```

The OnLine() method is the better choice for a line at the wrong indent level. By the time that OnParsed() is called, the lines after the misplaced line can also have the wrong parent.

### Checking What Was Changed
Every change is recorded in the AppliedFixups property of the root. The parser records the changes, so a fixup does not need any code for it.
```csharp
foreach (var appliedFixup in configuration.AppliedFixups)
    Console.WriteLine(appliedFixup);
```
```
MisplacedActivateFixup: line 8 'neighbor 10.0.0.1 activate' moved under \router bgp 65000\address-family vpnv4
```

The list is empty when the device generated the configuration correctly. A fixup that no longer appears in the list for any device can be removed.

## Discovering Command Syntax
The CommandSyntaxExplorer class discovers the syntax of commands from the context sensitive help of a device. The library does not connect to devices, so it needs a function that types a partial command followed by a question mark, returns the output, and then erases the partial command. The function must never send a line ending, since that would run the command.
```csharp
var explorer = new CommandSyntaxExplorer((command, cancellationToken) => GetHelpFromDevice(command, cancellationToken));
var syntax = await explorer.ExploreAsync("switchport access");

// switchport access vlan <1-4094>
foreach (var command in syntax.GetCommands())
    Console.WriteLine(command);
```

The number of requests and the depth are limited, since some commands have a very large number of combinations. A command that was not explored to its end is followed by three dots.
