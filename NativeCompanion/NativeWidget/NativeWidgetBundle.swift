//
//  NativeWidgetBundle.swift
//  NativeWidget
//
//  Created by Piotr Romanowski on 22/07/2023.
//

import WidgetKit
import SwiftUI

@main
struct WidgetLauncher {
    static func main() {
        if #available(iOSApplicationExtension 16.0, *) {
            WidgetsBundle16.main()
        } else {
            WidgetsBundle15.main()
        }
    }
}

extension View {
    @ViewBuilder
    func widgetBackground() -> some View {
        if #available(iOSApplicationExtension 17.0, *) {
            containerBackground(.background, for: .widget)
        } else {
            self
        }
    }
}

struct WidgetsBundle15 : WidgetBundle {
    var body: some Widget {
        AttendanceWidget()
        TimetableWidget()
    }
}

@available(iOSApplicationExtension 16.0, *)
struct WidgetsBundle16 : WidgetBundle {
    var body: some Widget {
        AttendanceWidget()
        TimetableWidget()
        LessonsNowWidget()
    }
}
