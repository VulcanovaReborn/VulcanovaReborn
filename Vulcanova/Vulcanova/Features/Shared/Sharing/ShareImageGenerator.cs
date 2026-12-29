using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SkiaSharp;
using Svg.Skia;

namespace Vulcanova.Features.Shared.Sharing;

public static class ShareImageGenerator
{
    private static readonly SKColor BgColor = SKColor.Parse("#F7F7F9");
    private static readonly SKColor PrimaryTextColor = SKColor.Parse("#3F0000");
    private static readonly SKColor SecondaryTextColor = SKColors.Black;

    private static readonly SKTypeface Typeface = SKTypeface.FromFamilyName(
        "SF Pro",
        SKFontStyleWeight.Bold,
        SKFontStyleWidth.Normal,
        SKFontStyleSlant.Upright);

    private const int Width = 1080;
    private const int StoryHeight = 1920;

    private static readonly SKRect ContentRectangle = SKRect.Create(175, 599, 730, 730);
    private const int ContentRectanglePadding = 36;

    private static readonly SKRect TextRectangle = SKRect.Create(
        ContentRectangle.Left + ContentRectanglePadding, 850, ContentRectangle.Width - ContentRectanglePadding * 2, 300);

    public static byte[] Draw(ShareCard card, ShareImageFormat format)
    {
        var height = format == ShareImageFormat.Square ? Width : StoryHeight;

        using var surface = SKSurface.Create(new SKImageInfo(Width, height));

        var canvas = surface.Canvas;
        canvas.Clear(BgColor);
        canvas.Translate(0, height / 2f - ContentRectangle.MidY);

        DrawBackgroundRectangle(canvas);

        if (card.Text == null)
        {
            DrawBackgroundOrnaments(canvas);
            DrawCenteredText(canvas, card.Highlight, 128, 840, PrimaryTextColor);
            DrawCenteredText(canvas, card.Title, 64, 1003, PrimaryTextColor);
        }
        else
        {
            DrawCenteredText(canvas, card.Title, 56, 735, PrimaryTextColor);
            DrawWrappedText(canvas, card.Text);
        }

        DrawDetails(canvas, card.Details);
        DrawForegroundOrnaments(canvas);
        DrawLogo(canvas);

        using var image = surface.Snapshot();
        using var bytes = image.Encode(SKEncodedImageFormat.Png, 100);

        return bytes.ToArray();
    }

    private static void DrawBackgroundRectangle(SKCanvas canvas)
    {
        using var rectPaint = new SKPaint
        {
            Color = SKColors.White,
            ImageFilter = SKImageFilter.CreateDropShadow(0, 16, 32, 32, SKColors.Black.WithAlpha(25)),
            IsAntialias = true
        };

        canvas.DrawRoundRect(ContentRectangle, 36, 36, rectPaint);
    }

    private static void DrawBackgroundOrnaments(SKCanvas canvas)
    {
        using var svg = LoadSvg("Vulcanova.Resources.Share.star-ornaments.svg");
        canvas.DrawPicture(svg.Picture, 361, 817);
    }

    internal static SKSvg LoadSvg(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
                           ?? throw new ArgumentException("Resource not found", nameof(name));
        var svg = new SKSvg();
        svg.Load(stream);
        return svg;
    }

    private static void DrawDetails(SKCanvas canvas, IEnumerable<string> details)
    {
        var position = 1176;

        foreach (var detail in details.Where(d => !string.IsNullOrWhiteSpace(d)))
        {
            DrawCenteredText(canvas, detail, 24, position, SecondaryTextColor);
            position += 30;
        }
    }

    private static void DrawWrappedText(SKCanvas canvas, string text)
    {
        const float lineSpacing = 1.3f;

        using var font = new SKFont(Typeface, 40);
        using var paint = new SKPaint
        {
            Color = SecondaryTextColor,
            IsAntialias = true
        };

        var lines = WrapText(text, font);

        while (font.Size > 20 && lines.Count * font.Size * lineSpacing > TextRectangle.Height)
        {
            font.Size -= 2;
            lines = WrapText(text, font);
        }

        var lineHeight = font.Size * lineSpacing;
        var visibleLines = (int)(TextRectangle.Height / lineHeight);

        if (lines.Count > visibleLines)
        {
            lines = lines.Take(visibleLines).ToList();
            lines[^1] = $"{lines[^1].TrimEnd('.', ',', ' ')}…";
        }

        var y = TextRectangle.MidY - lines.Count * lineHeight / 2;

        foreach (var line in lines)
        {
            canvas.DrawText(line, Width / 2f, y + font.Size, SKTextAlign.Center, font, paint);
            y += lineHeight;
        }
    }

    private static List<string> WrapText(string text, SKFont font)
    {
        var lines = new List<string>();

        foreach (var paragraph in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var line = string.Empty;

            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : $"{line} {word}";

                if (line.Length > 0 && font.MeasureText(candidate) > TextRectangle.Width)
                {
                    lines.Add(line);
                    candidate = word;
                }

                while (candidate.Length > 1 && font.MeasureText(candidate) > TextRectangle.Width)
                {
                    var length = Math.Clamp(font.BreakText(candidate, TextRectangle.Width), 1, candidate.Length - 1);
                    lines.Add(candidate[..length]);
                    candidate = candidate[length..];
                }

                line = candidate;
            }

            lines.Add(line);
        }

        return lines;
    }

    private static void DrawForegroundOrnaments(SKCanvas canvas)
    {
        using var svg = LoadSvg("Vulcanova.Resources.Share.arrow-ornament.svg");
        canvas.DrawPicture(svg.Picture, 618, 500);
    }

    private static void DrawCenteredText(
        SKCanvas canvas,
        string text,
        float fontSize,
        int y,
        SKColor color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        using var font = new SKFont(Typeface, fontSize);
        using var textPaint = new SKPaint
        {
            Color = color,
            IsAntialias = true
        };

        var originalSize = font.Size;

        while (font.Size > 8 && ContentRectangle.Width - font.MeasureText(text) < ContentRectanglePadding * 2)
        {
            font.Size -= 2;
        }

        canvas.DrawText(text, Width / 2f, y + (originalSize + font.Size) / 2, SKTextAlign.Center, font, textPaint);
    }

    private static void DrawLogo(SKCanvas canvas)
    {
        const int logoTargetWidth = 42;

        using var svg = LoadSvg("Vulcanova.Resources.Icons.vulcanova.svg");
        var scale = logoTargetWidth / svg.Picture!.CullRect.Width;

        var matrix = SKMatrix.Concat(
            SKMatrix.CreateTranslation(
                ContentRectangle.Left + ContentRectanglePadding,
                ContentRectangle.Top + ContentRectanglePadding),
            SKMatrix.CreateScale(scale, scale));

        canvas.DrawPicture(svg.Picture, in matrix);

        using var font = new SKFont(Typeface, 16);
        using var textPaint = new SKPaint
        {
            Color = SecondaryTextColor,
            IsAntialias = true
        };

        canvas.DrawText(
            "Vulcanova Reborn",
            ContentRectangle.Left + ContentRectanglePadding + logoTargetWidth + 16,
            ContentRectangle.Top + ContentRectanglePadding + logoTargetWidth / 2f + font.Size / 2 - 2,
            SKTextAlign.Left,
            font,
            textPaint);
    }
}
