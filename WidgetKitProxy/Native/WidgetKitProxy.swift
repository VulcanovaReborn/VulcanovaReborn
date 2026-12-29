import Foundation
import WidgetKit

@objc(WidgetKitProxy)
public class WidgetKitProxyClient: NSObject {
    @objc public func reloadAllTimelines() {
        WidgetCenter.shared.reloadAllTimelines()
    }
}
