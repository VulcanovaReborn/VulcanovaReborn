using Microsoft.Maui.Controls;

namespace Vulcanova.Core.Layout;

public static class SvgImageSource
{
    public static ImageSource FromResource(string resourceName)
    {
        return new FileImageSource { File = NormalizeResourceUri(resourceName) };
    }

    public static string NormalizeResourceUri(string resourceName)
    {
        if (string.IsNullOrWhiteSpace(resourceName))
        {
            return null;
        }

        return resourceName.StartsWith("resource://", System.StringComparison.OrdinalIgnoreCase)
            ? resourceName
            : $"resource://{resourceName}";
    }

    public static string ExtractResourceName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        const string prefix = "resource://";
        return value.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)
            ? value.Substring(prefix.Length)
            : value;
    }
}
