import Foundation

/// The one line that says what is worth knowing now. The same as src/Facts.cs, which the other phones and the PCs use.
enum Facts {
    enum Sky { case other, fog, rain, snow, storm
        init(code: Int) {
            switch code {
            case 95...: self = .storm
            case 85...: self = .snow
            case 80...: self = .rain
            case 71...: self = .snow
            case 51...: self = .rain
            case 45...: self = .fog
            default: self = .other
            }
        }
        var wet: Bool { self == .rain || self == .snow || self == .storm }
        var name: String { self == .storm ? "Storm" : self == .rain ? "Rain" : self == .snow ? "Snow" : "Fog" }
    }

    static func hour(_ h: Double, _ clock24: Bool) -> String {
        let n = ((Int(h.rounded()) % 24) + 24) % 24
        if clock24 { return String(format: "%02d:00", n) }
        return n == 0 ? "Midnight" : n == 12 ? "Noon" : n < 12 ? "\(n) am" : "\(n - 12) pm"
    }
    private static func time(_ v: Double, _ clock24: Bool) -> String {
        let m = Int((v * 60).rounded()), h = (m / 60) % 24
        return clock24 ? String(format: "%02d:%02d", h, m % 60) : String(format: "%d:%02d", h % 12 == 0 ? 12 : h % 12, m % 60)
    }

    /// `sky` runs by the hour from the first midnight and `hour` counts along it. `sun` holds sunrise, sunset, sunrise ... on the same count,
    /// NaN where it does not rise or set. `sunset` is true when the sunset already stands under the temperature.
    /// In order: what falls, fog, the sun within two hours, how it feels, the next sunrise or sunset within a day.
    static func line(_ sky: [Sky], hour: Double, sun: [Double], temp: Double, feels: Double, fahrenheit: Bool, clock24: Bool, sunset: Bool) -> String {
        guard !sky.isEmpty else { return "" }
        let now = min(sky.count - 1, max(0, Int(hour.rounded()))), next = sky[now...].indices.dropFirst().prefix(12), s = sky[now]
        func at(_ i: Int) -> String { Self.hour(Double(i), clock24).lowercasedNames }
        if s.wet { if let i = next.first(where: { !sky[$0].wet }) { return s.name + " till " + at(i) } }
        else if let i = next.first(where: { sky[$0].wet }) { return sky[i].name + " at " + at(i) }
        if s == .fog { if let i = next.first(where: { sky[$0] != .fog }) { return "Fog till " + at(i) } }
        else if !s.wet, let i = next.first(where: { sky[$0] == .fog }) { return "Fog at " + at(i) }
        var coming = "", wait = 99.0
        if let i = sun.indices.first(where: { sun[$0] > hour }), !(i % 2 == 1 && sunset), sun[i] - hour <= 24 {
            coming = (i % 2 == 0 ? "Sunrise " : "Sunset ") + time(sun[i].truncatingRemainder(dividingBy: 24), clock24)
            wait = sun[i] - hour
        }
        if wait <= 2 { return coming }
        if !feels.isNaN && abs(feels.rounded() - temp.rounded()) >= (fahrenheit ? 5 : 3) { return "Feels like \(Int(feels.rounded()))\u{00b0}" }
        return coming
    }
}
private extension String {
    var lowercasedNames: String { self == "Noon" || self == "Midnight" ? lowercased() : self }
}
