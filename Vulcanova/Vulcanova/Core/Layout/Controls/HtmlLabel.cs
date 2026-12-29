using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Vulcanova.Core.Layout.Controls;

public class HtmlLabel : Label
{
    public static readonly BindableProperty HtmlProperty =
        BindableProperty.Create(nameof(Html), typeof(string), typeof(HtmlLabel),
            propertyChanged: (bindable, _, _) => ((HtmlLabel)bindable).UpdateText());

    public string Html
    {
        get => (string)GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    private void UpdateText()
    {
        var isHtml = HtmlText.IsHtml(Html);

        TextType = isHtml ? TextType.Html : TextType.Text;
        Text = isHtml ? HtmlText.Prepare(Html) : Html;
    }
}
