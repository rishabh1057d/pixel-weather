import ImageIO
import SwiftUI
import UniformTypeIdentifiers

/// Everything one card says and shows at one moment. The app and the widget make it the same way.
/// It is a class because SwiftUI compares the values it is given field by field, and stops the program over the C structure in this one.
final class CardPlan {
    var ask = PixelAsk()
    /// On the left: the temperature with the day's range beside it, what the sky does, and the city.
    var temp = "", high = "", low = "", line = "", city = ""
    /// On the right, under the clock: am or pm, the date, and what is worth knowing now.
    var number = "", half = "", day = "", fact = ""
    /// The time of day it shows, in minutes.
    var minutes = 0
    /// Counted from here, a timer reads as the clock. Nil when the clock stands.
    var clock: Date?
    /// What stands before the timer in the first hour of a 24 hour day, which a timer writes without its hour.
    var lead = ""
    var ink = Color.white, soft = Color.gray, dark = Color.black
    var tall = true, bare = false, clock24 = false

    private static let dates: DateFormatter = {
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX"); f.dateFormat = "EEE d MMM"
        return f
    }()

    /// `look`: an hour of the day to show instead of now.
    /// `sample`: for the list of widgets, a fine day of nowhere in place of a forecast that is not there yet.
    /// `away`: the forecast for the house on the other shore, when that is another city.
    init(_ w: Wishes, forecast: Forecast?, away: Forecast? = nil, at date: Date, look: Double? = nil, tall: Bool, sample: Bool = false) {
        let own = Calendar.current.dateComponents([.hour, .minute], from: date), own24 = Double(own.hour!) + Double(own.minute!) / 60
        var known = forecast?.day(at: date)
        if known == nil && sample {
            let warm: [Double] = [17, 16, 16, 15, 15, 15, 16, 17, 19, 21, 22, 23, 24, 25, 25, 24, 23, 22, 21, 20, 19, 18, 18, 17, 17]
            known = Forecast.Day(temps: warm, codes: Array(repeating: 1, count: 25), sunrise: 6, sunset: 18.5, hour: own24, number: 1)
        }
        let h = min(max(look ?? known?.hour ?? own24, 0), 23.999)
        let d = known ?? Forecast.Day(temps: Array(repeating: 20, count: 25), codes: Array(repeating: 1, count: 25), sunrise: 6, sunset: 18, hour: h, number: Int(floor(date.timeIntervalSince1970 / 86400)))
        func shown(_ celsius: Double) -> Double { w.fahrenheit ? celsius * 9 / 5 + 32 : celsius }
        func degrees(_ v: Double) -> String { "\(Int(shown(v).rounded(.toNearestOrAwayFromZero)))\u{00b0}" }

        withUnsafeMutableBytes(of: &ask.temps) { p in let q = p.bindMemory(to: Double.self); for i in 0..<min(25, d.temps.count) { q[i] = shown(d.temps[i]) } }
        withUnsafeMutableBytes(of: &ask.codes) { p in let q = p.bindMemory(to: Int32.self); for i in 0..<min(25, d.codes.count) { q[i] = Int32(d.codes[i]) } }
        ask.hours = Int32(min(25, d.temps.count))
        ask.sunrise = d.sunrise; ask.sunset = d.sunset; ask.fahrenheit = w.fahrenheit ? 1 : 0
        ask.look = (w.scene == .surprise ? SceneChoice.surprise(day: d.number) : w.scene).number
        ask.tint = w.colours.rawValue
        ask.hour = h
        ask.moon = pixel_moon(date.timeIntervalSince1970)
        ask.south = (w.place?.lat ?? 0) < 0 ? 1 : 0
        ask.waiting = known == nil ? 1 : 0
        ask.clock = -1; ask.clock24 = w.clock24 ? 1 : 0

        ask.extras = Int32((w.couple ? PIXEL_COUPLE : 0) | (w.puppy ? PIXEL_PUPPY : 0) | (w.house ? PIXEL_HOUSE : 0) | (w.stars ? PIXEL_STARS : 0))
        let special = Personal.own.special(on: date)
        ask.special = w.days ? special : 0
        // From a little before sunset there until bedtime, on this card's clock.
        let there = away?.day(at: date), ahead = there.map { $0.hour - (known?.hour ?? own24) } ?? 0, sunset = there?.sunset ?? d.sunset
        ask.awayFrom = min(sunset.isNaN ? 18 : sunset - 0.4, 22) - ahead; ask.awayTo = 23.7 - ahead

        self.tall = tall
        bare = !w.words
        clock24 = w.clock24
        // The numbers are the phone's own time, wherever the city is; another hour goes by five minutes.
        minutes = look == nil ? own.hour! * 60 + own.minute! : Int(h * 12 + 1e-6) * 5
        let hour = minutes / 60, minute = minutes % 60
        number = "\(w.clock24 ? String(format: "%02d", hour) : "\(hour % 12 == 0 ? 12 : hour % 12)"):" + String(format: "%02d", minute)
        half = w.clock24 ? "" : hour < 12 ? "am" : "pm"
        if look == nil {
            clock = Self.start(date, hour: hour, clock24: w.clock24)
            // A timer writes 7:05 where the clock says 07:05.
            if w.clock24 { lead = hour > 9 ? "" : hour > 0 ? "0" : minute < 10 ? "00:0" : "00:" }
        }
        day = Self.dates.string(from: date)
        city = w.place?.name ?? "Tap to choose your city"
        if known != nil {
            temp = degrees(d.temp(at: h))
            let today = d.temps.prefix(24)
            high = degrees(today.max() ?? 0); low = degrees(today.min() ?? 0)
            var words = [CChar](repeating: 0, count: 80)
            _ = pixel_words(&ask, w.clock24 ? 1 : 0, &words, 80)
            line = String(cString: words).replacingOccurrences(of: " am", with: "").replacingOccurrences(of: " pm", with: "")
            // Once it rests at another hour it says how to come back.
            if let look { fact = look == look.rounded() ? "Tap sky to reset" : "" }
            else if let forecast { fact = forecast.fact(at: date, fahrenheit: w.fahrenheit, clock24: w.clock24, sunset: line.hasPrefix("Sunset")) }
            else { fact = "Sunset " + (w.clock24 ? "18:30" : "6:30") }
        } else if w.place != nil { line = "No forecast" }

        // The sun and the moon keep between the words and the clock at its widest, so that no hour makes them jump.
        let long = d.temps.map { degrees($0).count }.max() ?? 3
        ask.wordsRight = Int32(29 + 21 * long); ask.wordsFoot = 70
        ask.numbersLeft = w.clock24 ? 151 : 134; ask.numbersFoot = 93
        if bare { ask.numbersLeft = 276; ask.numbersFoot = 0; ask.wordsRight = 0; ask.wordsFoot = 0 }
        ask.rows = Int32(tall ? PIXEL_TALL : 129)
        ink = Drawing.word(3, &ask); soft = Drawing.word(2, &ask); dark = Drawing.word(0, &ask)
    }

    /// The hour of the day where the city is.
    static func now(_ forecast: Forecast?, _ date: Date) -> Double {
        if let day = forecast?.day(at: date) { return day.hour }
        let own = Calendar.current.dateComponents([.hour, .minute], from: date)
        return Double(own.hour!) + Double(own.minute!) / 60
    }
    /// A timer that began then reads as the time of day.
    static func start(_ date: Date, hour: Int, clock24: Bool) -> Date {
        let midnight = Calendar.current.startOfDay(for: date)
        if clock24 { return midnight }
        return midnight + Double(hour == 0 ? -12 : hour <= 12 ? 0 : 12) * 3600
    }
}

/// One picture: the cells and their inks.
struct Drawing {
    private var cells: [UInt8]
    private var inks = PixelInks()
    private let rows: Int

    init(_ ask: inout PixelAsk, seconds: Double) {
        ask.seconds = seconds
        rows = Int(ask.rows)
        cells = [UInt8](repeating: 0, count: Int(PIXEL_WIDTH) * rows)
        pixel_draw(&ask, &cells, &inks)
    }
    private static func bytes<T>(_ v: T) -> [UInt8] { withUnsafeBytes(of: v) { Array($0) } }
    /// One of the four colours for words, without a picture.
    static func word(_ n: Int, _ ask: inout PixelAsk) -> Color {
        var inks = PixelInks()
        pixel_draw(&ask, nil, &inks)
        let b = bytes(inks.words)
        return Color(.sRGB, red: Double(b[n * 3]) / 255, green: Double(b[n * 3 + 1]) / 255, blue: Double(b[n * 3 + 2]) / 255)
    }
    var image: CGImage? {
        guard let rgb = CGColorSpace(name: CGColorSpace.sRGB), let space = CGColorSpace(indexedBaseSpace: rgb, last: 7, colorTable: Self.bytes(inks.inks)), let data = CGDataProvider(data: Data(cells) as CFData) else { return nil }
        return CGImage(width: Int(PIXEL_WIDTH), height: rows, bitsPerComponent: 8, bitsPerPixel: 8, bytesPerRow: Int(PIXEL_WIDTH), space: space, bitmapInfo: CGBitmapInfo(rawValue: 0), provider: data, decode: nil, shouldInterpolate: false, intent: .defaultIntent)
    }
    /// As a small file, which is how a widget keeps many of them in little memory.
    var file: UIImage? {
        guard let image, let data = CFDataCreateMutable(nil, 0), let to = CGImageDestinationCreateWithData(data, UTType.png.identifier as CFString, 1, nil) else { return nil }
        CGImageDestinationAddImage(to, image, nil)
        return CGImageDestinationFinalize(to) ? UIImage(data: data as Data) : nil
    }
}

private let face = "HedvigLettersSans-Regular"

/// The words over the picture, where the Android widget has them. Lengths are in its cells, which are `cell` points wide.
struct Words: View {
    let plan: CardPlan
    let cell: CGFloat

    var body: some View {
        ZStack(alignment: .topLeading) {
            Color.clear
            if !plan.bare { left; right }
            if plan.tall && !plan.bare { hours }
        }
        .environment(\.locale, Locale(identifier: "en_US"))
        .accessibilityElement(children: .combine)
    }

    /// The temperature, with the day's range beside it, what the sky does, and where.
    @ViewBuilder private var left: some View {
        let digits = plan.clock24 || plan.number.count > 4 ? 4 : 3, begins = (plan.clock24 ? 256 : 239) - CGFloat(digits * 25 + 5), room = begins - 26
        let y: CGFloat = plan.temp.isEmpty ? 18 : 45
        if !plan.temp.isEmpty {
            let beside = 20 + Self.wide(plan.temp, 27) + 5
            text(plan.temp, 27, 20, 18, room)
            Arrow(up: true).at(beside, 18.6, cell, plan)
            text(plan.high, 10.5, beside + 7.5, 18, 32)
            Arrow(up: false).at(beside, 30.6, cell, plan)
            text(plan.low, 10.5, beside + 7.5, 30, 32)
        }
        if !plan.line.isEmpty { text(plan.line, 11.5, 20, y, room) }
        text(plan.city, 11.5, 20, plan.line.isEmpty ? y : y + 14, room)
    }
    /// Under the clock.
    @ViewBuilder private var right: some View {
        if !plan.half.isEmpty { text(plan.half, 10.5, 226, 59 - 0.72 * 10.5, 30, .trailing) }
        text(plan.day, 11.5, 116, 67, 140, .trailing)
        if !plan.fact.isEmpty { text(plan.fact, 11.5, 116, 81, 140, .trailing) }
    }
    /// Under their bars.
    private var hours: some View {
        ForEach([0, 6, 12, 18], id: \.self) { h in
            let s = h == 0 && !plan.clock24 ? "12 am" : Facts.hour(Double(h), plan.clock24), w = Self.wide(s, 9.5)
            text(s, 9.5, max(20, CGFloat(pixel_cell(Double(h))) - w / 2), 271, w + 4, .leading, plan.soft)
        }
    }

    static func wide(_ s: String, _ size: CGFloat) -> CGFloat {
        guard let f = UIFont(name: face, size: 100) else { return CGFloat(s.count) * size * 0.55 }
        return (s as NSString).size(withAttributes: [.font: f]).width * size / 100
    }
    /// `y` is the top of the capitals.
    private func text(_ s: String, _ size: CGFloat, _ x: CGFloat, _ y: CGFloat, _ room: CGFloat, _ side: Alignment = .leading, _ ink: Color? = nil) -> some View {
        Text(s)
            .font(.custom(face, fixedSize: size * cell))
            .lineLimit(1).minimumScaleFactor(0.78)
            .foregroundStyle(ink ?? plan.ink)
            .shadow(color: plan.dark, radius: 1.6 * cell).shadow(color: plan.dark.opacity(0.8), radius: 2.6 * cell)
            .frame(width: room * cell, alignment: side)
            .fixedSize(horizontal: false, vertical: true)
            .alignmentGuide(.top) { $0[.firstTextBaseline] - (y + 0.72 * size) * cell }
            .offset(x: x * cell)
    }
}

/// A small arrow of square cells, like the picture.
private struct Arrow: Shape {
    let up: Bool
    func path(in r: CGRect) -> Path {
        var p = Path()
        let c = r.width / 5
        for i in 0..<6 {
            let q = up ? i : 5 - i, half = CGFloat(q < 3 ? q : 0)
            p.addRect(CGRect(x: (2 - half) * c, y: CGFloat(i) * c, width: (1 + 2 * half) * c, height: c * 1.02))
        }
        return p
    }
    func at(_ x: CGFloat, _ y: CGFloat, _ cell: CGFloat, _ plan: CardPlan) -> some View {
        fill(plan.ink).frame(width: 5 * cell, height: 6 * cell).shadow(color: plan.dark, radius: 1.2 * cell).offset(x: x * cell, y: y * cell)
    }
}

/// The big clock.
struct Clock: View {
    let plan: CardPlan
    let cell: CGFloat
    /// Whether it has to run by itself, as in a widget.
    var alone = true

    var body: some View {
        ZStack(alignment: .topLeading) {
            Color.clear
            if !plan.bare {
                // A hard shadow under the numbers, as in the picture's print.
                number.foregroundStyle(plan.dark).offset(x: 2 * cell, y: 2 * cell)
                number.foregroundStyle(plan.ink)
            }
        }
        .environment(\.locale, Locale(identifier: "en_US"))
    }
    /// It runs as a timer. The timer's seconds, a colon and two digits or 59 cells, lie beyond the edge, and the font leaves them blank.
    @ViewBuilder private var number: some View {
        let font = Font.custom("PixelNumbers-Regular", fixedSize: 50 * cell)
        Group {
            if alone, let clock = plan.clock {
                (Text(plan.lead) + Text(clock, style: .timer)).font(font).lineLimit(1).multilineTextAlignment(.trailing)
                    .frame(width: 300 * cell, height: 41 * cell, alignment: .trailing)
                    .offset(x: 59 * cell)
            } else {
                Text(plan.number).font(font).lineLimit(1).fixedSize()
            }
        }
        .frame(width: 170 * cell, height: 41 * cell, alignment: .trailing)
        .clipped()
        .offset(x: ((plan.clock24 ? 260 : 243) - 170) * cell, y: 18 * cell)
    }
}
