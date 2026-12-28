import SwiftUI
import WidgetKit

@main
struct PixelApp: App {
    var body: some Scene { WindowGroup { Home().preferredColorScheme(.dark) } }
}

@MainActor
final class Keeper: ObservableObject {
    @Published var wishes: Wishes { didSet { if wishes != oldValue { changed(oldValue) } } }
    @Published var forecast: Forecast?
    @Published var away: Forecast?
    @Published var arrived = false
    private var later: Task<Void, Never>?

    init() {
        wishes = Shelf.wishes ?? Wishes()
        forecast = wishes.place.flatMap { Forecast.kept(for: $0) }
        away = wishes.other.flatMap { Forecast.kept(for: $0) }
        look()
    }
    private func changed(_ old: Wishes) {
        Shelf.wishes = wishes
        arrived = false
        if wishes.place != old.place { forecast = wishes.place.flatMap { Forecast.kept(for: $0) }; Task { await refresh() } }
        if wishes.other != old.other { away = wishes.other.flatMap { Forecast.kept(for: $0) }; Task { await refresh() } }
        // Once, when several things are changed in a row.
        later?.cancel()
        later = Task { [weak self] in
            try? await Task.sleep(for: .seconds(0.8))
            guard !Task.isCancelled else { return }
            WidgetCenter.shared.reloadAllTimelines()
            for _ in 0..<5 { try? await Task.sleep(for: .seconds(1.5)); if Task.isCancelled { return }; self?.look() }
        }
    }
    func look() { arrived = Shelf.seen == wishes }
    func refresh() async {
        if let place = wishes.place {
            let new = await Forecast.get(for: place)
            if place == wishes.place { forecast = new }
        }
        if let other = wishes.other {
            let new = await Forecast.get(for: other)
            if other == wishes.other { away = new }
        }
    }
}

struct Home: View {
    @StateObject private var keeper = Keeper()
    @Environment(\.scenePhase) private var phase
    @State private var searching = false
    @State private var searchingOther = false

    var body: some View {
        let plan = CardPlan(keeper.wishes, forecast: keeper.forecast, away: keeper.away, at: Date(), tall: true)
        GeometryReader { g in
            // The card stays in sight while everything below it scrolls.
            let wide = min(g.size.width - 32, (g.size.height * 0.52) * 276 / 284)
            VStack(spacing: 0) {
                LiveCard(wishes: keeper.wishes, forecast: keeper.forecast, away: keeper.away, wide: wide).padding(.top, 8)
                ScrollView { controls(plan).padding(.horizontal, 20).padding(.vertical, 22) }
                    .scrollDismissesKeyboard(.interactively)
            }
            .frame(maxWidth: .infinity)
        }
        .background(plan.dark.ignoresSafeArea())
        .tint(plan.ink)
        .foregroundStyle(plan.ink)
        .sheet(isPresented: $searching) { CitySearch { keeper.wishes.place = $0 } }
        .sheet(isPresented: $searchingOther) { CitySearch { keeper.wishes.other = $0 } }
        .task(id: phase) { if phase == .active { keeper.look(); await keeper.refresh() } }
    }

    private func controls(_ plan: CardPlan) -> some View {
        VStack(alignment: .leading, spacing: 26) {
            part("Scene") { ScenePicker(chosen: $keeper.wishes.scene, ink: plan.ink) }
            part("Colours") {
                HStack(spacing: 0) {
                    ForEach(Colours.allCases) { c in
                        Button { keeper.wishes.colours = c } label: {
                            VStack(spacing: 6) {
                                Circle().fill(swatch(c)).frame(width: 34, height: 34)
                                    .overlay(Circle().stroke(plan.ink, lineWidth: keeper.wishes.colours == c ? 2 : 0).padding(-4))
                                Text(c.title).font(.hedvig(12)).opacity(keeper.wishes.colours == c ? 1 : 0.65)
                            }.frame(maxWidth: .infinity)
                        }.buttonStyle(.plain)
                    }
                }
            }
            part("Settings") {
                VStack(spacing: 0) {
                    Button { searching = true } label: {
                        row("City") { Text(keeper.wishes.place?.name ?? "Choose").opacity(keeper.wishes.place == nil ? 0.5 : 1) }.contentShape(Rectangle())
                    }.buttonStyle(.plain).accessibilityIdentifier("city")
                    line(plan)
                    row("Words") { pick($keeper.wishes.words, [("Show", true), ("Picture only", false)]) }
                    line(plan)
                    row("Clock") { pick($keeper.wishes.clock24, [("12 h", false), ("24 h", true)]) }
                    line(plan)
                    row("Degrees") { pick($keeper.wishes.fahrenheit, [("\u{00b0}C", false), ("\u{00b0}F", true)]) }
                }
            }
            part("In the picture") {
                VStack(spacing: 0) {
                    turn("Two on the jetty", $keeper.wishes.couple, plan)
                    line(plan)
                    turn("The puppy", $keeper.wishes.puppy, plan)
                    line(plan)
                    turn("House across the lake", $keeper.wishes.house, plan)
                    if keeper.wishes.house {
                        Button { searchingOther = true } label: {
                            row("Its lights come on in") { Text(keeper.wishes.other?.name ?? "Your city").opacity(keeper.wishes.other == nil ? 0.5 : 1) }.contentShape(Rectangle())
                        }.buttonStyle(.plain).accessibilityIdentifier("other")
                    }
                    line(plan)
                    turn("Shooting stars", $keeper.wishes.shooting, plan)
                    if !Personal.own.stars.isEmpty { line(plan); turn("Your own stars", $keeper.wishes.stars, plan) }
                    if !Personal.own.days.isEmpty { line(plan); turn("Special days", $keeper.wishes.days, plan) }
                }
            }
            part("On the home screen") {
                Text("Hold an empty spot, tap Edit, then Add Widget, and look for Pixel Weather. On the large one, touch an hour to see it. Hold the widget and tap Edit Widget to give it settings of its own.")
                    .font(.hedvig(14)).lineSpacing(3).opacity(0.75)
                Text(keeper.arrived ? "Your widget has these settings." : "If the widget does not follow what you choose here, set it with Edit Widget.")
                    .font(.hedvig(14)).opacity(0.75).accessibilityIdentifier("state")
            }
            Text("Weather by Open-Meteo.com (CC BY 4.0). Scene after chatcn (chatcn.dev).").font(.hedvig(12)).opacity(0.5)
        }
        .font(.hedvig(16))
    }

    private func part<V: View>(_ title: String, @ViewBuilder _ inside: () -> V) -> some View {
        VStack(alignment: .leading, spacing: 12) { Text(title).font(.hedvig(20)).accessibilityAddTraits(.isHeader); inside() }
    }
    private func row<V: View>(_ title: String, @ViewBuilder _ inside: () -> V) -> some View {
        HStack { Text(title); Spacer(minLength: 16); inside() }.frame(minHeight: 48)
    }
    private func turn(_ title: String, _ to: Binding<Bool>, _ plan: CardPlan) -> some View {
        Toggle(title, isOn: to).tint(plan.soft).frame(minHeight: 48)
    }
    private func line(_ plan: CardPlan) -> some View { Rectangle().fill(plan.ink.opacity(0.14)).frame(height: 1) }
    private func pick<T: Hashable>(_ to: Binding<T>, _ all: [(String, T)]) -> some View {
        Picker("", selection: to) { ForEach(all, id: \.1) { Text($0.0).tag($0.1) } }.pickerStyle(.segmented).fixedSize()
    }
    private func swatch(_ c: Colours) -> Color {
        switch c {
        case .rose: return Color(red: 0.91, green: 0.45, blue: 0.60)
        case .lavender: return Color(red: 0.62, green: 0.55, blue: 0.90)
        case .mint: return Color(red: 0.36, green: 0.76, blue: 0.67)
        case .honey: return Color(red: 0.90, green: 0.64, blue: 0.30)
        case .own: break
        }
        var w = keeper.wishes
        w.colours = .own
        var ask = CardPlan(w, forecast: keeper.forecast, at: Date(), tall: true).ask
        return Drawing.word(2, &ask)
    }
}

extension Font {
    static func hedvig(_ size: CGFloat) -> Font { .custom("HedvigLettersSans-Regular", size: size) }
}

/// The card as the widget shows it. A finger drags the hour, and the sun, the sky and the colours go with it.
struct LiveCard: View {
    let wishes: Wishes
    let forecast: Forecast?
    let away: Forecast?
    let wide: CGFloat
    @StateObject private var hand = Hand()
    @StateObject private var falling = Falling()

    var body: some View {
        let cell = wide / 276
        TimelineView(.animation(minimumInterval: 1 / 24)) { clock in
            let now = clock.date, live = hour(now), look = hand.step(now, live)
            let plan = CardPlan(wishes, forecast: forecast, away: away, at: now, look: look, tall: true)
            ZStack(alignment: .topLeading) {
                if let image = picture(plan, now) {
                    Image(decorative: image, scale: 1).interpolation(.none).resizable()
                }
                if wishes.shooting { Canvas { into, _ in falling.draw(into, plan, now, cell) }.accessibilityHidden(true) }
                Clock(plan: plan, cell: cell, alone: false)
                Words(plan: plan, cell: cell)
            }
        }
        .frame(width: wide, height: 284 * cell)
        .clipShape(RoundedRectangle(cornerRadius: 24, style: .continuous))
        .contentShape(Rectangle())
        .gesture(DragGesture(minimumDistance: 0)
            .onChanged { if hand.dragging || hypot($0.translation.width, $0.translation.height) > 4 { hand.drag(to: pixel_hour(Double($0.location.x / cell))) } }
            .onEnded {
                if hand.dragging { hand.release() }
                // A touch on the bars goes to that hour, one on the picture back to now.
                else if $0.location.y / cell > 212 { hand.go(to: pixel_hour(Double($0.location.x / cell)).rounded()) }
                else { hand.home() }
            })
        .sensoryFeedback(.selection, trigger: hand.felt)
        .accessibilityIdentifier("card")
        .accessibilityLabel("The card. Drag, or touch an hour, to look through the day.")
    }
    private func hour(_ now: Date) -> Double { min(CardPlan.now(forecast, now), 23.999) }
    private func picture(_ plan: CardPlan, _ now: Date) -> CGImage? {
        var ask = plan.ask
        // Twelve steps a second, like the print it is.
        let t = (now.timeIntervalSinceReferenceDate * 12).rounded(.down) / 12
        return Drawing(&ask, seconds: t.truncatingRemainder(dividingBy: PIXEL_LOOP)).image
    }
}

/// The hour in the hand: it follows the finger on a spring, stays a moment when let go, and glides back to now.
@MainActor
final class Hand: ObservableObject {
    @Published private(set) var felt = 0
    private(set) var dragging = false
    private var target: Double?
    /// Whether it goes there by itself, slowly enough to watch the sky change.
    private var slow = false
    private var at = 0.0, speed = 0.0, last: Date?, freed: Date?

    func drag(to h: Double) {
        target = min(h, 23.6)
        freed = nil; dragging = true; slow = false
        if Int(h.rounded()) != felt { felt = Int(h.rounded()) }
    }
    func release() { freed = Date(); dragging = false }
    func go(to h: Double) {
        target = min(h, 23)
        // It stays for a while once it is there.
        freed = Date() + 5; slow = true
        felt = Int(h)
    }
    func home() { if target != nil { freed = .distantPast; slow = true } }

    /// The hour to show, or nil for now.
    func step(_ now: Date, _ live: Double) -> Double? {
        guard let aim = target else { at = live; speed = 0; last = now; return nil }
        let home = freed.map { now.timeIntervalSince($0) > 2.5 } ?? false, to = home ? live : aim
        var dt = min(0.1, max(0, now.timeIntervalSince(last ?? now)))
        last = now
        while dt > 0 {
            let d = min(dt, 1 / 240.0), k = slow ? 11.0 : home ? 30.0 : 160.0
            speed += (-k * (at - to) - 2 * k.squareRoot() * speed) * d
            at += speed * d
            dt -= d
        }
        if home && abs(at - live) < 0.02 { target = nil; freed = nil; return nil }
        // At rest it is the hour itself.
        if !home && !dragging && abs(at - aim) < 0.01 && abs(speed) < 0.05 { return aim }
        return min(max(at, 0), 23.999)
    }
}

struct ScenePicker: View {
    @Binding var chosen: SceneChoice
    let ink: Color
    @State private var small: [SceneChoice: CGImage] = [:]

    var body: some View {
        ScrollView(.horizontal, showsIndicators: false) {
            HStack(spacing: 12) {
                ForEach(SceneChoice.allCases) { s in
                    Button { chosen = s } label: {
                        VStack(alignment: .leading, spacing: 7) {
                            Group {
                                if let i = small[s] { Image(decorative: i, scale: 1).interpolation(.medium).resizable() } else { Color.white.opacity(0.08) }
                            }
                            .frame(width: 118, height: 84)
                            .clipShape(RoundedRectangle(cornerRadius: 12, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(ink, lineWidth: chosen == s ? 2.5 : 0))
                            Text(s.title).font(.hedvig(13)).opacity(chosen == s ? 1 : 0.65)
                        }
                    }.buttonStyle(.plain).accessibilityIdentifier("scene-" + s.rawValue)
                }
            }.padding(.horizontal, 20)
        }
        .padding(.horizontal, -20)
        .task {
            for s in SceneChoice.allCases {
                var w = Wishes()
                w.scene = s; w.words = false
                // Each at the hour that suits it.
                let hours: [SceneChoice: Double] = [.surprise: 17.6, .weather: 10, .hills: 7, .blossoms: 13, .lanterns: 19.6, .aurora: 22, .beach: 17.4, .fireflies: 20.6]
                var ask = CardPlan(w, forecast: nil, at: Date(), look: hours[s] ?? 12, tall: true).ask
                if s == .surprise { ask.look = 0; ask.tint = 2 }
                ask.rows = Int32(PIXEL_LAND)
                small[s] = Drawing(&ask, seconds: 1).image?.cropping(to: CGRect(x: 0, y: 20, width: 276, height: 196))
                await Task.yield()
            }
        }
    }
}

struct CitySearch: View {
    let take: (Place) -> Void
    @Environment(\.dismiss) private var dismiss
    @State private var typed = ""
    @State private var found: [Place] = []
    @State private var note = "Type the name of your city."

    var body: some View {
        NavigationStack {
            List {
                ForEach(found, id: \.self) { p in
                    Button { take(p); dismiss() } label: {
                        VStack(alignment: .leading, spacing: 2) { Text(p.name).foregroundStyle(Color.primary); Text(p.region).font(.footnote).foregroundStyle(.secondary) }
                    }
                }
                if found.isEmpty { Text(note).foregroundStyle(.secondary) }
            }
            .tint(.primary)
            .navigationTitle("City").navigationBarTitleDisplayMode(.inline)
            .toolbar { ToolbarItem(placement: .cancellationAction) { Button("Close") { dismiss() } } }
            .searchable(text: $typed, placement: .navigationBarDrawer(displayMode: .always), prompt: "City")
            .task(id: typed) { await search() }
        }
    }
    private func search() async {
        let name = typed.trimmingCharacters(in: .whitespaces)
        guard name.count > 1 else { found = []; note = "Type the name of your city."; return }
        try? await Task.sleep(for: .seconds(0.35))
        if Task.isCancelled { return }
        do {
            let new = try await Forecast.find(name)
            if Task.isCancelled { return }
            found = new
            note = "No place of that name. Check the spelling, or try a larger town nearby."
        } catch { if !Task.isCancelled { found = []; note = "The search did not work. Check your connection and try again." } }
    }
}
