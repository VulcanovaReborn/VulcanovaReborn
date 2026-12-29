using Foundation;

namespace WidgetKitProxyBinding;

[BaseType(typeof(NSObject))]
interface WidgetKitProxy
{
    [Export("reloadAllTimelines")]
    void ReloadAllTimelines();
}
