using System.Text.RegularExpressions;

namespace EventHub.Application.Validation;

public static partial class AddressNormalizer
{
    public static string CollapseWhitespace(string address) => Whitespace().Replace(address.Trim(), " ");

    public static string Normalize(string address) => CollapseWhitespace(address).ToLowerInvariant();

    public static bool AreEquivalent(string first, string second) => Normalize(first) == Normalize(second);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
