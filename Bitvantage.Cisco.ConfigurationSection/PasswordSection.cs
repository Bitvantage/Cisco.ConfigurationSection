/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     A command that ends with a password, such as 'enable secret 9 $9$...' or 'username admin password 7 ...'
/// </summary>
public partial class PasswordSection : ConfigurationSection
{
    // a command with anything unknown after the password is not recognized, since it would be lost when the password is updated
    private const string PasswordPattern = @"( (?<type>\d{1,2}))? (?<password>\S+)(?<suffix> +role \S+)?$";

    [GeneratedRegex(@"^(?<prefix>enable (password|secret)( level \d+)?|username \S+( privilege \d+)? (password|secret)|(tacacs-server|radius-server)( host \S+)? key)" + PasswordPattern, RegexOptions.ExplicitCapture)]
    private static partial Regex TopLevelPasswordRegex { get; }

    [GeneratedRegex(@"^(?<prefix>neighbor \S+ password|password|key-string|key)" + PasswordPattern, RegexOptions.ExplicitCapture)]
    private static partial Regex ChildPasswordRegex { get; }

    private readonly bool _isTopLevel;

    private PasswordSection(string line, bool isTopLevel) : base(line)
    {
        _isTopLevel = isTopLevel;
    }

    /// <summary>
    ///     How the password is encrypted, such as 7 or 9. Null if the command does not have a type.
    /// </summary>
    public int? EncryptionType => PasswordMatch.Groups["type"] is { Success: true } type ? int.Parse(type.Value) : null;

    /// <summary>
    ///     The password as it is written in the configuration, which is encrypted for most types
    /// </summary>
    public string Password => PasswordMatch.Groups["password"].Value;

    private Match PasswordMatch => GetRegex(_isTopLevel).Match(Line!);

    /// <summary>
    ///     Recognizes the commands that end with a password. It is a <see cref="SectionFactory" />.
    /// </summary>
    public static ConfigurationSection? TryCreate(ConfigurationSection parent, string line)
    {
        // the number after a key command in a key chain identifies the key
        if (parent.Command.StartsWith("key chain ", StringComparison.Ordinal))
            return null;

        return GetRegex(parent.IsRoot).IsMatch(line) ? new PasswordSection(line, parent.IsRoot) : null;
    }

    /// <summary>
    ///     Some commands have a different meaning at the top level, such as 'key chain test' and 'password encryption aes'
    /// </summary>
    private static Regex GetRegex(bool isTopLevel)
    {
        return isTopLevel ? TopLevelPasswordRegex : ChildPasswordRegex;
    }

    /// <summary>
    ///     Replaces the password. The password is written the way it is given, and is not encrypted.
    /// </summary>
    /// <param name="password">The password, which has to be encrypted already if the type is an encrypted one</param>
    /// <param name="encryptionType">How the password is encrypted, or null to leave out the type</param>
    public void Update(string password, int? encryptionType = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        // a line break would add another command to the configuration, and anything after a space would not be part of the password
        if (password.Any(char.IsWhiteSpace))
            throw new ArgumentException("A password cannot have whitespace", nameof(password));

        var prefix = PasswordMatch.Groups["prefix"].Value;
        var suffix = PasswordMatch.Groups["suffix"].Value;
        var type = encryptionType == null ? "" : $" {encryptionType}";

        UpdateLine($"{prefix}{type} {password}{suffix}");
    }
}
