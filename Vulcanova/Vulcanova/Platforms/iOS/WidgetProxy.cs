using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundation;
using Vulcanova.Core.NativeWidgets;
using NativeWidgetKitProxy = WidgetKitProxyBinding.WidgetKitProxy;

namespace Vulcanova.Platforms.iOS;

public sealed class NativeWidgetProxy : INativeWidgetProxy
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new Iso8601DateTimeConverter() }
    };

    private static readonly NativeWidgetKitProxy WidgetKitProxy = new();

    public void UpdateWidgetState<T>(INativeWidgetProxy.NativeWidget widget, T data)
    {
        if (GetDataPath(widget) is not { } path)
        {
            return;
        }

        File.WriteAllText(path, JsonSerializer.Serialize(data, SerializerOptions));

        WidgetKitProxy.ReloadAllTimelines();
    }

    public void ClearWidgets()
    {
        foreach (var widget in Enum.GetValues<INativeWidgetProxy.NativeWidget>())
        {
            if (GetDataPath(widget) is { } path)
            {
                File.Delete(path);
            }
        }

        WidgetKitProxy.ReloadAllTimelines();
    }

    private static string GetDataPath(INativeWidgetProxy.NativeWidget widget)
    {
        var fileName = widget switch
        {
            INativeWidgetProxy.NativeWidget.AttendanceStats => "attendance-stats.json",
            INativeWidgetProxy.NativeWidget.Timetable => "timetable.json",
            _ => throw new ArgumentOutOfRangeException(nameof(widget))
        };

        return NSFileManager.DefaultManager.GetContainerUrl("group.io.github.vulcanova.reborn")?.Append(fileName, false).Path;
    }

    private sealed class Iso8601DateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDateTime();

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var normalized = value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value, DateTimeKind.Local)
                : value;

            var offset = new DateTimeOffset(normalized);
            writer.WriteStringValue(offset.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture));
        }
    }
}
