import Foundation
import Security

/// What the card shows, as chosen in the app or on the widget itself.
struct Wishes: Codable, Equatable {
    var name = ""
    var place: Place?
    var scene = SceneChoice.surprise
    var colours = Colours.own
    var big = Big.time
    var clock24 = false
    var fahrenheit = false
    /// The picture comes first, so only a few words stand on it unless more are asked for.
    var amount = Amount.few

    init() {}
    // A field that an older version did not know keeps its first value.
    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        name = try c.decodeIfPresent(String.self, forKey: .name) ?? ""
        place = try c.decodeIfPresent(Place.self, forKey: .place)
        scene = (try? c.decodeIfPresent(SceneChoice.self, forKey: .scene)) ?? .surprise
        colours = (try? c.decodeIfPresent(Colours.self, forKey: .colours)) ?? .own
        big = (try? c.decodeIfPresent(Big.self, forKey: .big)) ?? .time
        clock24 = try c.decodeIfPresent(Bool.self, forKey: .clock24) ?? false
        fahrenheit = try c.decodeIfPresent(Bool.self, forKey: .fahrenheit) ?? false
        amount = (try? c.decodeIfPresent(Amount.self, forKey: .amount)) ?? .few
    }
}

struct Place: Codable, Equatable, Hashable {
    var name: String
    var region: String
    /// Two decimals, about a kilometre, which is all a forecast needs to know.
    var lat: Double
    var lon: Double
}

enum SceneChoice: String, Codable, CaseIterable, Identifiable {
    case surprise, weather, blossoms, lanterns, aurora, beach, fireflies
    var id: String { rawValue }
    var title: String {
        switch self {
        case .surprise: return "Surprise me"
        case .weather: return "The weather"
        case .blossoms: return "Blossoms"
        case .lanterns: return "Lanterns"
        case .aurora: return "Northern lights"
        case .beach: return "Beach sunset"
        case .fireflies: return "Fireflies"
        }
    }
    /// The number that the drawing code knows it by. A surprise is settled before.
    var number: Int32 {
        switch self {
        case .surprise, .weather: return 0
        case .blossoms: return 1
        case .lanterns: return 2
        case .aurora: return 3
        case .beach: return 4
        case .fireflies: return 5
        }
    }
    /// The surprise for an hour: real weather is always shown, and a clear sky gets a scene of its own at times.
    static func surprise(code: Int, hour: Double, sunrise: Double, sunset: Double, day: Int) -> SceneChoice {
        guard code <= 2 else { return .weather }
        if hour > sunset - 1.2 && hour < sunset + 0.4 { return day % 2 == 0 ? .beach : .weather }
        if hour >= sunset + 0.4 { return [.fireflies, .lanterns, .weather, .aurora][((day % 4) + 4) % 4] }
        if hour < sunrise - 0.5 { return [.aurora, .weather, .fireflies][((day % 3) + 3) % 3] }
        return hour < 11 && day % 2 != 0 ? .blossoms : .weather
    }
}

enum Colours: Int32, Codable, CaseIterable, Identifiable {
    case own, rose, lavender, mint, honey
    var id: Int32 { rawValue }
    var title: String { ["As drawn", "Rose", "Lavender", "Mint", "Honey"][Int(rawValue)] }
}

enum Big: String, Codable { case time, temperature }
/// None at all; the greeting, the number and a line; or the city and the day's range as well.
enum Amount: String, Codable { case none, few, more }

/// Where the app leaves the wishes for the widget. A free Apple account may or may not give the two a common place,
/// so there are two ways; and the widget can be set by itself, too.
enum Shelf {
    private static let asked = "group.app.pixelweather.ios"
    private static let service = "PixelWeather"

    /// The profile that the app was signed with. Programs that sign it often change the names of its groups.
    private static let profile: [String: Any] = {
        guard let url = Bundle.main.url(forResource: "embedded", withExtension: "mobileprovision"), let data = try? Data(contentsOf: url),
              let from = data.range(of: Data("<?xml".utf8)), let to = data.range(of: Data("</plist>".utf8)), from.lowerBound < to.upperBound,
              let all = try? PropertyListSerialization.propertyList(from: data.subdata(in: from.lowerBound..<to.upperBound), format: nil) as? [String: Any] else { return [:] }
        return all
    }()
    private static let common: UserDefaults? = {
        let rights = profile["Entitlements"] as? [String: Any]
        let named = rights?["com.apple.security.application-groups"] as? [String] ?? []
        for group in named.filter({ $0.contains("pixelweather") }) + named + [asked]
        where FileManager.default.containerURL(forSecurityApplicationGroupIdentifier: group) != nil { return UserDefaults(suiteName: group) }
        return nil
    }()
    private static let keyGroups: [String] = {
        guard let team = (profile["TeamIdentifier"] as? [String])?.first else { return [] }
        return [team + ".app.pixelweather.shared", team + ".*"]
    }()

    static func put(_ data: Data, as key: String) {
        UserDefaults.standard.set(data, forKey: key)
        common?.set(data, forKey: key)
        for group in keyGroups {
            let item: [String: Any] = [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service, kSecAttrAccount as String: key, kSecAttrAccessGroup as String: group]
            SecItemDelete(item as CFDictionary)
            var full = item
            full[kSecValueData as String] = data
            full[kSecAttrAccessible as String] = kSecAttrAccessibleAfterFirstUnlock
            if SecItemAdd(full as CFDictionary, nil) == errSecSuccess { break }
        }
    }
    static func get(_ key: String) -> Data? {
        if let data = common?.data(forKey: key) { return data }
        for group in keyGroups {
            let item: [String: Any] = [kSecClass as String: kSecClassGenericPassword, kSecAttrService as String: service, kSecAttrAccount as String: key, kSecAttrAccessGroup as String: group, kSecReturnData as String: true]
            var found: CFTypeRef?
            if SecItemCopyMatching(item as CFDictionary, &found) == errSecSuccess, let data = found as? Data { return data }
        }
        return UserDefaults.standard.data(forKey: key)
    }

    static var wishes: Wishes? {
        get { Shelf.get("wishes").flatMap { try? JSONDecoder().decode(Wishes.self, from: $0) } }
        set { if let new = newValue, let data = try? JSONEncoder().encode(new) { put(data, as: "wishes") } }
    }
    /// The widget notes which wishes it has read, so that the app can say whether they arrive.
    static func noteSeen(_ w: Wishes) { if let data = try? JSONEncoder().encode(w) { put(data, as: "seen") } }
    static var seen: Wishes? { Shelf.get("seen").flatMap { try? JSONDecoder().decode(Wishes.self, from: $0) } }
}
