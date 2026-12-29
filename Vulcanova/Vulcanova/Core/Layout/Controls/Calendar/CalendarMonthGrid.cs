using System;
using Vulcanova.Extensions;

namespace Vulcanova.Core.Layout.Controls.Calendar;

public class CalendarMonthGrid : CalendarPagedGrid
{
    protected override bool IsFilledOnCreation => false;

    protected override int MaxRowCount => 6;

    protected override (DateTime First, DateTime Last) GetPageRange(DateTime date)
    {
        var (first, last) = date.GetMondayOfFirstWeekAndSundayOfLastWeekOfMonth();
        return (first.Date, last.Date);
    }

    public override DateTime MoveByPage(DateTime date, int pages) => date.AddMonths(pages);
}
