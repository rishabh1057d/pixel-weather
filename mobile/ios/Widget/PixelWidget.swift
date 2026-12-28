import AppIntents
import os
import SwiftUI
import WidgetKit

// ---- what can be set by holding the widget ----
enum SceneOption: String, AppEnum {
    case app, surprise, weather, hills, blossoms, lanterns, aurora, beach, fireflies
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Scene"
    static var caseDisplayRepresentations: [SceneOption: DisplayRepresentation] = [
        .app: "As in the app", .surprise: "Surprise me", .weather: "The weather", .hills: "Misty hills", .blossoms: "Blossoms", .lanterns: "Lanterns",
        .aurora: "Northern lights", .beach: "Beach", .fireflies: "Fireflies"]
}
enum WordsOption: String, AppEnum {
    case app, show, none
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Words"
    static var caseDisplayRepresentations: [WordsOption: DisplayRepresentation] = [.app: "As in the app", .show: "Show", .none: "Picture only"]
}
enum ClockOption: String, AppEnum {
    case app, twelve, twentyFour
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Clock"
    static var caseDisplayRepresentations: [ClockOption: DisplayRepresentation] = [.app: "As in the app", .twelve: "12 hours", .twentyFour: "24 hours"]
}
enum UnitOption: String, AppEnum {
    case app, celsius, fahrenheit
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Temperature in"
    static var caseDisplayRepresentations: [UnitOption: DisplayRepresentation] = [.app: "As in the app", .celsius: "\u{00b0}C", .fahrenheit: "\u{00b0}F"]
}

struct CityEntity: AppEntity {
    let id: String
    let place: Place
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "City"
    static var defaultQuery = CityQuery()
    var displayRepresentation: DisplayRepresentation { DisplayRepresentation(title: "\(place.name)", subtitle: "\(place.region)") }

    init(_ p: Place) {
        place = p
        id = (try? JSONEncoder().encode(p))?.base64EncodedString() ?? p.name
    }
    init?(id: String) {
        guard let d = Data(base64Encoded: id), let p = try? JSONDecoder().decode(Place.self, from: d) else { return nil }
        place = p
        self.id = id
    }
}
struct CityQuery: EntityStringQuery {
    func entities(for identifiers: [String]) async throws -> [CityEntity] { identifiers.compactMap { CityEntity(id: $0) } }
    func entities(matching string: String) async throws -> [CityEntity] {
        string.count < 2 ? [] : try await Forecast.find(string).map { CityEntity($0) }
    }
    func suggestedEntities() async throws -> [CityEntity] { Shelf.wishes?.place.map { [CityEntity($0)] } ?? [] }
}

struct CardSettings: WidgetConfigurationIntent {
    static var title: LocalizedStringResource = "Pixel Weather"
    static var description = IntentDescription("Leave a field as it is to follow the app.")
    @Parameter(title: "City") var city: CityEntity?
    @Parameter(title: "Scene", default: .app) var scene: SceneOption
    @Parameter(title: "Words", default: .app) var words: WordsOption
    @Parameter(title: "Clock", default: .app) var clock: ClockOption
    @Parameter(title: "Temperature in", default: .app) var unit: UnitOption
    @Parameter(title: "City across the lake") var other: CityEntity?

    /// The app's wishes, with what is set here laid over them.
    var wishes: Wishes {
        var w = Shelf.wishes ?? Wishes()
        if let city { w.place = city.place }
        if let other { w.other = other.place }
        if let s = SceneChoice(rawValue: scene.rawValue) { w.scene = s }
        if words != .app { w.words = words == .show }
        if clock != .app { w.clock24 = clock == .twentyFour }
        if unit != .app { w.fahrenheit = unit == .fahrenheit }
        return w
    }
}

// ---- touching the hours ----
/// An hour that was touched, shown for a little while. It is the widget's own and need not reach the app.
struct Look: Codable {
    /// Nil for now, when it goes back.
    let hour: Double?
    /// Where it comes from; nil for now.
    let from: Double?
    let touched: Date
    let until: Date
    private static let key = "look"
    static var current: Look? {
        get { UserDefaults.standard.data(forKey: key).flatMap { try? JSONDecoder().decode(Look.self, from: $0) }.flatMap { $0.until > Date() ? $0 : nil } }
        set { UserDefaults.standard.set(newValue.flatMap { try? JSONEncoder().encode($0) }, forKey: key) }
    }
}
struct LookAtHour: AppIntent {
    static var title: LocalizedStringResource = "Look at an hour"
    static var isDiscoverable = false
    @Parameter(title: "Hour") var hour: Int
    init() {}
    init(_ h: Int) { hour = h }
    func perform() async throws -> some IntentResult {
        // A negative one is now.
        let before = Look.current?.hour, now = Date()
        Look.current = Look(hour: hour < 0 ? nil : Double(hour), from: before, touched: now, until: now + (hour < 0 ? 5 : 25))
        return .result()
    }
}

// ---- the timeline ----
struct Moment: TimelineEntry {
    let date: Date
    let plan: CardPlan
    let pictures: [UIImage]
    let rate: Int
    let tall: Bool
    let looking: Bool
    /// The way here from another hour, and when it starts.
    var glide: [UIImage] = []
    var begins = Date.distantPast
    var shots: [Shot] = []
}

struct Moments: AppIntentTimelineProvider {
    private func moment(_ w: Wishes, _ f: Forecast?, _ away: Forecast?, _ at: Date, _ tall: Bool, look: Double? = nil, rate asked: Int, sample: Bool = false, from: CardPlan? = nil) -> Moment {
        let plan = CardPlan(w, forecast: f, away: away, at: at, look: look, tall: tall, sample: sample)
        // A still picture is better than a widget that the phone stops for the memory it takes.
        let left = os_proc_available_memory(), rate = left > 0 && left < 5 << 20 ? 0 : asked
        // What is no longer needed goes back to the phone at once.
        defer { pixel_rest(); malloc_zone_pressure_relief(nil, 0) }
        let pictures = rate > 0 ? MovingPicture.draw(plan, rate: rate) : Self.still(plan)
        var o = Moment(date: at, plan: plan, pictures: pictures, rate: max(rate, 1), tall: tall, looking: look != nil)
        // Four that take turns; the first of them may come at any time from the first second on.
        if w.shooting && rate > 0 {
            o.shots = (0..<4).compactMap { _ in Shot(plan) }
            for i in o.shots.indices { o.shots[i].since = at - Double.random(in: 60...1200) }
        }
        if let from, rate > 0, abs(from.ask.hour - plan.ask.hour) > 0.05 {
            o.glide = Glide.draw(plan, from: from.ask.hour, to: plan.ask.hour, since: from.minutes, till: plan.minutes)
            // The phone needs about a second to put it up.
            o.begins = at + 1
        }
        return o
    }
    private static func still(_ plan: CardPlan) -> [UIImage] {
        var ask = plan.ask
        return Drawing(&ask, seconds: 0).file.map { [$0] } ?? []
    }
    func placeholder(in context: Context) -> Moment { moment(Wishes(), nil, nil, Date(), context.family == .systemLarge, rate: 0, sample: true) }
    func snapshot(for settings: CardSettings, in context: Context) async -> Moment {
        let w = settings.wishes
        return moment(w, w.place.flatMap { Forecast.kept(for: $0) }, w.other.flatMap { Forecast.kept(for: $0) }, Date(), context.family == .systemLarge, rate: 0, sample: context.isPreview)
    }
    func timeline(for settings: CardSettings, in context: Context) async -> Timeline<Moment> {
        let began = Date(), before = Self.memory(), w = settings.wishes, tall = context.family == .systemLarge
        if let own = Shelf.wishes { Shelf.noteSeen(own) }
        let look = tall ? Look.current : nil
        var f: Forecast?
        if let place = w.place {
            // While an hour is looked at, what is kept will do.
            if look != nil { f = Forecast.kept(for: place) }
            if f == nil { f = await Forecast.get(for: place) }
        }
        var away: Forecast?
        if w.house, let other = w.other, other != w.place {
            if look != nil { away = Forecast.kept(for: other) }
            if away == nil { away = await Forecast.get(for: other) }
        }
        let now = Date()
        var o: [Moment] = []
        // Only a touch of just now is a reason to glide.
        let there = look.flatMap { now.timeIntervalSince($0.touched) < 8 ? CardPlan(w, forecast: f, away: away, at: now, look: $0.from, tall: tall) : nil }
        if let look, let hour = look.hour {
            let first = moment(w, f, away, now, tall, look: hour, rate: 4, from: there)
            o = [first, moment(w, f, away, look.until, tall, rate: 8, from: first.plan)]
        } else {
            let times = Self.times(from: now).prefix(there == nil ? 9 : 3)
            o = times.enumerated().map { moment(w, f, away, $1, tall, rate: $0 < (there == nil ? 2 : 1) ? 8 : 4, from: $0 == 0 ? there : nil) }
        }
        // A second from now, not from before all of this was drawn.
        if !o[0].glide.isEmpty { o[0].begins = Date() + 1 }
        let minutes: Double = look != nil ? 20 : f == nil ? 15 : 45
        let next: Date = now.addingTimeInterval(minutes * 60)
        var count = 0
        for m in o { count += m.pictures.count + m.glide.count }
        let took = Int(Date().timeIntervalSince(began) * 1000)
        let note = "PixelWidget: \(o.count) moments, \(count) pictures in \(took) ms, \(before) MB before, \(Self.memory()) MB after, \(os_proc_available_memory() >> 20) MB left"
        Logger().notice("\(note, privacy: .public)")
        return Timeline(entries: o, policy: .after(next))
    }
    /// Now, the times after it, and those at which the running clock has to begin anew.
    static func times(from now: Date) -> [Date] {
        let midnight = Calendar.current.startOfDay(for: now), end = now.addingTimeInterval(7200)
        // In hours: the clock's own turns.
        let turns: [Double] = [0, 1.0 / 6, 1, 10, 12, 13, 24, 24 + 1.0 / 6, 25]
        var o: [Date] = turns.map { midnight.addingTimeInterval($0 * 3600) }.filter { $0 > now && $0 < end }
        // The light has moved a little after half an hour. A turn close by will do for that.
        for minutes in [30.0, 60.0, 120.0] {
            let at = now.addingTimeInterval(minutes * 60)
            let close = o.contains { abs($0.timeIntervalSince(at)) < 900 }
            if !close { o.append(at) }
        }
        return ([now] + o).sorted()
    }
    /// What this process takes; a widget may have 30 MB.
    static func memory() -> Int {
        var info = task_vm_info_data_t(), count = mach_msg_type_number_t(MemoryLayout<task_vm_info_data_t>.size / MemoryLayout<natural_t>.size)
        let ok = withUnsafeMutablePointer(to: &info) { p in p.withMemoryRebound(to: integer_t.self, capacity: Int(count)) { task_info(mach_task_self_, task_flavor_t(TASK_VM_INFO), $0, &count) } }
        return ok == KERN_SUCCESS ? Int(info.phys_footprint / 1_048_576) : -1
    }
}

struct CardView: View {
    let moment: Moment

    var body: some View {
        GeometryReader { g in
            // The picture fills the card; what is over goes evenly from both sides.
            let rows = CGFloat(moment.plan.ask.rows), cell = max(g.size.width / 276, g.size.height / rows)
            let across = 276 * cell, down = rows * cell, size = CGSize(width: across, height: down)
            let start = moment.glide.isEmpty ? MovingPicture.start(before: moment.date) : MovingPicture.start(beginning: moment.begins + Glide.lasts)
            ZStack(alignment: .topLeading) {
                MovingPicture(pictures: moment.pictures, rate: moment.rate, start: start, size: size)
                Shooting(shots: moment.shots, ink: moment.plan.ink, cell: cell)
                Clock(plan: moment.plan, cell: cell)
                if !moment.glide.isEmpty { Glide(pictures: moment.glide, begins: moment.begins, size: size) }
                Words(plan: moment.plan, cell: cell)
                if moment.tall { Hours(looking: moment.looking, cell: cell) }
            }
            .frame(width: across, height: down)
            .offset(x: (g.size.width - across) / 2, y: (g.size.height - down) / 2)
            // The phone would fade from one moment to the next, over the glide.
            .id(moment.date)
            .transition(.identity)
        }
        .contentTransition(.identity)
        .transaction { $0.animation = nil }
        .containerBackground(moment.plan.dark, for: .widget)
    }
}

/// Unseen buttons over the bars: a touch shows that hour. A touch on the picture above goes back to now.
struct Hours: View {
    let looking: Bool
    let cell: CGFloat

    var body: some View {
        VStack(spacing: 0) {
            if looking {
                Button(intent: LookAtHour(-1)) { Color.white.opacity(0.001) }.buttonStyle(.plain).accessibilityLabel("Now")
            } else { Color.clear }
            HStack(spacing: 0) {
                Color.clear.frame(width: (CGFloat(pixel_cell(0)) - 5) * cell)
                ForEach(0..<24, id: \.self) { h in
                    Button(intent: LookAtHour(h)) { Color.white.opacity(0.001) }
                        .buttonStyle(.plain).frame(width: 10 * cell).accessibilityLabel(Facts.hour(Double(h), false))
                }
                Color.clear
            }
            .frame(height: 72 * cell)
        }
    }
}

@main
struct PixelWidget: Widget {
    var body: some WidgetConfiguration {
        AppIntentConfiguration(kind: "card", intent: CardSettings.self, provider: Moments()) { CardView(moment: $0) }
            .configurationDisplayName("Pixel Weather")
            .description("A small pixel world that moves with the day. On the large one, touch an hour to see it.")
            .supportedFamilies([.systemMedium, .systemLarge])
            .contentMarginsDisabled()
    }
}
