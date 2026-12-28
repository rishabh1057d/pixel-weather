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
    /// The loop begins anew at `date`; its timers began a minute before.
    static func start(beginning date: Date) -> Date { date - 60 }
    /// A whole multiple of the loop, a minute or so back.
    static func start(before date: Date) -> Date {
        let loop = Double(seconds)
        return Date(timeIntervalSinceReferenceDate: (date.timeIntervalSinceReferenceDate / loop).rounded(.down) * loop - 60)
    }

    var body: some View {
        ZStack {
            if pictures.count == Self.seconds * rate {
                Still(picture: pictures[0], size: size)
                ForEach(0..<Self.seconds, id: \.self) { second in
                    ZStack {
                        Still(picture: pictures[second * rate], size: size)
                        ForEach(1..<max(rate, 2), id: \.self) { i in
                            if i < rate {
                                Still(picture: pictures[second * rate + i], size: size).mask(Blind(opens: start + Double(second) + Double(i) / Double(rate), size: size))
                            }
                        }
                    }
                    // The whole second goes away at once, so that the next one is not hidden by it.
                    .mask(Blind(opens: start + Double(second), size: size))
                }
            } else if let one = pictures.first { Still(picture: one, size: size) }
        }
        .frame(width: size.width, height: size.height)
        .clipped()
        .accessibilityHidden(true)
    }
}

struct Still: View {
    let picture: UIImage
    let size: CGSize

    @ViewBuilder var body: some View {
        let image = Image(uiImage: picture).interpolation(.none).resizable()
        // Home screens that tint their widgets keep the picture's own colours.
        if #available(iOS 18.0, *) {
            image.widgetAccentedRenderingMode(.fullColor).scaledToFill().frame(width: size.width, height: size.height).clipped()
        } else {
            image.scaledToFill().frame(width: size.width, height: size.height).clipped()
        }
    }
}

/// The way from one hour of the day to another, played once: the sun goes down, the moon comes up, and the clock runs along.
///
/// Every picture appears at its time and stays, over the one before it; at the end all of them go away together, and what
/// lies under them is seen. That takes two more fonts, see `Once` and tools/fonts.py.
struct Glide: View {
    static let rate = 12, count = 26
    let pictures: [UIImage]
    let begins: Date
    let size: CGSize

    static var lasts: Double { Double(count) / Double(rate) }
    /// `from` and `to` are hours of the day, `since` and `till` what the clock says there, in minutes.
    static func draw(_ plan: CardPlan, from: Double, to: Double, since: Int, till: Int) -> [UIImage] {
        var ask = plan.ask
        return (0..<count).compactMap { i in autoreleasepool {
            let f = Double(i) / Double(count), k = f * f * (3 - 2 * f)
            ask.hour = from + (to - from) * k
            ask.clock = plan.bare ? -1 : Int32((Double(since) + Double(till - since) * k).rounded())
            // The water runs on into the loop, which starts when this ends.
            let left = Double(count - i) / Double(rate) * PIXEL_LOOP / Double(MovingPicture.seconds)
            return Drawing(&ask, seconds: PIXEL_LOOP - left).file
        } }
    }

    var body: some View {
        ZStack {
            ForEach(pictures.indices, id: \.self) { i in
                if i == 0 { Still(picture: pictures[0], size: size) }
                else { Still(picture: pictures[i], size: size).mask(Once(at: begins + Double(i) / Double(Self.rate), opens: true, size: size)) }
            }
        }
        .mask(Once(at: begins + Self.lasts, opens: false, size: size))
        .frame(width: size.width, height: size.height)
        .clipped()
        .accessibilityHidden(true)
    }
}

/// Opens at a moment and stays open, or closes and stays closed. The timer reads 59:59 before it and 1:00:00 from then on.
struct Once: View {
    let at: Date
    let opens: Bool
    let size: CGSize
    var body: some View { Shutter(timer: at - 3600, font: opens ? "PixelOnce-Regular" : "PixelUntil-Regular", size: size) }
}
/// Open for a second from `opens` on, and again every five seconds.
struct Blind: View {
    let opens: Date
    let size: CGSize
    var body: some View { Shutter(timer: opens, font: "PixelBlinds-Regular", size: size) }
}

/// A timer's last digit over the whole picture, for use as a mask.
private struct Shutter: View {
    let timer: Date
    let font: String
    let size: CGSize

    var body: some View {
        let side = max(size.width, size.height)
        // Room for nine characters, of which only the last one, the seconds, lies over the picture.
        Text(timer, style: .timer)
            .font(.custom(font, fixedSize: side))
            .lineLimit(1)
            .multilineTextAlignment(.trailing)
            .environment(\.locale, Locale(identifier: "en_US"))
            .frame(width: side * 9, height: side, alignment: .trailing)
            .offset(x: -side * 4)
            .frame(width: size.width, height: size.height)
            .clipped()
    }
}
