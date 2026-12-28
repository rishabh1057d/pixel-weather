import XCTest

/// Uses the app and the widget as a person would, and takes pictures on the way.
class Look: XCTestCase {
    let app = XCUIApplication()
    let home = XCUIApplication(bundleIdentifier: "com.apple.springboard")

    override func setUp() { continueAfterFailure = true }
    func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot())
        a.name = name; a.lifetime = .keepAlways
        add(a)
    }
    func rest(_ s: Double) { Thread.sleep(forTimeInterval: s) }

    /// Chooses a city.
    func makeYours() {
        app.launch()
        rest(3); shot("app-first")
        choose("Jaipur", with: "city")
        rest(4); shot("app-yours")
    }
    func choose(_ name: String, with button: String) {
        let city = app.buttons[button]
        for _ in 0..<6 where !city.exists || !city.isHittable { drag(-0.2) }
        XCTAssert(city.waitForExistence(timeout: 5))
        city.tap()
        let field = app.searchFields.firstMatch
        XCTAssert(field.waitForExistence(timeout: 5))
        field.tap()
        // The keyboard explains itself once.
        let go = app.buttons["Continue"].firstMatch
        if go.waitForExistence(timeout: 2) { go.tap(); rest(1) }
        field.typeText(name)
        let first = app.staticTexts[name].firstMatch
        XCTAssert(first.waitForExistence(timeout: 20))
        rest(1); shot("app-city-" + name); first.tap()
        rest(2)
    }
    /// Moves what is under the card, by a part of the screen.
    func drag(_ by: Double) {
        let from = app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: by < 0 ? 0.9 : 0.64))
        from.press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: (by < 0 ? 0.9 : 0.64) + by)))
    }
}

final class AppLook: Look {
    func testApp() {
        makeYours()
        let card = app.descendants(matching: .any)["card"].firstMatch
        XCTAssert(card.waitForExistence(timeout: 5))
        let from = card.coordinate(withNormalizedOffset: CGVector(dx: 0.3, dy: 0.7))
        for (i, x) in [0.35, 0.55, 0.8].enumerated() {
            from.press(forDuration: 0.05, thenDragTo: card.coordinate(withNormalizedOffset: CGVector(dx: x, dy: 0.7)), withVelocity: .slow, thenHoldForDuration: 0.6)
            shot("app-drag-\(i)")
        }
        rest(6); shot("app-back-to-now")
        // A touch on the bars goes there slowly enough to watch, and one on the sky goes back.
        for (n, x) in [(20, 0.8), (6, 0.29)] {
            card.coordinate(withNormalizedOffset: CGVector(dx: x, dy: 0.93)).tap()
            for i in 0..<5 { shot("app-glide-\(n)-\(i)"); rest(0.15) }
            rest(1.5); shot("app-glide-\(n)-there")
        }
        card.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.55)).tap(); rest(3); shot("app-reset")
        // The small things, one by one, and another city for the house.
        choose("Tokyo", with: "other"); shot("app-other")
        for name in ["Two on the jetty", "The puppy", "Shooting stars", "Your own stars", "Special days"] {
            let one = app.switches[name].firstMatch
            for _ in 0..<5 where !one.exists || one.frame.maxY > app.frame.height - 40 { drag(-0.2) }
            for _ in 0..<5 where one.exists && one.frame.minY < card.frame.maxY + 8 { drag(0.15) }
            XCTAssert(one.exists, name)
            one.coordinate(withNormalizedOffset: CGVector(dx: 0.93, dy: 0.5)).tap(); rest(0.8)
            XCTAssertEqual(one.value as? String, "0", name)
            shot("app-without-" + name)
            one.coordinate(withNormalizedOffset: CGVector(dx: 0.93, dy: 0.5)).tap(); rest(0.5)
        }
        // Back up to the scenes, and along their row.
        let any = app.buttons["scene-surprise"], width = app.frame.width
        for _ in 0..<9 where !any.exists || any.frame.minY < card.frame.maxY {
            app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.62)).press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.9)))
        }
        for s in ["weather", "hills", "blossoms", "lanterns", "aurora", "beach", "fireflies"] {
            let b = app.buttons["scene-" + s]
            for _ in 0..<6 where !b.exists || b.frame.midX > width - 40 {
                let y = any.exists ? any.frame.midY : app.buttons["scene-hills"].exists ? app.buttons["scene-hills"].frame.midY : app.buttons["scene-lanterns"].frame.midY
                let from = app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: width * 0.8, dy: y))
                from.press(forDuration: 0.05, thenDragTo: from.withOffset(CGVector(dx: -width * 0.4, dy: 0)))
            }
            b.tap(); rest(1.5); shot("app-scene-" + s)
        }
    }
}

final class WidgetLook: Look {
    private func addWidget(large: Bool) {
        home.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.72)).press(forDuration: 2.2)
        rest(1)
        let edit = home.buttons["Edit"]
        if edit.waitForExistence(timeout: 4) { edit.tap() }
        let more = home.buttons["Add Widget"].exists ? home.buttons["Add Widget"] : home.buttons["Add Widget\u{2026}"]
        if more.waitForExistence(timeout: 4) { more.tap() }
        // The App Library, on a page nearby, has a search field too.
        let search = home.searchFields.matching(NSPredicate(format: "placeholderValue CONTAINS 'Widget'")).firstMatch
        guard search.waitForExistence(timeout: 10) else { shot("no-search"); print(home.debugDescription); return XCTFail("no search") }
        search.tap()
        // The keyboard explains itself once.
        let go = home.buttons["Continue"].firstMatch
        if go.waitForExistence(timeout: 3) { go.tap(); rest(1) }
        search.typeText("Pixel")
        rest(3); shot("gallery-search")
        // The icon of the app has the same name.
        let named = home.descendants(matching: .any).matching(NSPredicate(format: "label BEGINSWITH 'Pixel Weather'")).allElementsBoundByIndex
        guard let row = named.last(where: { $0.elementType != .icon && $0.isHittable }) else { print(home.debugDescription); return XCTFail("not in the list") }
        row.tap()
        rest(5); shot("gallery-medium")
        if large {
            // The dots under the preview say which size it is. A swipe is not always taken.
            let dots = home.pageIndicators.firstMatch
            for _ in 0..<4 {
                home.coordinate(withNormalizedOffset: CGVector(dx: 0.9, dy: 0.55)).press(forDuration: 0.05, thenDragTo: home.coordinate(withNormalizedOffset: CGVector(dx: 0.05, dy: 0.55)), withVelocity: .fast, thenHoldForDuration: 0)
                rest(1.5)
                if !dots.exists || "\(dots.value ?? "")".contains("2 of") { break }
            }
            rest(3); shot("gallery-large")
        }
        let adds = home.buttons.matching(NSPredicate(format: "label CONTAINS 'Add Widget'")).allElementsBoundByIndex
        guard let add = adds.last(where: { $0.isHittable }) else { print(home.debugDescription); return XCTFail("no button to add it") }
        add.tap()
        rest(2)
        let done = home.buttons["Done"]
        if done.waitForExistence(timeout: 4) { done.tap() } else { XCUIDevice.shared.press(.home) }
        rest(2)
    }

    func testWidget() {
        makeYours()
        rest(3)
        // To the page of the app, to the first one, and to the second, which has room.
        XCUIDevice.shared.press(.home); rest(2)
        XCUIDevice.shared.press(.home); rest(2)
        home.swipeLeft(); rest(2); shot("home-second")
        addWidget(large: true)
        for i in 0..<4 { rest(i == 0 ? 6 : 0.7); shot("widget-large-\(i)") }
        // The bars, wherever the widget has come to lie.
        let card = home.descendants(matching: .any).matching(NSPredicate(format: "label CONTAINS '6 pm' OR label CONTAINS[c] 'Pixel Weather'"))
        print("found \(card.count) parts of the widget")
        let hour = home.buttons["6 pm"].firstMatch
        if hour.waitForExistence(timeout: 5) {
            hour.tap(); rest(6); shot("widget-touched-18")
            home.buttons["1 pm"].firstMatch.tap(); rest(6); shot("widget-touched-13")
            home.buttons["10 pm"].firstMatch.tap(); rest(6); shot("widget-touched-22")
            home.buttons["Now"].firstMatch.tap(); rest(6); shot("widget-sky")
            home.buttons["6 am"].firstMatch.tap(); rest(6); shot("widget-touched-6")
            rest(26); shot("widget-back-to-now")
        } else { print(home.debugDescription); XCTFail("no hours to touch") }
        XCUIDevice.shared.press(.home); rest(2)
        XCUIDevice.shared.press(.home); rest(2)
        addWidget(large: false)
        rest(6); shot("widget-both")
        // Settings of its own, for when those of the app do not reach it.
        let small = home.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.19))
        small.press(forDuration: 1.6); rest(1)
        let own = home.buttons["Edit Widget"].firstMatch
        guard own.waitForExistence(timeout: 5) else { shot("no-edit"); print(home.debugDescription); return XCTFail("no Edit Widget") }
        own.tap(); rest(2); shot("edit-widget")
        let scene = home.descendants(matching: .any).matching(NSPredicate(format: "label CONTAINS 'As in the app'")).firstMatch
        // The phone may take its time to fetch what can be set.
        if scene.waitForExistence(timeout: 25) {
            shot("edit-ready")
            scene.tap(); rest(2); shot("edit-scene")
            let one = home.descendants(matching: .any).matching(NSPredicate(format: "label == 'Lanterns'")).firstMatch
            if one.waitForExistence(timeout: 4) { one.tap(); rest(1) } else { print(home.debugDescription); XCTFail("no lanterns") }
        } else { print(home.debugDescription); XCTFail("no scene to set") }
        shot("edit-done")
        XCUIDevice.shared.press(.home); rest(6); shot("widget-lanterns")
        rest(8)
    }
}
