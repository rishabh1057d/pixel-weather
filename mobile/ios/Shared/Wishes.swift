import Foundation
import Security

/// What the card shows, as chosen in the app or on the widget itself.
struct Wishes: Codable, Equatable {
    var place: Place?
    var scene = SceneChoice.surprise
    var colours = Colours.own
    var clock24 = false
    var fahrenheit = false
    /// Without them there is only the picture.
    var words = true
    /// The small things in the picture, see Core/Own.hpp.
    var couple = true, puppy = true, house = true, stars = true, shooting = true, days = true
    /// Whose evening lights the house on the other shore; nil for the card's own.
    var other: Place?

    init() {}
    // A field that an older version did not know keeps its first value.
    init(from decoder: Decoder) throws {
        let c = try decoder.container(keyedBy: CodingKeys.self)
        place = try c.decodeIfPresent(Place.self, forKey: .place)
        scene = (try? c.decodeIfPresent(SceneChoice.self, forKey: .scene)) ?? .surprise
        colours = (try? c.decodeIfPresent(Colours.self, forKey: .colours)) ?? .own
        clock24 = try c.decodeIfPresent(Bool.self, forKey: .clock24) ?? false
        fahrenheit = try c.decodeIfPresent(Bool.self, forKey: .fahrenheit) ?? false
        words = (try? c.decodeIfPresent(Bool.self, forKey: .words)) ?? true
        func on(_ k: CodingKeys) -> Bool { (try? c.decodeIfPresent(Bool.self, forKey: k)) ?? true }
        couple = on(.couple); puppy = on(.puppy); house = on(.house); stars = on(.stars); shooting = on(.shooting); days = on(.days)
        other = try? c.decodeIfPresent(Place.self, forKey: .other)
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
    case surprise, weather, hills, blossoms, lanterns, aurora, beach, fireflies
    var id: String { rawValue }
    var title: String {
        switch self {
        case .surprise: return "Surprise me"
        case .weather: return "The weather"
        case .hills: return "Misty hills"
        case .blossoms: return "Blossoms"
        case .lanterns: return "Lanterns"
        case .aurora: return "Northern lights"
        case .beach: return "Beach"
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
        case .hills: return 6
        }
    }
    /// Another one each day, and the same all day long, so that a day can be looked through without a break.
    static func surprise(day: Int) -> SceneChoice {
        let all: [SceneChoice] = [.weather, .hills, .blossoms, .beach, .lanterns, .fireflies, .aurora]
        return all[((day % all.count) + all.count) % all.count]
    }
}

enum Colours: Int32, Codable, CaseIterable, Identifiable {
    case own, rose, lavender, mint, honey
    var id: Int32 { rawValue }
    var title: String { ["As drawn", "Rose", "Lavender", "Mint", "Honey"][Int(rawValue)] }
}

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
