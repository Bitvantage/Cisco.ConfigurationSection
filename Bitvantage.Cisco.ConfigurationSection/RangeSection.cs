/*
   Bitvantage.Cisco.ConfigurationSection
   Copyright (C) 2025 Michael Crino

   Licensed under the MIT License. See LICENSE.md in the root of the repository for the full license text.
*/

using System.Text.RegularExpressions;

namespace Bitvantage.Cisco;

/// <summary>
///     A command that ends with a list of numbers, such as 'switchport trunk allowed vlan 10,20-30'.
///     A long list can be spread over more than one command, such as 'switchport trunk allowed vlan add 40'.
/// </summary>
public partial class RangeSection : ConfigurationSection
{
    /// <summary>
    ///     The length that a command is split at. Devices do not all split a list at the same length.
    /// </summary>
    private const int MaximumLineLength = 80;

    /// <summary>
    ///     A list with more numbers than this is not recognized, so that a mistyped range does not use all of the memory
    /// </summary>
    private const int MaximumNumberCount = 65536;

    [GeneratedRegex(@"^\d{1,9}(-\d{1,9})?(, ?\d{1,9}(-\d{1,9})?)*$", RegexOptions.ExplicitCapture)]
    private static partial Regex NumberListRegex { get; }

    private readonly string _prefix;
    private readonly string? _continuationKeyword;

    private RangeSection(string line, string prefix, string? continuationKeyword) : base(line)
    {
        _prefix = prefix;
        _continuationKeyword = continuationKeyword;
    }

    /// <summary>
    ///     Recognizes the VLANs that are allowed on a trunk
    /// </summary>
    public static SectionFactory AllowedVlans { get; } = CreateFactory("switchport trunk allowed vlan", "add");

    /// <summary>
    ///     The numbers in the list, in increasing order. This includes the numbers from all of the commands that the list is spread over.
    ///     Commands that take numbers away, such as 'switchport trunk allowed vlan remove 5', are not part of a generated configuration and are ignored.
    /// </summary>
    public IReadOnlyList<int> Numbers => GetListSections()
        .SelectMany(section => ParseNumbers(section.GetNumberList())!)
        .Distinct()
        .Order()
        .ToList();

    /// <summary>
    ///     Creates a factory that recognizes a command that ends with a list of numbers
    /// </summary>
    /// <param name="prefix">The part of the command before the list, such as 'switchport trunk allowed vlan'</param>
    /// <param name="continuationKeyword">The keyword that adds more numbers to the list, such as 'add'. Null if the list is always a single command.</param>
    public static SectionFactory CreateFactory(string prefix, string? continuationKeyword = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        return (_, line) =>
        {
            if (!line.StartsWith($"{prefix} ", StringComparison.Ordinal))
                return null;

            var section = new RangeSection(line, prefix, continuationKeyword);

            // the same command can also have a keyword, such as 'none', in place of a list
            return ParseNumbers(section.GetNumberList()) == null ? null : section;
        };
    }

    /// <summary>
    ///     Replaces all of the numbers in the list. The list is spread over more than one command if it is too long.
    /// </summary>
    /// <exception cref="ArgumentException">There are no numbers. The command that clears the list is different for each command</exception>
    public void Update(IEnumerable<int> numbers)
    {
        var sortedNumbers = numbers.Distinct().Order().ToList();

        if (sortedNumbers.Count == 0)
            throw new ArgumentException("The list cannot be empty", nameof(numbers));

        ArgumentOutOfRangeException.ThrowIfNegative(sortedNumbers[0], nameof(numbers));

        var lines = CreateLines(sortedNumbers);

        if (lines.Count > 1 && !HasSiblings)
            throw new InvalidOperationException("The list needs more than one command, but the section was not added to a parent");

        foreach (var section in GetListSections().Where(section => section != this).ToList())
            section.RemoveSelf();

        UpdateLine(lines[0]);

        ConfigurationSection previousSection = this;
        foreach (var line in lines.Skip(1))
            previousSection = previousSection.AddAfterSelf(new RangeSection(line, _prefix, _continuationKeyword));
    }

    private List<string> CreateLines(List<int> sortedNumbers)
    {
        var lines = new List<string>();
        var line = $"{_prefix} ";
        var isLineEmpty = true;

        for (var startIndex = 0; startIndex < sortedNumbers.Count;)
        {
            var endIndex = startIndex;
            while (endIndex + 1 < sortedNumbers.Count && sortedNumbers[endIndex + 1] == sortedNumbers[endIndex] + 1)
                endIndex++;

            var range = startIndex == endIndex ? $"{sortedNumbers[startIndex]}" : $"{sortedNumbers[startIndex]}-{sortedNumbers[endIndex]}";

            if (!isLineEmpty && _continuationKeyword != null && line.Length + 1 + range.Length > MaximumLineLength)
            {
                lines.Add(line);
                line = $"{_prefix} {_continuationKeyword} ";
                isLineEmpty = true;
            }

            line += isLineEmpty ? range : $",{range}";
            isLineEmpty = false;
            startIndex = endIndex + 1;
        }

        lines.Add(line);

        return lines;
    }

    /// <summary>
    ///     A copy has a parent, but it is not one of its children until it is added
    /// </summary>
    private bool HasSiblings => Parent != null && Parent.IndexOf(this) >= 0;

    /// <summary>
    ///     The sections of all of the commands that the list is spread over
    /// </summary>
    private IEnumerable<RangeSection> GetListSections()
    {
        // without a keyword that continues the list, every command is a list of its own
        if (!HasSiblings || _continuationKeyword == null)
            return [this];

        return Parent!
            .Children()
            .OfType<RangeSection>()
            .Where(section => section._prefix == _prefix);
    }

    private string GetNumberList()
    {
        var numberList = Line![(_prefix.Length + 1)..];

        if (_continuationKeyword != null && numberList.StartsWith($"{_continuationKeyword} ", StringComparison.Ordinal))
            return numberList[(_continuationKeyword.Length + 1)..];

        return numberList;
    }

    /// <returns>The numbers, or null if the text is not a list of numbers</returns>
    private static List<int>? ParseNumbers(string numberList)
    {
        if (!NumberListRegex.IsMatch(numberList))
            return null;

        var numbers = new List<int>();

        foreach (var range in numberList.Split(',', StringSplitOptions.TrimEntries))
        {
            var limits = range.Split('-');
            var firstNumber = int.Parse(limits[0]);
            var lastNumber = int.Parse(limits[^1]);
            var numberCount = lastNumber - firstNumber + 1;

            if (numberCount < 1 || numbers.Count + numberCount > MaximumNumberCount)
                return null;

            numbers.AddRange(Enumerable.Range(firstNumber, numberCount));
        }

        return numbers;
    }
}
