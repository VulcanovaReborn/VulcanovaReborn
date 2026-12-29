using System;
using System.Globalization;
using CoreGraphics;
using Foundation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;
using Vulcanova.Core.Layout;
using Vulcanova.Core.Layout.Controls;

namespace Vulcanova.Platforms.iOS;

public class HtmlLabelHandler : ViewHandler<HtmlLabel, UITextView>
{
    private const float BodySizeTolerance = 0.3f;
    private const float MinRelativeSize = 0.8f;
    private const float MaxRelativeSize = 1.6f;
    private const double MinContrast = 3;
    private const float HorizontalPagePadding = 32;

    private static readonly IPropertyMapper<HtmlLabel, HtmlLabelHandler> HtmlLabelMapper =
        new PropertyMapper<HtmlLabel, HtmlLabelHandler>(ViewMapper)
        {
            [nameof(HtmlLabel.Text)] = UpdateText,
            [nameof(HtmlLabel.TextColor)] = UpdateText,
            [nameof(HtmlLabel.FontSize)] = UpdateText
        };

    private object _displayed;

    public HtmlLabelHandler() : base(HtmlLabelMapper)
    {
    }

    protected override UITextView CreatePlatformView() => new()
    {
        Editable = false,
        Selectable = true,
        ScrollEnabled = false,
        BackgroundColor = UIColor.Clear,
        TextContainerInset = UIEdgeInsets.Zero,
        TextContainer = { LineFragmentPadding = 0 },
        DataDetectorTypes = UIDataDetectorType.Link
    };

    protected override void DisconnectHandler(UITextView platformView)
    {
        _displayed = null;
        base.DisconnectHandler(platformView);
    }

    private static void UpdateText(HtmlLabelHandler handler, HtmlLabel label)
    {
        var color = label.TextColor ?? ThemeUtility.GetDefaultTextColor();
        var labelFont = ((ITextStyle)label).Font;
        var displayed = (label.Text, label.TextType, color, labelFont, Application.Current?.RequestedTheme);

        if (displayed.Equals(handler._displayed))
        {
            return;
        }

        handler._displayed = displayed;

        var textColor = color.ToPlatform();
        var font = handler.Services!.GetRequiredService<IFontManager>().GetFont(labelFont);

        handler.PlatformView.WeakLinkTextAttributes = new UIStringAttributes
        {
            ForegroundColor = UiHelper.PrimaryColor,
            UnderlineStyle = NSUnderlineStyle.Single
        }.Dictionary;

        handler.PlatformView.AttributedText = (label.TextType == TextType.Html ? ParseHtml(label.Text, font, textColor) : null)
            ?? new NSAttributedString(label.Text ?? string.Empty, font, textColor);

        ((IView)label).InvalidateMeasure();
    }

    private static NSAttributedString ParseHtml(string html, UIFont font, UIColor textColor)
    {
        var bodySize = font.PointSize.ToString(CultureInfo.InvariantCulture);
        var document = $$"""
            <style>
            body { font-size: {{bodySize}}px; }
            * { font-family: -apple-system !important; }
            table, table * { font-size: {{bodySize}}px !important; border-color: gray !important; }
            table, thead, tbody, tfoot, tr, td, th { background: transparent !important; }
            td, th { padding: 4px; }
            blockquote p { margin-left: 16px; }
            </style>{{html}}
            """;

        var parsed = NSAttributedString.Create(NSData.FromString(document), new NSAttributedStringDocumentAttributes
        {
            DocumentType = NSDocumentType.HTML,
            StringEncoding = NSStringEncoding.UTF8
        }, out var error);

        if (parsed == null || error != null)
        {
            return null;
        }

        var text = new NSMutableAttributedString(parsed);
        TrimEnd(text);
        ApplyAppFont(text, font);
        EnsureReadableColors(text, textColor);
        AlignFirstLines(text);
        FitImages(text);

        return text;
    }

    private static void TrimEnd(NSMutableAttributedString text)
    {
        var length = text.Value.TrimEnd().Length;
        text.DeleteRange(new NSRange(length, text.Length - length));
    }

    private static void ApplyAppFont(NSMutableAttributedString text, UIFont appFont)
    {
        const UIFontDescriptorSymbolicTraits keptTraits =
            UIFontDescriptorSymbolicTraits.Bold | UIFontDescriptorSymbolicTraits.Italic;

        ForEach<UIFont>(text, UIStringAttributeKey.Font, (font, range) =>
        {
            var relativeSize = (float)(font.PointSize / appFont.PointSize);
            var size = appFont.PointSize * (Math.Abs(relativeSize - 1) <= BodySizeTolerance
                ? 1
                : Math.Clamp(relativeSize, MinRelativeSize, MaxRelativeSize));

            var traits = font.FontDescriptor.SymbolicTraits & keptTraits;
            var descriptor = appFont.FontDescriptor.CreateWithTraits(traits) ?? appFont.FontDescriptor;

            text.AddAttribute(UIStringAttributeKey.Font, UIFont.FromDescriptor(descriptor, size), range);
        });
    }

    private static void EnsureReadableColors(NSMutableAttributedString text, UIColor textColor)
    {
        var isTextLight = GetLuminance(textColor) > 0.5;
        var page = isTextLight ? UIColor.Black : UIColor.White;

        ForEach<UIColor>(text, UIStringAttributeKey.BackgroundColor, (background, range) =>
        {
            var isDocumentBackground = background.CGColor.Alpha == 0 || IsNearlyWhite(background);

            if (isDocumentBackground)
            {
                text.RemoveAttribute(UIStringAttributeKey.BackgroundColor, range);
            }
        });

        text.EnumerateAttributes(new NSRange(0, text.Length), NSAttributedStringEnumeration.None,
            (NSDictionary attributes, NSRange range, ref bool _) =>
            {
                var background = attributes[UIStringAttributeKey.BackgroundColor] as UIColor;
                var foreground = attributes[UIStringAttributeKey.ForegroundColor] as UIColor;

                if (foreground != null && !IsDefaultColor(foreground) && GetContrast(foreground, background ?? page) >= MinContrast)
                {
                    return;
                }

                var readable = background == null
                    ? textColor
                    : GetLuminance(background) > 0.18 ? UIColor.Black : UIColor.White;

                text.AddAttribute(UIStringAttributeKey.ForegroundColor, readable, range);
            });
    }

    private static bool IsNearlyWhite(UIColor color)
    {
        color.GetHSBA(out _, out var saturation, out var brightness, out _);

        return saturation < 0.1 && brightness > 0.9;
    }

    private static bool IsDefaultColor(UIColor color) => GetLuminance(color) == 0;

    private static void AlignFirstLines(NSMutableAttributedString text) =>
        ForEach<NSParagraphStyle>(text, UIStringAttributeKey.ParagraphStyle, (style, range) =>
        {
            if (style.HeadIndent <= 0 || style.FirstLineHeadIndent != 0)
            {
                return;
            }

            var aligned = (NSMutableParagraphStyle)style.MutableCopy();
            aligned.FirstLineHeadIndent = style.HeadIndent;
            text.AddAttribute(UIStringAttributeKey.ParagraphStyle, aligned, range);
        });

    private static void FitImages(NSMutableAttributedString text)
    {
        var maxWidth = UIScreen.MainScreen.Bounds.Width - HorizontalPagePadding;

        ForEach<NSTextAttachment>(text, UIStringAttributeKey.Attachment, (attachment, _) =>
        {
            var data = attachment.Contents ?? attachment.FileWrapper?.GetRegularFileContents();
            var image = attachment.Image ?? (data == null ? null : UIImage.LoadFromData(data));

            if (image == null || image.Size.Width <= maxWidth)
            {
                return;
            }

            attachment.Image = image;
            attachment.Bounds = new CGRect(0, 0, maxWidth, image.Size.Height * maxWidth / image.Size.Width);
        });
    }

    private static void ForEach<T>(NSMutableAttributedString text, NSString attribute, Action<T, NSRange> action)
        where T : NSObject =>
        text.EnumerateAttribute(attribute, new NSRange(0, text.Length), NSAttributedStringEnumeration.None,
            (NSObject value, NSRange range, ref bool _) =>
            {
                if (value is T typedValue)
                {
                    action(typedValue, range);
                }
            });

    private static double GetContrast(UIColor first, UIColor second)
    {
        var (a, b) = (GetLuminance(first), GetLuminance(second));

        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double GetLuminance(UIColor color)
    {
        color.GetRGBA(out var red, out var green, out var blue, out _);

        return 0.2126 * ToLinear(red) + 0.7152 * ToLinear(green) + 0.0722 * ToLinear(blue);

        static double ToLinear(double channel) =>
            channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }
}
