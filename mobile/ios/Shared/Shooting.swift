import SwiftUI

/// The way of one shooting star, in cells of the card. Its light runs along it in a few steps, and goes out the same way.
struct Shot {
    static let steps = 7, step = 0.07
    let cells: [CGPoint]
    /// In a widget: a moment that has passed, from which its timers count.
    var since = Date.distantPast

    /// Nil by day, and when the sky is covered.
    init?(_ plan: CardPlan) {
        var ask = plan.ask, way = [Int16](repeating: 0, count: 120)
        let n = Int(pixel_shot(&ask, UInt32.random(in: 0 ... .max), &way, 120))
        guard n > Self.steps else { return nil }
        cells = (0..<n).map { CGPoint(x: Double(way[$0 * 2]), y: Double(way[$0 * 2 + 1])) }
    }
    /// One step of it, as a shape, and the square that holds it.
    func part(_ i: Int, _ cell: CGFloat) -> (Path, CGRect) {
        var p = Path()
        let from = cells.count * i / Self.steps, to = cells.count * (i + 1) / Self.steps
        for k in from..<to {
            // It grows brighter, which is wider, towards its end.
            let wide: CGFloat = i > 2 ? 2 : 1
            p.addRect(CGRect(x: cells[k].x * cell, y: cells[k].y * cell, width: wide * cell, height: (i > 4 ? 2 : 1) * cell))
        }
        return (p, p.boundingRect)
    }
}

/// Shooting stars in a widget. Each has timers in a font that shows a square for one second, in four minutes out of ten,
/// see PixelRare in tools/fonts.py; and each starts its count at another time, so that nobody knows when the next one falls.
struct Shooting: View {
    let shots: [Shot]
    let ink: Color
    let cell: CGFloat

    var body: some View {
        ZStack(alignment: .topLeading) {
            Color.clear
            ForEach(shots.indices, id: \.self) { n in
                ForEach(0..<Shot.steps, id: \.self) { i in
                    let (path, box) = shots[n].part(i, cell)
                    path.offsetBy(dx: -box.minX, dy: -box.minY).fill(ink)
                        .frame(width: box.width, height: box.height)
                        .mask(Shutter(timer: shots[n].since + Double(i) * Shot.step, font: "PixelRare-Regular", size: box.size))
                        .offset(x: box.minX, y: box.minY)
                }
            }
        }
        .accessibilityHidden(true)
    }
}

/// Now and then one falls in the app, too.
@MainActor
final class Falling: ObservableObject {
    private var shot: Shot?, began = Date.distantPast, next = Date() + Double.random(in: 2...8)

    func draw(_ into: GraphicsContext, _ plan: CardPlan, _ now: Date, _ cell: CGFloat) {
        if now > next {
            shot = Shot(plan); began = now
            next = now + Double.random(in: 7...28)
        }
        guard let shot else { return }
        let t = now.timeIntervalSince(began)
        for i in 0..<Shot.steps where t >= Double(i) * Shot.step && t < Double(i) * Shot.step + 0.9 { into.fill(shot.part(i, cell).0, with: .color(plan.ink)) }
        if t > 2 { self.shot = nil }
    }
}
