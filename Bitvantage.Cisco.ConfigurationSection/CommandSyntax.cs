/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

namespace Bitvantage.Cisco;

/// <summary>
///     A keyword or a value of a command, and everything that can follow it
/// </summary>
/// <param name="Token">The keyword, such as 'shutdown', or the placeholder of a value, such as 'WORD' or '&lt;1-4094&gt;'</param>
/// <param name="Description">The help text from the device</param>
public record CommandSyntax(string Token, string Description)
{
    /// <summary>
    ///     The keywords and values that can follow this one
    /// </summary>
    public IReadOnlyList<CommandSyntax> Children { get; internal set; } = [];

    /// <summary>
    ///     True if the command can end here
    /// </summary>
    public bool IsComplete { get; internal set; }

    /// <summary>
    ///     True if there can be more syntax that was not explored, since a limit was reached, there is no sample for the value, or the device did not accept the sample
    /// </summary>
    public bool IsTruncated { get; internal set; }

    /// <summary>
    ///     Lists every command that was found, such as 'vlan &lt;1-4094&gt;'. A command that was not explored to its end is followed by '...'
    /// </summary>
    public IEnumerable<string> GetCommands()
    {
        if (IsComplete)
            yield return Token;

        if (IsTruncated)
            yield return $"{Token} ...".TrimStart();

        foreach (var child in Children)
            foreach (var command in child.GetCommands())
                yield return $"{Token} {command}".TrimStart();
    }
}
