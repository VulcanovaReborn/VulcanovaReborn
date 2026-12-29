//
//  NativeWidget.swift
//  NativeWidget
//
//  Created by Piotr Romanowski on 22/07/2023.
//

import WidgetKit
import SwiftUI

struct AttendanceReport: Codable {
    let totalPercentage: Float?
}

struct AttendanceTimelineProvider: TimelineProvider {
    func placeholder(in context: Context) -> AttendanceEntry {
        AttendanceEntry(date: Date(), totalPercentage: 78.88)
    }

    func getSnapshot(in context: Context, completion: @escaping (AttendanceEntry) -> ()) {
        let entry = AttendanceEntry(date: Date(), totalPercentage: 78.88)
        completion(entry)
    }

    func getTimeline(in context: Context, completion: @escaping (Timeline<AttendanceEntry>) -> ()) {
        var entries: [AttendanceEntry] = []
        
        let jsonData = readWidgetData(fileName: "attendance-stats.json", defaultValue: AttendanceReport(totalPercentage: nil));
        
        entries.append(AttendanceEntry(date: Date(), totalPercentage: jsonData.totalPercentage))
        
        let timeline = Timeline(entries: entries, policy: .atEnd)
        completion(timeline)
    }
}

struct AttendanceEntry: TimelineEntry {
    let date: Date
    let totalPercentage: Float?
}

struct AttendanceWidgetEntryView : View {
    @Environment(\.widgetFamily) var family

    var entry: AttendanceTimelineProvider.Entry

    var body: some View {
        content
            .widgetURL(URL(string: "widget-deeplink://attendance"))
            .widgetBackground()
    }

    @ViewBuilder
    private var content: some View {
        if #available(iOSApplicationExtension 16.0, *), family == .accessoryCircular {
            AttendanceCircularView(totalPercentage: entry.totalPercentage)
        } else if #available(iOSApplicationExtension 16.0, *), family == .accessoryInline {
            Label(formattedPercentage(fractionDigits: 1) ?? NSLocalizedString("No data", comment: ""),
                  systemImage: "checkmark.circle")
        } else {
            homeScreenView
        }
    }

    private func formattedPercentage(fractionDigits: Int) -> String? {
        entry.totalPercentage.map { String(format: "%.\(fractionDigits)f%%", $0) }
    }

    private var homeScreenView: some View {
        VStack(alignment: .trailing) {
                Spacer()
            HStack() {
                Spacer()
                VStack(alignment: .trailing) {
                    Text("Attendance")
                    
                    if let totalPercentage = entry.totalPercentage {
                        Text(String(format: "%.2f%%", totalPercentage)).font(.headline)
                    } else {
                        Text("No data").font(.headline)
                    }
                }.padding(10)
            }
        }.padding(.leading)
    }
}

@available(iOSApplicationExtension 16.0, *)
struct AttendanceCircularView : View {
    let totalPercentage: Float?

    var body: some View {
        Gauge(value: Double(totalPercentage ?? 0), in: 0...100) {
            Image(systemName: "checkmark")
        } currentValueLabel: {
            if let totalPercentage = totalPercentage {
                Text(String(format: "%.0f%%", totalPercentage))
            } else {
                Text(verbatim: "–")
            }
        }
        .gaugeStyle(.accessoryCircular)
    }
}

struct AttendanceWidget: Widget {
    let kind: String = "AttendanceWidget"

    private var supportedFamilies: [WidgetFamily] {
        if #available(iOSApplicationExtension 16.0, *) {
            return [.systemSmall, .accessoryCircular, .accessoryInline]
        }

        return [.systemSmall]
    }

    var body: some WidgetConfiguration {
        StaticConfiguration(kind: kind, provider: AttendanceTimelineProvider()) { entry in
            AttendanceWidgetEntryView(entry: entry)
        }
        .supportedFamilies(supportedFamilies)
        .configurationDisplayName("Attendance")
        .description("Overall attendance")
        .contentMarginsDisabled()
    }
}

struct AttendanceWidget_Previews: PreviewProvider {
    static var previews: some View {
        AttendanceWidgetEntryView(entry: AttendanceEntry(date: Date(), totalPercentage: 78.88))
            .previewContext(WidgetPreviewContext(family: .systemSmall))
    }
}
