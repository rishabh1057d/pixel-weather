import SwiftUI

/// A picture that moves inside a widget, where nothing but a timer's text may.
///
/// The timers are written in a font whose digits are blinds: a full square for one second out of five, empty for the
/// other four. Used as a mask, such a timer shows what is behind it for that second. Every picture lies over the one
/// before it and has a timer that starts a little later, so they appear one after another. The idea is Bryce
/// Bostwick's (github.com/brycebostwick/WidgetAnimation).
struct MovingPicture: View {
    static let seconds = 5
    /// Pictures a second: 8, 4, 2 or 1.
    let rate: Int
    /// Any moment that has passed. All timers count from it.
    let start: Date
    let size: CGSize

    var body: some View {
        ZStack {
            still(0)
            ForEach(0..<Self.seconds, id: \.self) { second in
                ZStack {
                    still(second * 8)
                    ForEach(1..<max(rate, 2), id: \.self) { i in
                        if i < rate {
                            still(second * 8 + i * 8 / rate)
                                .mask(Blind(opens: start + Double(second) + Double(i) / Double(rate), size: size))
                        }
                    }
                }
                // The whole second goes away at once, so that the next one is not hidden by it.
                .mask(Blind(opens: start + Double(second), size: size))
            }
        }
        .frame(width: size.width, height: size.height)
        .clipped()
    }

    private func still(_ i: Int) -> some View {
        Image(uiImage: Self.picture(i))
            .interpolation(.none)
            .resizable()
            .scaledToFill()
            .frame(width: size.width, height: size.height)
            .clipped()
    }

    private static func picture(_ i: Int) -> UIImage {
        let name = String(format: "frame%02d", i)
        guard let path = Bundle.main.path(forResource: name, ofType: "png"), let image = UIImage(contentsOfFile: path) else { return UIImage() }
        return image
    }
}

/// Open for a second from `opens` on, and again every five seconds.
struct Blind: View {
    let opens: Date
    let size: CGSize

    var body: some View {
        let side = max(size.width, size.height)
        // Room for nine characters, of which only the last one, the seconds, lies over the picture.
        Text(opens, style: .timer)
            .font(.custom("PixelBlinds-Regular", fixedSize: side))
            .lineLimit(1)
            .multilineTextAlignment(.trailing)
            .frame(width: side * 9, height: side, alignment: .trailing)
            .offset(x: -side * 4)
            .frame(width: size.width, height: size.height)
            .clipped()
    }
}
