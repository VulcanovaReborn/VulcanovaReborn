//
//  LessonsNowWidget.swift
//  NativeWidgetExtension
//
//  Created by Piotr Romanowski on 05/02/2024.
//

import WidgetKit
import SwiftUI

@available(iOSApplicationExtension 16.0, *)
struct LessonsNowWidgetView : View {
    
    @Environment(\.widgetFamily) var family
    
    let entry: LessonsNowState
    
    var body: some View {
        content
            .widgetURL(URL(string: "widget-deeplink://timetable"))
            .widgetBackground()
    }
    
    @ViewBuilder
    private var content: some View {
        switch family {
        case .accessoryInline: inlineView
        case .accessoryCircular: circularView
        default: rectangularView
        }
    }
    
    private var nextLesson: LessonsNowState.Lesson? {
        entry.futureLesson ?? entry.currentLesson
    }
    
    @ViewBuilder
    private var inlineView: some View {
        if let lesson = nextLesson {
            Label([lesson.start, lesson.name, lesson.classRoom].compactMap { $0 }.joined(separator: " "),
                  systemImage: "graduationcap.fill")
        } else if entry.timetableState == .lessonsOver {
            Label("That's it for today", systemImage: "graduationcap.fill")
        } else if entry.timetableState == .noLessonsThatDay {
            Label("Nothing today", systemImage: "graduationcap.fill")
        } else {
            Label("No data", systemImage: "graduationcap.fill")
        }
    }
    
    private var circularView: some View {
        ZStack {
            AccessoryWidgetBackground()
            VStack(spacing: 0) {
                Image(systemName: "graduationcap.fill").font(.caption2)
                Text(verbatim: nextLesson?.start ?? "–").font(.system(.body, design: .rounded)).bold()
                if let classRoom = nextLesson?.classRoom {
                    Text(classRoom).font(.caption2)
                }
            }
            .lineLimit(1)
            .minimumScaleFactor(0.6)
            .padding(6)
        }
    }
    
    private var rectangularView: some View {
        ZStack {
            VStack(alignment: .leading) {
                HStack(spacing: 4) {
                    Image(systemName: "graduationcap.fill").imageScale(.small)
                    Text("Lessons").font(.caption.smallCaps())
                }
                if entry.timetableState == .lessonsOver {
                    Text("That's it for today").font(.subheadline)
                } else if entry.timetableState == .noLessonsThatDay {
                    Text("Nothing today").font(.subheadline)
                } else if entry.timetableState == .missingData {
                    Text("Refresh data in app").font(.subheadline)
                } else if entry.timetableState == .noData {
                    Text("Add account in app").font(.subheadline)
                } else {
                    if let currentLesson = entry.currentLesson, let futureLesson = entry.futureLesson {
                        LessonView(lesson: currentLesson)
                        LessonView(lesson: futureLesson, font: .footnote)
                    } else {
                        if let lessonToDisplay = entry.currentLesson ?? entry.futureLesson {
                            LessonView(lesson: lessonToDisplay)
                        }
                    }
                }
            }.padding(4)
            
        }
    }
    
    struct LessonView : View {
        let lesson: LessonsNowState.Lesson
        var font: Font = .subheadline
        
        var body: some View {
            HStack {
                Text("\(lesson.start) \(lesson.name)").font(font).lineLimit(1)
                if let classRoom = lesson.classRoom {
                    Text(classRoom).font(font).lineLimit(1)
                }
            }
        }
    }
}

let lessonStateSample = LessonsNowState(date: Date(), currentLesson: LessonsNowState.Lesson(no: 1, name: "Język polski", classRoom: "22", start: "7:30"), futureLesson: LessonsNowState.Lesson(no: 1, name: "Matematyka", classRoom: "22", start: "8:20"))

struct LessonsNowTimelineProvider: TimelineProvider {
    
    typealias Entry = LessonsNowState
    
    func placeholder(in context: Context) -> LessonsNowState {
        lessonStateSample
    }
    
    func getSnapshot(in context: Context, completion: @escaping (LessonsNowState) -> ()) {
        let entry = lessonStateSample
        completion(entry)
    }
    
    func getTimeline(in context: Context, completion: @escaping (Timeline<LessonsNowState>) -> ()) {
        let entries = getEntries()
        let currentDate = Date()
        let midnight = Calendar.current.startOfDay(for: currentDate)
        let nextMidnight = Calendar.current.date(byAdding: .day, value: 1, to: midnight)!
        
        let timeline = Timeline(entries: entries, policy: .after(nextMidnight))
        completion(timeline)
    }
    
    private func getEntries() -> [LessonsNowState] {
        var entries: [LessonsNowState] = []
        
        let jsonData = readTimetableData()
        
        guard let jsonData = jsonData else {
            return [LessonsNowState.empty(date: Date(), state: .noData)]
        }
        
        guard let dayGroup = jsonData.first(where: {Calendar.current.isDate(Date(), equalTo: $0.key, toGranularity: .day)}) else {
            return [LessonsNowState.empty(date: Date(), state: .missingData)]
        }
        
        let date = dayGroup.key;
        
        // red is for lessons not happening
        let lessonsHappening = dayGroup.value.filter { $0.displayColor != .red }
        
        let sortedLessons = lessonsHappening.sorted {
            $0.start < $1.start
        }
        let lessonsInDay = lessonsHappening.count
        
        if lessonsInDay == 0 {
            entries.append(LessonsNowState.empty(date: date, state: .noLessonsThatDay))
            
            return entries
        }
        
        let startOfDay = Calendar.current.startOfDay(for: Date())
        
        entries.append(LessonsNowState(date: startOfDay, currentLesson: nil, futureLesson: LessonsNowState.Lesson.fromTimetableLesson(lesson: sortedLessons[0])))
        
        for i in 0...(lessonsInDay - 1) {
            let currentLesson = sortedLessons[i]
            let futureLesson = lessonsInDay - i >= 2 ? LessonsNowState.Lesson.fromTimetableLesson(lesson: sortedLessons[i + 1]) : nil
            
            entries.append(LessonsNowState(date: currentLesson.start,
                                           currentLesson: LessonsNowState.Lesson.fromTimetableLesson(lesson: currentLesson),
                                              futureLesson: futureLesson))
        }
        
        if let lastLessonInDay = sortedLessons.last {
            entries.append(LessonsNowState.empty(date: lastLessonInDay.end, state: .lessonsOver))
        }
        
        return entries
    }
}

struct LessonsNowState: TimelineEntry {
    let date: Date
    
    let currentLesson: Lesson?
    let futureLesson: Lesson?
    var timetableState: TimetableState = .normal
    
    struct Lesson: Hashable {
        let no: Int
        let name: String
        let classRoom: String?
        let start: String
        
        static let timeFormatter: DateFormatter = {
            let formatter = DateFormatter()
            formatter.timeStyle = .short
            return formatter
        }()
        
        static func fromTimetableLesson(lesson: TimetableDataLesson) -> Lesson {
            return Lesson(no: lesson.no, name: lesson.subjectName, classRoom: lesson.roomName, start: timeFormatter.string(from: lesson.start))
        }
    }
    
    static func empty(date: Date, state: TimetableState) -> LessonsNowState {
        LessonsNowState(date: date, currentLesson: nil, futureLesson: nil, timetableState: state)
    }
    
    enum TimetableState {
        case normal
        case noLessonsThatDay
        case lessonsOver
        case missingData
        case noData
    }
}

@available(iOSApplicationExtension 16.0, *)
struct LessonsNowWidget: Widget {
    let kind: String = "LessonsNowWidget"
    
    var body: some WidgetConfiguration {
        StaticConfiguration(
            kind: kind,
            provider: LessonsNowTimelineProvider()
        ) { entry in
            LessonsNowWidgetView(entry: entry)
        }
        .configurationDisplayName("Lessons now")
        .description("Current and upcoming lesson at a glance")
        .supportedFamilies([
            .accessoryRectangular,
            .accessoryCircular,
            .accessoryInline
        ])
    }
}

@available(iOSApplicationExtension 16.0, *)
struct LessonsNowWidget_Previews: PreviewProvider {
    static var previews: some View {
        LessonsNowWidgetView(entry: lessonStateSample)
            .previewContext(WidgetPreviewContext(family: .accessoryRectangular))
    }
}
