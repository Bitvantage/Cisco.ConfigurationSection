/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     Discovers the syntax of commands from the context sensitive help of a device, by asking what can follow each keyword and value
/// </summary>
/// <remarks>
///     The library does not connect to devices. The function that is passed to the constructor has to type a partial command followed by a question mark,
///     return what the device prints, and then erase the partial command. It must never send a line ending, since that would run the command.
///     Paging has to be turned off, such as with 'terminal length 0'.
/// </remarks>
public partial class CommandSyntaxExplorer
{
    // a keyword or placeholder is indented by two spaces, and followed by its description
    [GeneratedRegex(@"^ {2}(?<token>\S+( \S+)*)( {2,}(?<description>\S.*))?$", RegexOptions.ExplicitCapture)]
    private static partial Regex HelpLineRegex { get; }

    [GeneratedRegex(@"^<(?<minimum>\d+)-\d+>$", RegexOptions.ExplicitCapture)]
    private static partial Regex NumberRegex { get; }

    private const string EndOfCommandToken = "<cr>";

    private readonly Func<string, CancellationToken, Task<string>> _getHelp;

    /// <summary>
    ///     The most keywords and values to explore after the first command. Some commands, such as access list entries, have a very large number of combinations.
    /// </summary>
    public int MaximumDepth { get; init; } = 5;

    /// <summary>
    ///     The most times to ask the device for help
    /// </summary>
    public int MaximumRequests { get; init; } = 1000;

    /// <summary>
    ///     Gets a value to use in place of a placeholder, so that what follows it can be explored.
    ///     It is called with the partial command and the placeholder. Null means that the rest of the command is not explored.
    ///     The default is <see cref="GetDefaultSample" />.
    /// </summary>
    public Func<string, CommandSyntax, string?> GetSample { get; init; } = GetDefaultSample;

    /// <param name="getHelp">Gets the help for a partial command. An empty command gets the list of all commands.</param>
    public CommandSyntaxExplorer(Func<string, CancellationToken, Task<string>> getHelp)
    {
        ArgumentNullException.ThrowIfNull(getHelp);

        _getHelp = getHelp;
    }

    /// <summary>
    ///     Explores everything that can follow a command
    /// </summary>
    /// <param name="command">The start of the command, such as 'switchport'. An empty command explores everything that can be entered in the current mode of the device.</param>
    /// <param name="cancellationToken">Stops the exploration</param>
    public async Task<CommandSyntax> ExploreAsync(string command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var rootSyntax = new CommandSyntax(command.Trim(), string.Empty);
        var requestCount = 0;

        // the shortest commands are explored first, so that the limit on requests does not cut off whole keywords
        var syntaxToExplore = new Queue<(CommandSyntax Syntax, string Command, int Depth)>();
        syntaxToExplore.Enqueue((rootSyntax, rootSyntax.Token, 0));

        while (syntaxToExplore.TryDequeue(out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (current.Depth >= MaximumDepth || requestCount >= MaximumRequests)
            {
                current.Syntax.IsTruncated = true;
                continue;
            }

            requestCount++;

            // the space before the question mark asks for what follows the last keyword, and not for how the keyword can end
            var help = await _getHelp(current.Command.Length == 0 ? string.Empty : $"{current.Command} ", cancellationToken);
            var options = ParseHelp(help);

            current.Syntax.IsComplete = options.Exists(IsEndOfCommand);
            current.Syntax.Children = options.FindAll(option => !IsEndOfCommand(option));

            // the device prints an error instead of any help when it does not accept the sample of a value
            current.Syntax.IsTruncated = options.Count == 0;

            foreach (var option in current.Syntax.Children)
            {
                var sample = GetSample(current.Command, option);

                if (sample == null)
                    option.IsTruncated = true;
                else
                    syntaxToExplore.Enqueue((option, $"{current.Command} {sample}".TrimStart(), current.Depth + 1));
            }
        }

        return rootSyntax;
    }

    /// <summary>
    ///     Gets a value for the placeholders that are common to most commands. A keyword is its own value.
    ///     The addresses are from the ranges that are reserved for documentation.
    /// </summary>
    public static string? GetDefaultSample(string command, CommandSyntax syntax)
    {
        var token = syntax.Token;

        if (NumberRegex.Match(token) is { Success: true } numberMatch)
            return numberMatch.Groups["minimum"].Value;

        if (token.Contains("A.B.C.D/", StringComparison.Ordinal))
            return "192.0.2.0/24";

        if (token.Contains("A.B.C.D", StringComparison.Ordinal))
        {
            if (syntax.Description.Contains("wildcard", StringComparison.OrdinalIgnoreCase) || syntax.Description.Contains("wild card", StringComparison.OrdinalIgnoreCase))
                return "0.0.0.255";

            return syntax.Description.Contains("mask", StringComparison.OrdinalIgnoreCase) ? "255.255.255.0" : "192.0.2.1";
        }

        if (token.Contains("X:X:X:X::X/", StringComparison.Ordinal))
            return "2001:db8::/64";

        if (token.Contains("X:X:X:X::X", StringComparison.Ordinal))
            return "2001:db8::1";

        return token switch
        {
            "WORD" => "test",
            "H.H.H" => "0000.5e00.5301",
            "hh:mm:ss" => "00:00:00",
            // this is the rest of the command, so nothing can follow it
            "LINE" => null,
            // a placeholder that is not known
            _ when token.Contains('<') || token.Contains(' ') => null,
            _ => token
        };
    }

    /// <summary>
    ///     Determines if the command can end here, which NX-OS writes in upper case
    /// </summary>
    private static bool IsEndOfCommand(CommandSyntax syntax)
    {
        return syntax.Token.Equals(EndOfCommandToken, StringComparison.OrdinalIgnoreCase);
    }

    private static List<CommandSyntax> ParseHelp(string help)
    {
        var options = new List<CommandSyntax>();

        foreach (var line in help.Split('\n').Select(line => line.TrimEnd()))
        {
            var helpLineMatch = HelpLineRegex.Match(line);

            if (helpLineMatch.Success)
                options.Add(new CommandSyntax(helpLineMatch.Groups["token"].Value, helpLineMatch.Groups["description"].Value));
            // a long description continues on the next line, where it is indented more than a keyword
            else if (options.Count > 0 && line.StartsWith("   ", StringComparison.Ordinal))
                options[^1] = options[^1] with { Description = $"{options[^1].Description} {line.Trim()}".TrimStart() };
        }

        return options;
    }
}
