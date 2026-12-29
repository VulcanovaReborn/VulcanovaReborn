using System;
using Vulcanova.Extensions;

namespace Vulcanova.Core.Layout.Controls.Calendar;

public class CalendarWeekGrid : CalendarPagedGrid
{
    protected override int MaxRowCount => 1;

    protected override (DateTime First, DateTime Last) GetPageRange(DateTime date) =>
        (date.LastMonday().Date, date.NextSunday().Date);

    public override DateTime MoveByPage(DateTime date, int pages) => date.AddDays(7 * pages);
}
