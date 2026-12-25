import SwiftUI

@main
struct PixelApp: App {
    var body: some Scene { WindowGroup { Home() } }
}

/// The same moving picture as in the widget, and how to add that.
struct Home: View {
    private let start = Date(timeIntervalSinceNow: -60)

    var body: some View {
        VStack(spacing: 24) {
            Text("Pixel Weather test").font(.title2.bold())
            MovingPicture(rate: 8, start: start, size: CGSize(width: 300, height: 308))
                .clipShape(RoundedRectangle(cornerRadius: 24, style: .continuous))
            Text("Is the water moving above?\n\nThen hold an empty spot on the home screen, tap Edit, Add Widget, and look for Pixel Weather. Try Test A in the large size first, then Test B.")
                .multilineTextAlignment(.center)
            Text("iOS " + UIDevice.current.systemVersion).foregroundStyle(.secondary)
        }
        .padding(24)
    }
}
