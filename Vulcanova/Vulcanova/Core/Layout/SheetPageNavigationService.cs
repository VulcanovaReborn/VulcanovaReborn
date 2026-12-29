using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Prism.Common;
using Prism.Events;
using Prism.Ioc;
using Prism.Navigation;

namespace Vulcanova.Core.Layout;

public class SheetPageNavigationService : PageNavigationService
{
    private readonly ISheetPopper _popper;

    public static PageNavigationSource PageNavigationSource { get; private set; } = PageNavigationSource.Device;

    public SheetPageNavigationService(
        IContainerProvider container,
        IWindowManager windowManager,
        IEventAggregator eventAggregator,
        IPageAccessor pageAccessor,
        ISheetPopper popper = null)
        : base(container, windowManager, eventAggregator, pageAccessor)
    {
        _popper = popper;
    }

    protected override async Task DoPush(
        Page currentPage,
        Page page,
        bool? useModalNavigation,
        bool? animated,
        bool insertBeforeLast = false,
        int navigationOffset = 0)
    {
        if (page is SheetPage && _popper != null)
        {
            _popper.PushSheet(page);
            return;
        }

        if (_popper?.DisplayedSheet != null && ReferenceEquals(currentPage, _popper.DisplayedSheet))
        {
            await _popper.PopSheetAsync();
            var hostPage = Application.Current?.Windows.FirstOrDefault()?.Page ?? currentPage;
            await MainThread.InvokeOnMainThreadAsync(() =>
                base.DoPush(hostPage, page, useModalNavigation, animated, insertBeforeLast, navigationOffset));
            return;
        }

        await base.DoPush(currentPage, page, useModalNavigation, animated, insertBeforeLast, navigationOffset);
    }

    protected override Task<Page> DoPop(INavigation navigation, bool useModalNavigation, bool animated)
    {
        if (_popper?.DisplayedSheet != null && ReferenceEquals(_pageAccessor.Page, _popper.DisplayedSheet))
        {
            var sheet = _popper.DisplayedSheet;
            _popper.PopSheet();
            return Task.FromResult(sheet);
        }

        return base.DoPop(navigation, useModalNavigation, animated);
    }
}
