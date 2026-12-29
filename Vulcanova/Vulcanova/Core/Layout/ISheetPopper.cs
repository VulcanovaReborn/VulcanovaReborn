using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace Vulcanova.Core.Layout;

public interface ISheetPopper
{
    event EventHandler<SheetEventArgs> SheetWillDisappear;
    event EventHandler<SheetEventArgs> SheetDisappeared;

    Page DisplayedSheet { get; }

    void PushSheet(Page page);
    void PopSheet();
    Task PopSheetAsync();
}

public class SheetEventArgs
{
    public Page Sheet { get; }

    public SheetEventArgs(Page sheet) => Sheet = sheet;
}
