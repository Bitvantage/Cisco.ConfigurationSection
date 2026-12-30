/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     The configuration of an interface. The properties read and change the commands of the interface.
/// </summary>
public class InterfaceSection : ConfigurationSection
{
    private const string InterfacePrefix = "interface ";
    private const string DescriptionPrefix = "description ";

    private InterfaceSection(string line) : base(line)
    {
    }

    /// <summary>
    ///     The name of the interface, such as GigabitEthernet0/1
    /// </summary>
    public string Name => Command[InterfacePrefix.Length..];

    /// <summary>
    ///     The description of the interface, or null if there is not one. Setting it to null removes the description.
    /// </summary>
    public string? Description
    {
        get => FindDescription()?.Command[DescriptionPrefix.Length..];
        set
        {
            var descriptionSection = FindDescription();

            if (value == null)
            {
                descriptionSection?.RemoveSelf();
                return;
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(value);

            // a line break would add another command to the configuration
            if (value.AsSpan().ContainsAny('\r', '\n'))
                throw new ArgumentException("A description cannot have more than one line", nameof(value));

            descriptionSection ??= TryGet("no description", out var emptyDescriptionSection) ? emptyDescriptionSection : null;

            if (descriptionSection == null)
                AddFirst($"{DescriptionPrefix}{value}");
            else
                descriptionSection.Replace($"{DescriptionPrefix}{value}");
        }
    }

    /// <summary>
    ///     True if the interface is shut down, and false if it is not.
    ///     Null if the configuration has neither command, since the default is different for each platform and type of interface.
    /// </summary>
    public bool? IsShutdown
    {
        get => TryGet("shutdown", out _) ? true : TryGet("no shutdown", out _) ? false : null;
        set
        {
            if (value == IsShutdown)
                return;

            TryRemove("shutdown");
            TryRemove("no shutdown");

            if (value != null)
                Add(value.Value ? "shutdown" : "no shutdown");
        }
    }

    /// <summary>
    ///     Recognizes the configuration of an interface. It is a <see cref="SectionFactory" />.
    /// </summary>
    public static ConfigurationSection? TryCreate(ConfigurationSection parent, string line)
    {
        return parent.IsRoot && line.StartsWith(InterfacePrefix, StringComparison.Ordinal) ? new InterfaceSection(line) : null;
    }

    private ConfigurationSection? FindDescription()
    {
        return Children().FirstOrDefault(section => section.Command.StartsWith(DescriptionPrefix, StringComparison.Ordinal));
    }
}
