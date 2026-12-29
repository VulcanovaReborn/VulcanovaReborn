using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Vulcanova.Core.Layout.Controls;
using Vulcanova.Uonet.Api.MessageBox;

namespace Vulcanova.Features.Messages;

public sealed class SearchableMessage(Message message)
{
    private string _indexedContent;
    private string _text;

    public Message Message { get; } = message;

    public static string[] GetWords(string query) =>
        Simplify(query).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

    public bool ContainsAll(string[] words)
    {
        var content = Message.Content;

        if (_text == null || !ReferenceEquals(content, _indexedContent))
        {
            _text = Simplify(string.Join('\n', GetCorrespondents(), Message.Subject, HtmlText.ToPlainText(content)));
            _indexedContent = content;
        }

        return words.All(word => _text.Contains(word, StringComparison.Ordinal));
    }

    private string GetCorrespondents() => Message.Folder == MessageBoxFolder.Received
        ? Message.Sender?.Name
        : string.Join('\n', (Message.Receiver ?? []).Select(x => x.Name).Prepend(Message.Sender?.Name));

    private static string Simplify(string text)
    {
        var simplified = new StringBuilder();

        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                simplified.Append(char.ToLowerInvariant(character) is var lower && lower == 'ł' ? 'l' : lower);
            }
        }

        return simplified.ToString();
    }
}
