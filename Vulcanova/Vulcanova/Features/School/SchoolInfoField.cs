using System;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace Vulcanova.Features.School;

public sealed partial record SchoolInfoField(string Name, string Value)
{
    public static SchoolInfoField Text(string name, string value) => new(name, value);

    public static SchoolInfoField Website(string name, string value) => new(name,
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? Link(value, value)
            : value);

    public static SchoolInfoField Email(string name, string value) => new(name, Link($"mailto:{value}", value));

    public static SchoolInfoField Phone(string name, string value) => new(name,
        PhoneNumberRegex().Replace(value, number =>
        {
            var dialedNumber = string.Concat(number.Value.Where(x => char.IsAsciiDigit(x) || x == '+'));

            return dialedNumber.Length is >= 7 and <= 16 ? Link($"tel:{dialedNumber}", number.Value) : number.Value;
        }));

    private static string Link(string address, string text) =>
        $"<a href=\"{WebUtility.HtmlEncode(address)}\">{WebUtility.HtmlEncode(text)}</a>";

    [GeneratedRegex(@"\+?[0-9][0-9\s()-]*[0-9]")]
    private static partial Regex PhoneNumberRegex();
}
