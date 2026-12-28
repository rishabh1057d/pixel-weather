import SwiftUI

/// What belongs to one person and not in the open: special days, and stars of one's own. It is read from Personal.json, which is
/// empty here. Whoever makes a card for somebody fills in the file inside the finished app, in the app and in its widget:
/// { "days": [{ "on": "12-31", "show": "lanterns" }], "stars": [[x, y, size], ...], "lines": [[0, 1], ...] }
/// A day is month and day, and shows lanterns, party, or party-there; the stars' numbers go from 0 to 1.
struct Personal: Decodable {
    struct Special: Decodable { let on: String; let show: String }
    var days: [Special] = []
    var stars: [[Float]] = []
    var lines: [[UInt8]] = []

    static let own: Personal = {
        guard let url = Bundle.main.url(forResource: "Personal", withExtension: "json"), let data = try? Data(contentsOf: url), let p = try? JSONDecoder().decode(Personal.self, from: data) else { return Personal() }
        let stars = p.stars.filter { $0.count == 3 }, lines = p.lines.filter { $0.count == 2 }
        pixel_mine(stars.flatMap { $0 }, Int32(stars.count), lines.flatMap { $0 }, Int32(lines.count))
        return p
    }()

    /// What that day brings, by the phone's own calendar.
    func special(on date: Date) -> Int32 {
        let c = Calendar(identifier: .gregorian).dateComponents([.month, .day], from: date), day = String(format: "%02d-%02d", c.month!, c.day!)
        switch days.first(where: { $0.on == day })?.show {
        case "lanterns": return Int32(PIXEL_LANTERNS)
        case "party": return Int32(PIXEL_PARTY)
        case "party-there": return Int32(PIXEL_PARTY_THERE)
        default: return 0
        }
    }
}
