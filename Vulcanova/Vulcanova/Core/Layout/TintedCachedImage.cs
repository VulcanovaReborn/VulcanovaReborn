using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using SkiaSharp;
using Svg.Skia;

namespace Vulcanova.Core.Layout;

public class TintedCachedImage : Image
{
    private static readonly ConcurrentDictionary<string, string> ResourceNameCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<(string Resource, uint? TintArgb), byte[]> RenderedCache = new();
    private static readonly Assembly ResourceAssembly = typeof(TintedCachedImage).Assembly;

    public static readonly BindableProperty TintColorProperty = BindableProperty.Create(
        nameof(TintColor),
        typeof(Color),
        typeof(TintedCachedImage),
        Colors.Transparent,
        propertyChanged: OnSvgPropertyChanged);

    public new static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source),
        typeof(string),
        typeof(TintedCachedImage),
        default(string),
        propertyChanged: OnSvgPropertyChanged);

    public Color TintColor
    {
        get => (Color)GetValue(TintColorProperty);
        set => SetValue(TintColorProperty, value);
    }

    public new string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    private static void OnSvgPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (Equals(oldValue, newValue))
        {
            return;
        }

        ((TintedCachedImage)bindable).UpdateRenderedImage();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        UpdateRenderedImage();
    }

    private void UpdateRenderedImage()
    {
        if (Handler == null)
        {
            return;
        }

        var raw = Source;
        if (string.IsNullOrWhiteSpace(raw))
        {
            base.Source = null;
            return;
        }

        var resourceName = SvgImageSource.ExtractResourceName(raw);
        if (string.IsNullOrWhiteSpace(resourceName))
        {
            base.Source = null;
            return;
        }

        var tint = TintColor;
        uint? tintArgb = tint == null || tint.Alpha <= 0f
            ? null
            : new SKColor(
                (byte)Math.Round(tint.Red * 255),
                (byte)Math.Round(tint.Green * 255),
                (byte)Math.Round(tint.Blue * 255),
                (byte)Math.Round(tint.Alpha * 255)).ToUInt32();

        var resolvedName = ResolveManifestResourceName(resourceName);
        if (resolvedName == null)
        {
            base.Source = ImageSource.FromFile(raw);
            return;
        }

        var bytes = RenderedCache.GetOrAdd((resolvedName, tintArgb), key => RenderSvg(key.Resource, key.TintArgb));
        if (bytes == null)
        {
            base.Source = null;
            return;
        }

        base.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
    }

    private static string ResolveManifestResourceName(string requested)
    {
        return ResourceNameCache.GetOrAdd(requested, name =>
            ResourceAssembly.GetManifestResourceNames()
                .FirstOrDefault(r => string.Equals(r, name, StringComparison.OrdinalIgnoreCase)));
    }

    private static byte[] RenderSvg(string manifestName, uint? tintArgb)
    {
        using var stream = ResourceAssembly.GetManifestResourceStream(manifestName);
        if (stream == null)
        {
            return null;
        }

        using var svg = new SKSvg();
        var picture = svg.Load(stream);
        if (picture == null)
        {
            return null;
        }

        var cull = picture.CullRect;
        var width = cull.Width > 0 ? cull.Width : 24f;
        var height = cull.Height > 0 ? cull.Height : 24f;
        const float targetMax = 128f;
        var scale = Math.Min(targetMax / width, targetMax / height);
        if (scale <= 0f)
        {
            scale = 1f;
        }

        var pxW = Math.Max(1, (int)Math.Ceiling(width * scale));
        var pxH = Math.Max(1, (int)Math.Ceiling(height * scale));

        using var surface = SKSurface.Create(new SKImageInfo(pxW, pxH, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var matrix = SKMatrix.CreateScale(scale, scale);
        if (cull.Left != 0 || cull.Top != 0)
        {
            matrix = SKMatrix.Concat(matrix, SKMatrix.CreateTranslation(-cull.Left, -cull.Top));
        }

        using var paint = tintArgb.HasValue
            ? new SKPaint
            {
                IsAntialias = true,
                ColorFilter = SKColorFilter.CreateBlendMode(new SKColor(tintArgb.Value), SKBlendMode.SrcIn)
            }
            : null;

        canvas.DrawPicture(picture, in matrix, paint);

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}

internal static class SkColorExtensions
{
    public static uint ToUInt32(this SKColor color) => (uint)color;
}
