/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     Repairs a configuration that a device generated incorrectly, such as a command that is written at the wrong indent level.
///     It is added to <see cref="ConfigurationOptions.Fixups" />, and is used while a configuration is parsed.
/// </summary>
/// <remarks>
///     A fixup should only change what is wrong, since the device might generate the configuration correctly after it is upgraded.
///     Every change is recorded in <see cref="ConfigurationSection.AppliedFixups" />.
/// </remarks>
public abstract class ConfigurationFixup
{
    /// <summary>
    ///     The name that identifies the fixup in <see cref="AppliedFixup" />. The default is the name of the class.
    /// </summary>
    public virtual string Name => GetType().Name;

    /// <summary>
    ///     Called for each line before it is added to the configuration. Use it when the indent level of a line is wrong, since that also decides which section the lines after it belong to.
    /// </summary>
    /// <remarks>
    ///     It is called for comments, but not for blank lines, the text of banners and macros, the lines below a line that was removed with its children, or anything after the end command
    /// </remarks>
    /// <param name="line">The line, what was parsed before it, and the text that is not parsed yet</param>
    public virtual void OnLine(LineContext line)
    {
    }

    /// <summary>
    ///     Called once, after the whole configuration is parsed. Use it for changes that need to see all of the configuration.
    /// </summary>
    /// <param name="configuration">The root of the configuration, which can be changed like any other configuration</param>
    public virtual void OnParsed(ConfigurationSection configuration)
    {
    }
}
