import ImageIO
import SwiftUI
import UniformTypeIdentifiers

/// Everything one card says and shows at one moment. The app and the widget make it the same way.
/// It is a class because SwiftUI compares the values it is given field by field, and stops the program over the C structure in this one.
final class CardPlan {
    var ask = PixelAsk()
    var hello = "", name = "", number = "", line = "", more = ""
    /// Counted from here, a timer reads as the clock. Nil when the number does not run.
    var clock: Date?
    /// What stands before the timer in the first hour of a 24 hour day, which a timer writes without its hour.
    var lead = ""
    var ink = Color.white, dark = Color.black
    /// How large the number is, and whether the card is a low one, which has room for less.
    var scale: CGFloat = 1, low = false, bare = false

    /// `look`: an hour of the day to show instead of now.
    /// `sample`: for the list of widgets, a fine day of nowhere in place of a forecast that is not there yet.
    init(_ w: Wishes, forecast: Forecast?, at date: Date, look: Double? = nil, tall: Bool, sample: Bool = false) {
        let calendar = Calendar.current, own = calendar.dateComponents([.hour, .minute], from: date)
        var day = forecast?.day(at: date)
        if day == nil && sample {
            let warm: [Double] = [17, 16, 16, 15, 15, 15, 16, 17, 19, 21, 22, 23, 24, 25, 25, 24, 23, 22, 21, 20, 19, 18, 18, 17, 17]
            day = Forecast.Day(temps: warm, codes: Array(repeating: 1, count: 25), sunrise: 6, sunset: 18.5, hour: Double(own.hour!) + Double(own.minute!) / 60, number: 1)
        }
        let h = look ?? day?.hour ?? Double(own.hour!) + Double(own.minute!) / 60
        let d = day ?? Forecast.Day(temps: Array(repeating: 20, count: 25), codes: Array(repeating: 1, count: 25), sunrise: 6, sunset: 18, hour: h, number: 0)
        func shown(_ celsius: Double) -> Double { w.fahrenheit ? celsius * 9 / 5 + 32 : celsius }

        withUnsafeMutableBytes(of: &ask.temps) { p in let q = p.bindMemory(to: Double.self); for i in 0..<min(25, d.temps.count) { q[i] = shown(d.temps[i]) } }
        withUnsafeMutableBytes(of: &ask.codes) { p in let q = p.bindMemory(to: Int32.self); for i in 0..<min(25, d.codes.count) { q[i] = Int32(d.codes[i]) } }
        ask.hours = Int32(min(25, d.temps.count))
        ask.sunrise = d.sunrise; ask.sunset = d.sunset; ask.fahrenheit = w.fahrenheit ? 1 : 0
        let scene = w.scene == .surprise ? SceneChoice.surprise(code: d.code(at: h), hour: h, sunrise: d.sunrise.isNaN ? 6 : d.sunrise, sunset: d.sunset.isNaN ? 18 : d.sunset, day: d.number) : w.scene
        ask.look = scene.number
        ask.tint = w.colours.rawValue
        ask.hour = min(max(h, 0), 23.999)
        ask.moon = pixel_moon(date.timeIntervalSince1970)
        ask.south = (w.place?.lat ?? 0) < 0 ? 1 : 0
        ask.waiting = day == nil ? 1 : 0

        low = !tall
        scale = tall ? 1 : 0.74
        bare = w.amount == .none
        // The words on the left.
        name = w.name.trimmingCharacters(in: .whitespacesAndNewlines)
        if look != nil {
            hello = "Looking at"
            name = Self.hour(h, w.clock24)
        } else {
            hello = Self.greeting(own.hour!) + (name.isEmpty ? "" : ",")
        }
        // The number on the right, and the line under it.
        let warm = Int(shown(d.temp(at: h)).rounded(.toNearestOrAwayFromZero))
        var words = [CChar](repeating: 0, count: 80)
        _ = pixel_words(&ask, w.clock24 ? 1 : 0, &words, 80)
        let sky = String(cString: words)
        if w.big == .time {
            let hour = look.map { Int($0.rounded()) % 24 } ?? own.hour!, minute = look == nil ? own.minute! : 0
            number = "\(w.clock24 ? hour : hour % 12 == 0 ? 12 : hour % 12):" + String(format: "%02d", minute)
            if look == nil {
                clock = Self.start(date, hour: hour, clock24: w.clock24)
                if w.clock24 && hour == 0 { lead = minute < 10 ? "0:0" : "0:" }
            }
            line = day == nil ? "" : "\(warm)\u{00b0}  " + sky
        } else {
            number = day == nil ? "" : "\(warm)\u{00b0}"
            line = day == nil ? "" : sky
        }
        if day == nil { line = w.place == nil ? "Choose a city" : "Waiting for the weather" }
        if low && day != nil && w.big == .time { line = "\(warm)\u{00b0}" }
        if w.amount == .more, tall, let place = w.place, look == nil {
            more = place.name
            if day != nil, let high = d.temps.prefix(24).max(), let low = d.temps.prefix(24).min() { more += "  \u{2191}\(Int(shown(high).rounded()))\u{00b0} \u{2193}\(Int(shown(low).rounded()))\u{00b0}" }
        }

        let wide = number.reduce(0) { $0 + ($1 == ":" ? 9 : $1 == "\u{00b0}" ? 15 : $1 == "-" ? 18 : 25) }
        ask.numbersLeft = Int32(258 - Double(wide) * scale)
        ask.numbersFoot = tall ? 80 : 66
        ask.wordsRight = Int32(min(Int(ask.numbersLeft) - 24, max(name.count * 9, hello.count * (name.isEmpty ? 8 : 6), more.count * 5) + 24))
        ask.wordsFoot = more.isEmpty ? 54 : 70
        if bare { ask.numbersLeft = 276; ask.numbersFoot = 0; ask.wordsRight = 0; ask.wordsFoot = 0 }
        ask.rows = Int32(tall ? PIXEL_TALL : 129)
        ink = Drawing.word(3, &ask); dark = Drawing.word(0, &ask)
    }

    /// The hour of the day where the city is.
    static func now(_ forecast: Forecast?, _ date: Date) -> Double {
        if let day = forecast?.day(at: date) { return day.hour }
        let own = Calendar.current.dateComponents([.hour, .minute], from: date)
        return Double(own.hour!) + Double(own.minute!) / 60
    }

    static func greeting(_ hour: Int) -> String {
        switch hour { case 5..<12: return "Good morning"; case 12..<17: return "Good afternoon"; case 17..<22: return "Good evening"; default: return "Good night" }
    }
    static func hour(_ h: Double, _ clock24: Bool) -> String {
        let n = Int(h.rounded()) % 24
        if clock24 { return String(format: "%02d:00", n) }
        return n == 0 ? "Midnight" : n == 12 ? "Noon" : n < 12 ? "\(n) am" : "\(n - 12) pm"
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

/// The words over the picture. Lengths are in its cells, which are `cell` points wide.
struct Words: View {
    let plan: CardPlan
    let cell: CGFloat
    /// Whether the clock has to run by itself, as in a widget.
    var alone = true

    var body: some View {
        let left = CGFloat(plan.low ? 18 : 20), room = CGFloat(plan.ask.numbersLeft) - 26
        ZStack(alignment: .topLeading) {
            Color.clear
            if !plan.bare { words(left, room) }
        }
        .environment(\.locale, Locale(identifier: "en_US"))
        .accessibilityElement(children: .combine)
    }

    @ViewBuilder private func words(_ left: CGFloat, _ room: CGFloat) -> some View {
            if plan.name.isEmpty {
                text(plan.hello, plan.low ? 11.5 : 14, room).at(left, plan.low ? 27 : 34, cell)
            } else if plan.low {
                text(plan.hello, 9.5, room).at(left, 24, cell)
                text(plan.name, 13.5, room).at(left, 38.5, cell)
            } else {
                text(plan.hello, 11.5, room).at(left, 28, cell)
                text(plan.name, 18, room).at(left, 47.5, cell)
            }
            if !plan.more.isEmpty { text(plan.more, 10.5, 150).at(left, 63, cell) }
            text(plan.line, 11.5, 236, .trailing).at(20, plan.low ? 60 : 76, cell)
            // A hard shadow under the numbers, as in the picture's print.
            number.foregroundStyle(plan.dark).offset(x: 2 * cell, y: 2 * cell)
            number.foregroundStyle(plan.ink)
    }

    private func text(_ s: String, _ size: CGFloat, _ room: CGFloat, _ side: Alignment = .leading) -> some View {
        Text(s)
            .font(.custom("HedvigLettersSans-Regular", fixedSize: size * cell))
            .lineLimit(1).minimumScaleFactor(0.6)
            .foregroundStyle(plan.ink)
            .shadow(color: plan.dark, radius: 1.6 * cell).shadow(color: plan.dark.opacity(0.8), radius: 2.6 * cell)
            .frame(width: room * cell, alignment: side)
            .fixedSize(horizontal: false, vertical: true)
    }
    /// The clock runs by itself, as a timer. Its seconds, a colon and two digits or 59 cells, lie beyond the edge, and the font leaves them blank.
    @ViewBuilder private var number: some View {
        let unit = cell * plan.scale
        let font = Font.custom("PixelNumbers-Regular", fixedSize: 50 * unit)
        Group {
            if alone, let clock = plan.clock {
                (Text(plan.lead) + Text(clock, style: .timer)).font(font).lineLimit(1).multilineTextAlignment(.trailing)
                    .frame(width: 300 * unit, height: 41 * unit, alignment: .trailing)
                    .offset(x: 59 * unit)
            } else {
                Text(plan.number).font(font).lineLimit(1).fixedSize()
            }
        }
        .frame(width: 170 * unit, height: 41 * unit, alignment: .trailing)
        .clipped()
        .offset(x: 260 * cell - 170 * unit, y: 18 * cell)
    }
}

private extension View {
    /// With its baseline at `y`.
    func at(_ x: CGFloat, _ y: CGFloat, _ cell: CGFloat) -> some View {
        alignmentGuide(.top) { $0[.firstTextBaseline] - y * cell }.offset(x: x * cell)
    }
}
