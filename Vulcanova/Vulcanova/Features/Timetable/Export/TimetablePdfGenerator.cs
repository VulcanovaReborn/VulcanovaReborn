using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SkiaSharp;
using Vulcanova.Features.Shared.Sharing;

namespace Vulcanova.Features.Timetable.Export;

public sealed record TimetableWeek(DateTime Monday, IReadOnlyDictionary<DateTime, IReadOnlyCollection<TimetableListEntry>> Days);

public static class TimetablePdfGenerator
{
    private const float PageWidth = 842;
    private const float PageHeight = 595;
    private const float Margin = 28;
    private const float TitleHeight = 40;
    private const float DayHeaderHeight = 24;
    private const float TimeColumnWidth = 48;
    private const float MaxRowHeight = 72;
    private const float CellPadding = 4;
    private const float LineSpacing = 1.25f;

    private const string AppName = "Vulcanova Reborn";
    private const float AppNameSize = 12;
    private const float LogoHeight = 28;

    private static readonly SKRect LogoBounds = new(200, 175, 824, 767);

    private static readonly SKColor PrimaryColor = SKColor.Parse("#3F0000");
    private static readonly SKColor HeaderColor = SKColor.Parse("#FEBEBF");
    private static readonly SKColor BorderColor = SKColor.Parse("#D8D8DE");
    private static readonly SKColor SecondaryTextColor = SKColor.Parse("#6E6E73");
    private static readonly SKColor ChangedColor = SKColor.Parse("#B25E00");
    private static readonly SKColor CancelledColor = SKColor.Parse("#C4261D");

    private static readonly SKTypeface RegularTypeface = SKTypeface.FromFamilyName("Helvetica Neue");
    private static readonly SKTypeface BoldTypeface = SKTypeface.FromFamilyName("Helvetica Neue", SKFontStyle.Bold);

    public static byte[] Generate(TimetableWeek week, string title, string owner)
    {
        using var stream = new MemoryStream();

        using (var document = SKDocument.CreatePdf(stream))
        {
            DrawWeek(document.BeginPage(PageWidth, PageHeight), week, title, owner);
            document.EndPage();
            document.Close();
        }

        return stream.ToArray();
    }

    private static void DrawWeek(SKCanvas canvas, TimetableWeek week, string title, string owner)
    {
        var days = GetVisibleDays(week);
        var rows = GetRows(week);

        DrawText(canvas, title, Margin, Margin, PageWidth / 2, 16, PrimaryColor, isBold: true);
        DrawText(canvas, owner, Margin, Margin + 20, PageWidth / 2, 10, SecondaryTextColor);
        DrawBranding(canvas);

        var top = Margin + TitleHeight;
        var columnWidth = (PageWidth - Margin * 2 - TimeColumnWidth) / days.Count;
        var rowHeight = Math.Min(MaxRowHeight, (PageHeight - Margin - top - DayHeaderHeight) / rows.Count);

        using var headerPaint = new SKPaint();
        headerPaint.Color = HeaderColor;
        canvas.DrawRect(Margin, top, PageWidth - Margin * 2, DayHeaderHeight, headerPaint);

        for (var column = 0; column < days.Count; column++)
        {
            DrawText(canvas, $"{days[column]:dddd}", GetColumnLeft(column, columnWidth) + CellPadding, top + 6,
                columnWidth - CellPadding * 2, 10, PrimaryColor, isBold: true);
        }

        for (var row = 0; row < rows.Count; row++)
        {
            var y = top + DayHeaderHeight + row * rowHeight;

            DrawRowLabel(canvas, rows[row], y, rowHeight);

            for (var column = 0; column < days.Count; column++)
            {
                var entries = rows[row].Entries.Where(e => e.Date.Value.Date == days[column]).ToArray();

                DrawCell(canvas, entries, GetSlot(rows[row]),
                    SKRect.Create(GetColumnLeft(column, columnWidth), y, columnWidth, rowHeight));
            }
        }

        DrawGrid(canvas, top, columnWidth, days.Count, rowHeight, rows.Count);
    }

    private static void DrawBranding(SKCanvas canvas)
    {
        using var font = new SKFont(BoldTypeface, AppNameSize);
        var nameLeft = PageWidth - Margin - font.MeasureText(AppName);
        var nameTop = Margin + (LogoHeight - AppNameSize * LineSpacing) / 2;

        DrawText(canvas, AppName, nameLeft, nameTop, PageWidth - nameLeft, AppNameSize, PrimaryColor, isBold: true);

        using var svg = ShareImageGenerator.LoadSvg("Vulcanova.Resources.Icons.vulcanova.svg");
        var scale = LogoHeight / LogoBounds.Height;

        canvas.Save();
        canvas.Translate(nameLeft - 8 - LogoBounds.Width * scale, Margin);
        canvas.Scale(scale);
        canvas.Translate(-LogoBounds.Left, -LogoBounds.Top);
        canvas.ClipRect(LogoBounds);
        canvas.DrawPicture(svg.Picture);
        canvas.Restore();
    }

    private static List<DateTime> GetVisibleDays(TimetableWeek week)
    {
        var lastDay = week.Days.Where(d => d.Value.Count > 0).Select(d => d.Key.Date).DefaultIfEmpty(week.Monday).Max();
        var dayCount = Math.Max(5, (lastDay - week.Monday).Days + 1);

        return Enumerable.Range(0, dayCount).Select(d => week.Monday.AddDays(d)).ToList();
    }

    private static List<TimetableRow> GetRows(TimetableWeek week)
    {
        var entries = week.Days.Values.SelectMany(e => e).ToArray();

        var isNumberingUnique = entries
            .GroupBy(e => (e.Date.Value.Date, e.No.Value))
            .All(slot => slot.Select(e => e.Start.Value.TimeOfDay).Distinct().Count() == 1);

        if (!isNumberingUnique)
        {
            return entries.GroupBy(e => e.Start.Value.TimeOfDay)
                .OrderBy(g => g.Key)
                .Select(g => new TimetableRow(null, g.ToArray()))
                .ToList();
        }

        return entries.GroupBy(e => e.No.Value)
            .OrderBy(g => g.Key)
            .Select(g => new TimetableRow(g.Key, g.ToArray()))
            .ToList();
    }

    private static (TimeSpan Start, TimeSpan End) GetSlot(TimetableListEntry entry) =>
        (entry.Start.Value.TimeOfDay, entry.End.Value.TimeOfDay);

    private static (TimeSpan Start, TimeSpan End) GetSlot(TimetableRow row) =>
        row.Entries.GroupBy(GetSlot).MaxBy(g => g.Count())!.Key;

    private static void DrawRowLabel(SKCanvas canvas, TimetableRow row, float y, float height)
    {
        var slot = GetSlot(row);
        var timeY = y + height / 2 - 9;

        if (row.No != null)
        {
            DrawText(canvas, row.No.ToString(), Margin, y + height / 2 - 17, TimeColumnWidth, 11, PrimaryColor,
                isBold: true, align: SKTextAlign.Center);
            timeY += 6;
        }

        DrawText(canvas, $"{slot.Start:hh\\:mm}", Margin, timeY, TimeColumnWidth, 7.5f, SecondaryTextColor, align: SKTextAlign.Center);
        DrawText(canvas, $"{slot.End:hh\\:mm}", Margin, timeY + 9, TimeColumnWidth, 7.5f, SecondaryTextColor, align: SKTextAlign.Center);
    }

    private static void DrawCell(SKCanvas canvas, TimetableListEntry[] entries, (TimeSpan, TimeSpan) rowSlot, SKRect cell)
    {
        if (entries.Length == 0)
        {
            return;
        }

        var height = cell.Height / entries.Length;

        for (var i = 0; i < entries.Length; i++)
        {
            var area = SKRect.Create(cell.Left, cell.Top + i * height, cell.Width, height);

            canvas.Save();
            canvas.ClipRect(area);
            DrawEntry(canvas, entries[i], rowSlot, area);
            canvas.Restore();
        }
    }

    private static void DrawEntry(SKCanvas canvas, TimetableListEntry entry, (TimeSpan, TimeSpan) rowSlot, SKRect area)
    {
        var color = entry.Change.GetDisplayColor() switch
        {
            ChangeDisplayColor.Red => CancelledColor,
            ChangeDisplayColor.Yellow => ChangedColor,
            _ => SKColors.Black
        };
        var isStruckThrough = entry.Change.GetDisplayTextDecorations() == ChangeDisplayTextDecorations.Strikethrough;

        var slot = GetSlot(entry);
        var ownTime = slot == rowSlot ? null : $"{slot.Start:hh\\:mm}–{slot.End:hh\\:mm}";
        var details = string.Join(" · ", new[] { ownTime, entry.RoomName?.Value, entry.TeacherName?.Value }
            .Where(d => !string.IsNullOrWhiteSpace(d)));
        var note = entry.Change?.ChangeNote;

        var nameLines = area.Height >= 40 ? 2 : 1;
        var x = area.Left + CellPadding;
        var width = area.Width - CellPadding * 2;
        var y = area.Top + CellPadding;

        y = DrawText(canvas, entry.SubjectName?.Value ?? entry.Event?.Value, x, y, width, 9, color, isBold: true,
            maxLines: nameLines, isStruckThrough: isStruckThrough);
        y = DrawText(canvas, details, x, y, width, 7.5f, SecondaryTextColor);
        DrawText(canvas, note, x, y, width, 7, color, maxLines: 2);
    }

    private static void DrawGrid(SKCanvas canvas, float top, float columnWidth, int columns, float rowHeight, int rows)
    {
        using var paint = new SKPaint();
        paint.Color = BorderColor;
        paint.StrokeWidth = 0.5f;
        paint.Style = SKPaintStyle.Stroke;

        var bottom = top + DayHeaderHeight + rowHeight * rows;

        canvas.DrawRect(Margin, top, PageWidth - Margin * 2, bottom - top, paint);

        for (var column = 0; column < columns; column++)
        {
            var x = GetColumnLeft(column, columnWidth);
            canvas.DrawLine(x, top, x, bottom, paint);
        }

        for (var row = 0; row < rows; row++)
        {
            var y = top + DayHeaderHeight + row * rowHeight;
            canvas.DrawLine(Margin, y, PageWidth - Margin, y, paint);
        }
    }

    private static float GetColumnLeft(int column, float columnWidth) => Margin + TimeColumnWidth + column * columnWidth;

    private static float DrawText(SKCanvas canvas, string text, float x, float y, float width, float size, SKColor color,
        bool isBold = false, int maxLines = 1, bool isStruckThrough = false, SKTextAlign align = SKTextAlign.Left)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return y;
        }

        using var font = new SKFont(isBold ? BoldTypeface : RegularTypeface, size);
        using var paint = new SKPaint();
        paint.Color = color;
        paint.IsAntialias = true;

        var anchor = align switch
        {
            SKTextAlign.Center => x + width / 2,
            SKTextAlign.Right => x + width,
            _ => x
        };

        foreach (var line in FitText(text, font, width, maxLines))
        {
            canvas.DrawText(line, anchor, y + size, align, font, paint);

            if (isStruckThrough)
            {
                canvas.DrawLine(x, y + size * 0.68f, x + font.MeasureText(line), y + size * 0.68f, paint);
            }

            y += size * LineSpacing;
        }

        return y;
    }

    private static List<string> FitText(string text, SKFont font, float width, int maxLines)
    {
        var lines = new List<string>();
        var words = new Queue<string>(text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        while (words.Count > 0)
        {
            if (lines.Count == maxLines - 1)
            {
                lines.Add(Truncate(string.Join(' ', words), font, width));
                break;
            }

            var line = words.Dequeue();

            while (words.TryPeek(out var next) && font.MeasureText($"{line} {next}") <= width)
            {
                line = $"{line} {words.Dequeue()}";
            }

            lines.Add(Truncate(line, font, width));
        }

        return lines;
    }

    private static string Truncate(string text, SKFont font, float width)
    {
        if (font.MeasureText(text) <= width)
        {
            return text;
        }

        while (text.Length > 1 && font.MeasureText($"{text}…") > width)
        {
            text = text[..^1];
        }

        return $"{text.TrimEnd()}…";
    }

    private sealed record TimetableRow(int? No, TimetableListEntry[] Entries);
}
