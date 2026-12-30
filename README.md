# Bitvantage.Cisco.ConfigurationSection
Facilitate parsing configuration files from Cisco routers and switches into a document object model (DOM) enabling network administrators and developers to easily read, query, and modify the structured data from Cisco device configurations.
## Installing via NuGet Package Manager
```
PM> NuGet\Install-Package Bitvantage.Cisco.ConfigurationSection
```

## Quick Start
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
        """;

var configurationSection = ConfigurationSection.Parse(configuration);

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
All of the children of a node have the same indentation, which is a property of the parent. A value of zero indents the children by one space, which is the default for a new node.
```csharp
configuration["interface GigabitEthernet0/1"].AdditionalChildIndention = 1;
```

### Updating a Node
Nodes are immutable; however an existing node can be replaced by another node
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

## Parsing Options
Comments are part of the configuration by default. The RemoveComments option leaves out the lines that start with ! or #, and does not change the text of banners.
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

RangeSection.CreateFactory() creates a factory for other commands that end with a list of numbers. A factory for a new type of node is a function that returns an instance of a class that inherits from ConfigurationSection, or null when it does not recognize the command.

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
