import Foundation

/// The forecast, from Open-Meteo (https://open-meteo.com, CC BY 4.0).
struct Forecast: Codable {
    struct Answer: Codable {
        struct Hourly: Codable { let time: [String]; let temperature_2m: [Double?]; let weather_code: [Int?]; var apparent_temperature: [Double?]? }
        struct Daily: Codable { let sunrise: [String?]; let sunset: [String?] }
        let utc_offset_seconds: Double
        let hourly: Hourly
        let daily: Daily
    }
    let place: Place
    let fetched: Date
    let answer: Answer

    /// One day of it, by the place's own clock.
    struct Day {
        var temps: [Double]
        var codes: [Int]
        var sunrise: Double
        var sunset: Double
        /// Hours since its midnight, and the days since 1970.
        var hour: Double
        var number: Int
        func temp(at h: Double) -> Double {
            let i = min(max(Int(h), 0), temps.count - 1), j = min(i + 1, temps.count - 1)
            return temps[i] + (temps[j] - temps[i]) * min(max(h - Double(i), 0), 1)
        }
        func code(at h: Double) -> Int { codes[min(max(Int(h.rounded()), 0), codes.count - 1)] }
    }

    private static func day(of s: String) -> Int? {
        let p = s.prefix(10).split(separator: "-").compactMap { Int($0) }
        guard p.count == 3 else { return nil }
        var c = Calendar(identifier: .gregorian)
        c.timeZone = TimeZone(secondsFromGMT: 0)!
        return c.date(from: DateComponents(year: p[0], month: p[1], day: p[2])).map { Int(floor($0.timeIntervalSince1970 / 86400)) }
    }
    /// Hours from the midnight of `day`; a sun that sets after the next one gives more than 24.
    private static func clock(_ s: String?, _ day: Int) -> Double {
        guard let s, s.count >= 16, let own = Self.day(of: s), let h = Double(s.dropFirst(11).prefix(2)), let m = Double(s.dropFirst(14).prefix(2)) else { return .nan }
        return Double(own - day) * 24 + h + m / 60
    }

    func day(at date: Date) -> Day? {
        guard let first = answer.hourly.time.first.flatMap(Self.day) else { return nil }
        let local = date.timeIntervalSince1970 + answer.utc_offset_seconds, number = Int(floor(local / 86400)), n = number - first
        let t = answer.hourly.temperature_2m, k = answer.hourly.weather_code
        guard n >= 0, (n + 1) * 24 <= t.count, k.count == t.count, n < answer.daily.sunrise.count, n < answer.daily.sunset.count, var before = t.compactMap({ $0 }).first else { return nil }
        var temps: [Double] = [], codes: [Int] = [], code = 0
        for i in 0..<min(t.count, n * 24 + 25) {
            before = t[i] ?? before
            code = k[i] ?? code
            if i >= n * 24 { temps.append(before); codes.append(code) }
        }
        return Day(temps: temps, codes: codes, sunrise: Self.clock(answer.daily.sunrise[n], number), sunset: Self.clock(answer.daily.sunset[n], number), hour: (local - Double(number) * 86400) / 3600, number: number)
    }

    /// The line of what is worth knowing at that time.
    func fact(at date: Date, fahrenheit: Bool, clock24: Bool, sunset: Bool) -> String {
        guard let first = answer.hourly.time.first.flatMap(Self.day), !answer.hourly.temperature_2m.isEmpty else { return "" }
        let hour = (date.timeIntervalSince1970 + answer.utc_offset_seconds) / 3600 - Double(first) * 24
        var code = 0
        let sky = answer.hourly.weather_code.map { c -> Facts.Sky in code = c ?? code; return Facts.Sky(code: code) }
        var sun: [Double] = []
        for i in 0..<min(answer.daily.sunrise.count, answer.daily.sunset.count) {
            let up = Self.clock(answer.daily.sunrise[i], first + i), down = Self.clock(answer.daily.sunset[i], first + i)
            // Near the poles it can stay down, or up.
            let none = up == down || down - up >= 24
            sun += none ? [.nan, .nan] : [Double(i) * 24 + up, Double(i) * 24 + down]
        }
        func value(_ all: [Double?]?) -> Double {
            guard let all, hour >= 0 else { return .nan }
            let i = min(all.count - 1, Int(hour)), j = min(all.count - 1, i + 1)
            guard i >= 0, let a = all[i], let b = all[j] else { return .nan }
            let v = a + (b - a) * min(1, hour - Double(i))
            return fahrenheit ? v * 9 / 5 + 32 : v
        }
        return Facts.line(sky, hour: hour, sun: sun, temp: value(answer.hourly.temperature_2m), feels: value(answer.hourly.apparent_temperature), fahrenheit: fahrenheit, clock24: clock24, sunset: sunset)
    }

    // ---- asking for it ----
    private static func ask(_ address: String, _ items: [String: String]) async throws -> Data {
        var c = URLComponents(string: address)!
        c.queryItems = items.sorted { $0.key < $1.key }.map { URLQueryItem(name: $0.key, value: $0.value) }
        var r = URLRequest(url: c.url!, timeoutInterval: 15)
        r.setValue("PixelWeather/1.0", forHTTPHeaderField: "User-Agent")
        let (data, answer) = try await URLSession.shared.data(for: r)
        guard (answer as? HTTPURLResponse)?.statusCode == 200, data.count < 4_000_000 else { throw URLError(.badServerResponse) }
        return data
    }
    private static func two(_ v: Double) -> String { String(format: "%.2f", locale: Locale(identifier: "en_US_POSIX"), v) }
    private static func key(_ p: Place) -> String { "forecast " + two(p.lat) + " " + two(p.lon) }

    static func kept(for place: Place) -> Forecast? {
        UserDefaults.standard.data(forKey: key(place)).flatMap { try? JSONDecoder().decode(Forecast.self, from: $0) }
    }
    /// The one that is kept while it is fresh, else a new one, else the old one.
    static func get(for place: Place, fresh: TimeInterval = 3000) async -> Forecast? {
        let old = kept(for: place)
        if let old, abs(old.fetched.timeIntervalSinceNow) < fresh { return old }
        do {
            let data = try await ask("https://api.open-meteo.com/v1/forecast", ["latitude": two(place.lat), "longitude": two(place.lon), "hourly": "temperature_2m,weather_code,apparent_temperature", "daily": "sunrise,sunset", "timezone": "auto", "forecast_days": "3"])
            let new = Forecast(place: place, fetched: Date(), answer: try JSONDecoder().decode(Answer.self, from: data))
            guard new.day(at: Date()) != nil else { return old }
            if let kept = try? JSONEncoder().encode(new) { UserDefaults.standard.set(kept, forKey: key(place)) }
            return new
        } catch { return old }
    }

    static func find(_ name: String) async throws -> [Place] {
        struct Found: Codable { struct One: Codable { let name: String; let admin1: String?; let country: String?; let latitude: Double; let longitude: Double }; let results: [One]? }
        let data = try await ask("https://geocoding-api.open-meteo.com/v1/search", ["name": name, "count": "8", "language": "en", "format": "json"])
        return (try JSONDecoder().decode(Found.self, from: data).results ?? []).map {
            Place(name: $0.name, region: [$0.admin1, $0.country].compactMap { $0 }.filter { !$0.isEmpty }.joined(separator: ", "), lat: ($0.latitude * 100).rounded() / 100, lon: ($0.longitude * 100).rounded() / 100)
        }
    }
}
