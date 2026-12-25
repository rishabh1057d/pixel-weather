import SwiftUI
import WidgetKit

struct Moment: TimelineEntry { let date: Date }

struct Moments: TimelineProvider {
    func placeholder(in context: Context) -> Moment { Moment(date: Date()) }
    func getSnapshot(in context: Context, completion: @escaping (Moment) -> Void) { completion(Moment(date: Date())) }
    func getTimeline(in context: Context, completion: @escaping (Timeline<Moment>) -> Void) {
        let now = Date()
        completion(Timeline(entries: [Moment(date: now)], policy: .after(now + 30 * 60)))
    }
}

struct Card: View {
    let rate: Int
    let entry: Moment

    var body: some View {
        GeometryReader { g in
            ZStack(alignment: .topLeading) {
                MovingPicture(rate: rate, start: Moment.start(before: entry.date), size: g.size)
                // The clock keeps time by itself.
                Text(Moment.midnight(entry.date), style: .timer)
                    .font(.system(size: 22, weight: .medium, design: .rounded))
                    .monospacedDigit()
                    .foregroundStyle(Color(red: 1, green: 0.93, blue: 0.75))
                    .padding(16)
            }
        }
        .containerBackground(Color(red: 0.03, green: 0.09, blue: 0.16), for: .widget)
    }
}

extension Moment {
    /// A whole multiple of the loop, a minute or so back.
    static func start(before date: Date) -> Date {
        let loop = Double(MovingPicture.seconds)
        return Date(timeIntervalSinceReferenceDate: (date.timeIntervalSinceReferenceDate / loop).rounded(.down) * loop - 60)
    }
    /// Counted from midnight, a timer is a clock with seconds.
    static func midnight(_ date: Date) -> Date { Calendar.current.startOfDay(for: date) }
}

struct SmoothWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "smooth", provider: Moments()) { Card(rate: 8, entry: $0) }
            .configurationDisplayName("Test A: smooth")
            .description("Eight pictures a second.")
            .supportedFamilies([.systemSmall, .systemMedium, .systemLarge])
            .contentMarginsDisabled()
    }
}

struct LightWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "light", provider: Moments()) { Card(rate: 4, entry: $0) }
            .configurationDisplayName("Test B: light")
            .description("Four pictures a second.")
            .supportedFamilies([.systemSmall, .systemMedium, .systemLarge])
            .contentMarginsDisabled()
    }
}

@main
struct PixelWidgets: WidgetBundle {
    var body: some Widget {
        SmoothWidget()
        LightWidget()
    }
}
