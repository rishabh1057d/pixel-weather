import SwiftUI
import WidgetKit

/// A picture that moves inside a widget, where nothing but a timer's text may.
///
/// The timers are written in a font whose digits are blinds: a full square for one second out of five, empty for the
/// other four. Used as a mask, such a timer shows what is behind it for that second. Every picture lies over the one
/// before it and has a timer that starts a little later, so they appear one after another. The idea is Bryce
/// Bostwick's (github.com/brycebostwick/WidgetAnimation).
struct MovingPicture: View {
    static let seconds = 5
    /// The loop, `rate` pictures for each second.
    let pictures: [UIImage]
    let rate: Int
    /// Any moment that has passed. All timers count from it.
    let start: Date
    let size: CGSize

    /// Draws the loop. The scene starts over after a little less than five seconds and is played that much slower.
    static func draw(_ plan: CardPlan, rate: Int) -> [UIImage] {
        var ask = plan.ask
        let n = seconds * rate
        return (0..<n).compactMap { i in autoreleasepool { Drawing(&ask, seconds: Double(i) * PIXEL_LOOP / Double(n)).file } }
    }
    /// A whole multiple of the loop, a minute or so back.
    static func start(before date: Date) -> Date {
        let loop = Double(seconds)
        return Date(timeIntervalSinceReferenceDate: (date.timeIntervalSinceReferenceDate / loop).rounded(.down) * loop - 60)
    }

    var body: some View {
        ZStack {
            if pictures.count == Self.seconds * rate {
                still(0)
                ForEach(0..<Self.seconds, id: \.self) { second in
                    ZStack {
                        still(second * rate)
                        ForEach(1..<max(rate, 2), id: \.self) { i in
                            if i < rate {
                                still(second * rate + i).mask(Blind(opens: start + Double(second) + Double(i) / Double(rate), size: size))
                            }
                        }
                    }
                    // The whole second goes away at once, so that the next one is not hidden by it.
                    .mask(Blind(opens: start + Double(second), size: size))
                }
            } else if !pictures.isEmpty { still(0) }
        }
        .frame(width: size.width, height: size.height)
        .clipped()
        .accessibilityHidden(true)
    }

    @ViewBuilder private func still(_ i: Int) -> some View {
        let image = Image(uiImage: pictures[i]).interpolation(.none).resizable()
        // Home screens that tint their widgets keep the picture's own colours.
        if #available(iOS 18.0, *) {
            image.widgetAccentedRenderingMode(.fullColor).scaledToFill().frame(width: size.width, height: size.height).clipped()
        } else {
            image.scaledToFill().frame(width: size.width, height: size.height).clipped()
        }
    }
}

/// Open for a second from `opens` on, and again every five seconds.
struct Blind: View {
    let opens: Date
    let size: CGSize

    var body: some View {
        let side = max(size.width, size.height)
        // Room for nine characters, of which only the last one, the seconds, lies over the picture.
        Text(opens, style: .timer)
            .font(.custom("PixelBlinds-Regular", fixedSize: side))
            .lineLimit(1)
            .multilineTextAlignment(.trailing)
            .environment(\.locale, Locale(identifier: "en_US"))
            .frame(width: side * 9, height: side, alignment: .trailing)
            .offset(x: -side * 4)
            .frame(width: size.width, height: size.height)
            .clipped()
    }
}
