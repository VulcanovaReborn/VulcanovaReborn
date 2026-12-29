using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Vulcanova.Resources;

namespace Vulcanova.Core.Layout.Controls;

public static partial class HtmlText
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "b", "strong", "i", "em", "u", "s", "strike", "del", "ins", "sub", "sup", "small", "big", "span", "font",
        "code", "center", "p", "div", "br", "hr", "h1", "h2", "h3", "h4", "h5", "h6", "pre", "blockquote",
        "ul", "ol", "li", "table", "caption", "thead", "tbody", "tfoot", "tr", "td", "th", "img", "style"
    };

    private static readonly HashSet<string> AllowedAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "href", "src", "alt", "style", "class", "color", "face", "size", "align", "valign", "start",
        "type", "value", "width", "height", "border", "cellpadding", "cellspacing", "colspan", "rowspan"
    };

    private const char BlockEdge = '\u0001';

    private static readonly string[] AllowedLinkSchemes = ["http://", "https://", "mailto:", "tel:"];

    public static bool IsHtml(string text) => text != null && (TagRegex().IsMatch(text) || EntityRegex().IsMatch(text));

    public static string Prepare(string html)
    {
        html = StyleElementRegex().Replace(html, style => $"<style>{RemoveRemoteStyles(style.Groups[1].Value)}</style>");
        html = InvisibleElementRegex().Replace(html, string.Empty);
        html = StrayLessThanRegex().Replace(html, "&lt;");
        html = TagRegex().Replace(html, KeepAllowedContent);
        html = ImageRegex().Replace(html, ReplaceImage);
        html = BlockquoteTextRegex().Replace(html, "$0<p>");
        html = ReplaceLists(html);

        return LineBreakingTagRegex().IsMatch(html) ? html : NewLineRegex().Replace(html, "<br />");
    }

    public static string ToPlainText(string text)
    {
        if (!IsHtml(text))
        {
            return text;
        }

        text = InvisibleElementRegex().Replace(StyleElementRegex().Replace(text, string.Empty), string.Empty);
        text = WebUtility.HtmlDecode(TagRegex().Replace(SeparatingTagRegex().Replace(text, " $0"), string.Empty));

        return WhitespaceRegex().Replace(text, " ").Trim();
    }

    public static string ToMultilineText(string text)
    {
        if (!IsHtml(text))
        {
            return text;
        }

        text = InvisibleElementRegex().Replace(StyleElementRegex().Replace(text, string.Empty), string.Empty);
        text = LineBreakingTagRegex().IsMatch(text) ? WhitespaceRegex().Replace(text, " ") : text;
        text = LineBreakRegex().Replace(text, "\n");
        text = ListItemRegex().Replace(text, $"{BlockEdge}• ");
        text = CellEndRegex().Replace(text, " ");
        text = TagRegex().Replace(SeparatingTagRegex().Replace(text, BlockEdge.ToString()), string.Empty);
        text = WebUtility.HtmlDecode(BlockEdgesRegex().Replace(text.Trim(BlockEdge, ' '), "\n")).Replace('\u00a0', ' ');

        return string.Join('\n', text.Split('\n').Select(line => line.Trim())).Trim();
    }

    // Text views stop drawing list markers when the same text contains a table, so the markers become plain text.
    // They also indent paragraphs only, and just by the paragraph's own margin.
    private static string ReplaceLists(string html)
    {
        var lists = new Stack<HtmlList>();

        html = ListTagRegex().Replace(html, tag =>
        {
            var isClosing = tag.Groups[1].Length > 0;
            var name = tag.Groups[2].Value.ToLowerInvariant();

            if (name is "p" or "div")
            {
                if (lists.Count == 0 || !lists.Peek().IsItemOpen)
                {
                    return tag.Value;
                }

                var item = lists.Peek();

                if (isClosing)
                {
                    var isFollowedByContent = tag.Index + tag.Length < html.Length
                        && !FollowingListTagRegex().IsMatch(html, tag.Index + tag.Length);

                    return item.CloseBlock() + (isFollowedByContent ? "<br />" : string.Empty);
                }

                var isFirstInItem = html.AsSpan(lists.Peek().ItemContentStart..tag.Index).IsWhiteSpace();

                return (isFirstInItem ? string.Empty : "<br />") + item.OpenBlock(GetFormatting(tag.Value));
            }

            if (name == "li")
            {
                if (lists.Count == 0)
                {
                    lists.Push(new HtmlList("disc", 0, 1));
                }

                var list = lists.Peek();
                var previousItemEnd = list.CloseItem();

                return isClosing ? previousItemEnd : previousItemEnd + list.OpenItem(tag.Value, tag.Index + tag.Length);
            }

            if (!isClosing)
            {
                var parentItemEnd = lists.Count == 0 ? string.Empty : lists.Peek().CloseItem();
                var start = int.TryParse(GetAttribute(tag.Value, "start"), out var number) ? number - 1 : 0;
                lists.Push(new HtmlList(GetMarkerType(tag.Value, name == "ol"), start, lists.Count + 1));

                return $"{parentItemEnd}<div{GetFormatting(tag.Value)}>";
            }

            return lists.Count == 0 ? string.Empty : lists.Pop().CloseItem() + "</div>";
        });

        var end = new StringBuilder(html);

        while (lists.TryPop(out var unclosed))
        {
            end.Append(unclosed.CloseItem());
        }

        return end.ToString();
    }

    private sealed class HtmlList(string markerType, int lastNumber, int depth)
    {
        private readonly Stack<bool> _blocks = new();
        private int _lastNumber = lastNumber;

        public bool IsItemOpen { get; private set; }

        public int ItemContentStart { get; private set; }

        public string OpenItem(string tag, int contentStart)
        {
            IsItemOpen = true;
            ItemContentStart = contentStart;
            _lastNumber = int.TryParse(GetAttribute(tag, "value"), out var number) ? number : _lastNumber + 1;

            return $"<p{GetFormatting(tag, $"margin:0 0 0 {20 * depth}px;text-indent:-16px")}>{GetMarker()}";
        }

        public string OpenBlock(string formatting)
        {
            _blocks.Push(formatting.Length > 0);

            return formatting.Length > 0 ? $"<span{formatting}>" : string.Empty;
        }

        public string CloseBlock() => _blocks.TryPop(out var isFormatted) && isFormatted ? "</span>" : string.Empty;

        private string GetMarker() => markerType switch
        {
            "none" => string.Empty,
            "a" or "lower-alpha" or "lower-latin" => $"{ToLetters(_lastNumber).ToLowerInvariant()}.&nbsp;",
            "A" or "upper-alpha" or "upper-latin" => $"{ToLetters(_lastNumber)}.&nbsp;",
            "i" or "lower-roman" => $"{ToRoman(_lastNumber).ToLowerInvariant()}.&nbsp;",
            "I" or "upper-roman" => $"{ToRoman(_lastNumber)}.&nbsp;",
            "decimal" => $"{_lastNumber}.&nbsp;",
            _ => "•&nbsp;"
        };

        private static string ToLetters(int number)
        {
            if (number < 1)
            {
                return number.ToString();
            }

            var letters = string.Empty;

            for (; number > 0; number = (number - 1) / 26)
            {
                letters = (char)('A' + (number - 1) % 26) + letters;
            }

            return letters;
        }

        private static string ToRoman(int number)
        {
            if (number is < 1 or > 3999)
            {
                return number.ToString();
            }

            var roman = new StringBuilder();

            foreach (var (value, symbol) in RomanSymbols)
            {
                for (; number >= value; number -= value)
                {
                    roman.Append(symbol);
                }
            }

            return roman.ToString();
        }

        private static readonly (int Value, string Symbol)[] RomanSymbols =
        [
            (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
            (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")
        ];

        public string CloseItem()
        {
            var end = string.Empty;

            while (_blocks.Count > 0)
            {
                end += CloseBlock();
            }

            end += IsItemOpen ? "</p>" : string.Empty;
            IsItemOpen = false;

            return end;
        }
    }

    private static string GetMarkerType(string tag, bool isOrdered)
    {
        var styleType = ListStyleTypeRegex().Match(GetAttribute(tag, "style")).Groups[1].Value.ToLowerInvariant();

        if (styleType.Length > 0)
        {
            return styleType;
        }

        var type = GetAttribute(tag, "type");

        return isOrdered ? type is "a" or "A" or "i" or "I" ? type : "decimal" : "disc";
    }

    private static string GetFormatting(string tag, string requiredStyle = null)
    {
        var style = string.Join(";", new[] { GetAttribute(tag, "style").TrimEnd(';'), requiredStyle }
            .Where(x => !string.IsNullOrEmpty(x)));
        var cssClass = GetAttribute(tag, "class");

        return (cssClass.Length > 0 ? $" class=\"{cssClass}\"" : string.Empty)
            + (style.Length > 0 ? $" style=\"{style}\"" : string.Empty);
    }

    private static string KeepAllowedContent(Match tag)
    {
        var name = tag.Groups[2].Value;

        if (!AllowedTags.Contains(name))
        {
            return UnknownBlockTagRegex().IsMatch(tag.Value) ? $"<{tag.Groups[1].Value}div>" : string.Empty;
        }

        if (tag.Groups[1].Length > 0)
        {
            return $"</{name}>";
        }

        var result = new StringBuilder($"<{name}");

        foreach (Match attribute in AttributeRegex().Matches(tag.Value))
        {
            var attributeName = attribute.Groups[1].Value.ToLowerInvariant();
            var value = WebUtility.HtmlDecode(GetAttributeValue(attribute));

            if (attributeName == "style")
            {
                value = RemoveRemoteStyles(value);
            }

            var isAllowed = AllowedAttributes.Contains(attributeName) &&
                (attributeName != "href" || Array.Exists(AllowedLinkSchemes,
                    scheme => value.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)));

            if (isAllowed)
            {
                result.Append($" {attributeName}=\"{WebUtility.HtmlEncode(value)}\"");
            }
        }

        return result.Append('>').ToString();
    }

    private static string RemoveRemoteStyles(string style) =>
        StyleUrlRegex().Replace(StyleImportRegex().Replace(
            style.Replace("\\", string.Empty).Replace("<!--", string.Empty).Replace("-->", string.Empty), string.Empty), "none");

    private static string ReplaceImage(Match image)
    {
        var source = WebUtility.HtmlDecode(GetAttribute(image.Value, "src"));

        if (source.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return image.Value;
        }

        if (!source.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !source.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var description = WebUtility.HtmlDecode(GetAttribute(image.Value, "alt"));
        var label = string.IsNullOrWhiteSpace(description) ? Strings.HtmlImageLabel : description;

        return $"<a href=\"{WebUtility.HtmlEncode(source)}\">[{WebUtility.HtmlEncode(label)}]</a>";
    }

    private static string GetAttribute(string tag, string name)
    {
        foreach (Match attribute in AttributeRegex().Matches(tag))
        {
            if (attribute.Groups[1].Value.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return GetAttributeValue(attribute);
            }
        }

        return string.Empty;
    }

    private static string GetAttributeValue(Match attribute) =>
        $"{attribute.Groups[2].Value}{attribute.Groups[3].Value}{attribute.Groups[4].Value}".Trim();

    [GeneratedRegex(@"<(/?)([a-z][\w:-]*)(?:\s[^<>]*)?/?>", RegexOptions.IgnoreCase)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"&(?:#\d+|#x[0-9a-f]+|[a-z][a-z0-9]*);", RegexOptions.IgnoreCase)]
    private static partial Regex EntityRegex();

    [GeneratedRegex(@"<(?!/?[a-z][\w:-]*(?:\s[^<>]*)?/?>)", RegexOptions.IgnoreCase)]
    private static partial Regex StrayLessThanRegex();

    [GeneratedRegex(@"</?(?:br|p|div|ul|ol|li|table|tr|h[1-6]|blockquote|pre|hr)\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakingTagRegex();

    [GeneratedRegex(@"<!--.*?(?:-->|\z)|<(script|iframe|object|title)\b.*?(?:</\1\s*>|\z)|<[!?][^<>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex InvisibleElementRegex();

    [GeneratedRegex(@"<style\b[^<>]*>(.*?)(?:</style\s*>|\z)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex StyleElementRegex();

    [GeneratedRegex(@"@import[^;]*;?", RegexOptions.IgnoreCase)]
    private static partial Regex StyleImportRegex();

    [GeneratedRegex(@"url\s*\([^)]*\)?", RegexOptions.IgnoreCase)]
    private static partial Regex StyleUrlRegex();

    [GeneratedRegex(@"(?<![\w:-])([\w:-]+)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'>]+))")]
    private static partial Regex AttributeRegex();

    [GeneratedRegex(@"<(/?)(ul|ol|li|p|div)\b[^<>]*>\s*", RegexOptions.IgnoreCase)]
    private static partial Regex ListTagRegex();

    [GeneratedRegex(@"\G</?(?:ul|ol|li|p|div)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FollowingListTagRegex();

    [GeneratedRegex(@"list-style(?:-type)?\s*:\s*([\w-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ListStyleTypeRegex();

    [GeneratedRegex(@"</?(?:dl|dt|dd|section|article|address|header|footer|main|aside|nav|figure|figcaption|fieldset|form)\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex UnknownBlockTagRegex();

    [GeneratedRegex(@"</?(?:br|p|div|ul|ol|li|table|caption|tr|td|th|h[1-6]|blockquote|pre|hr|dl|dt|dd|section|article|address|header|footer|main|aside|nav|figure|figcaption|fieldset|form)\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex SeparatingTagRegex();

    [GeneratedRegex(@"<blockquote\b[^<>]*>(?!\s*<(?:p|div|ul|ol|table|h[1-6]|blockquote|pre)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex BlockquoteTextRegex();

    [GeneratedRegex(@"<img\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImageRegex();

    [GeneratedRegex(@"\r\n|\r|\n")]
    private static partial Regex NewLineRegex();

    [GeneratedRegex(@"<br\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakRegex();

    [GeneratedRegex(@"<li\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ListItemRegex();

    [GeneratedRegex(@"</t[dh]\s*>|<t[dh]\b[^<>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex CellEndRegex();

    [GeneratedRegex(@" *\u0001[ \u0001]*")]
    private static partial Regex BlockEdgesRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
