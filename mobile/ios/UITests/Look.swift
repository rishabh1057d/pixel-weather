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

    /// Types a name and chooses a city.
    func makeYours() {
        app.launch()
        rest(3); shot("app-first")
        let name = app.textFields["name"]
        for _ in 0..<4 where !name.isHittable { app.scrollViews.firstMatch.swipeUp() }
        XCTAssert(name.waitForExistence(timeout: 5))
        name.tap(); name.typeText("Her Name\n")
        app.buttons["city"].tap()
        let field = app.searchFields.firstMatch
        XCTAssert(field.waitForExistence(timeout: 5))
        field.tap(); field.typeText("Jaipur")
        let first = app.staticTexts["Jaipur"].firstMatch
        XCTAssert(first.waitForExistence(timeout: 20))
        rest(1); shot("app-city"); first.tap()
        rest(4); shot("app-yours")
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
        for s in ["weather", "blossoms", "lanterns", "aurora", "beach", "fireflies"] {
            let b = app.buttons["scene-" + s]
            for _ in 0..<6 where !b.isHittable { app.scrollViews.firstMatch.swipeDown(); app.scrollViews.element(boundBy: 1).swipeLeft(velocity: .slow) }
            if b.isHittable { b.tap(); rest(1.2); shot("app-scene-" + s) } else { XCTFail("no scene " + s) }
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
        let search = home.searchFields.firstMatch
        XCTAssert(search.waitForExistence(timeout: 10))
        search.tap()
        // The keyboard explains itself once.
        let go = home.buttons["Continue"].firstMatch
        if go.waitForExistence(timeout: 4) { go.tap(); rest(1) }
        search.tap(); search.typeText("Pixel")
        rest(2)
        let row = home.staticTexts["Pixel Weather"].firstMatch
        if row.waitForExistence(timeout: 8) { row.tap() } else { shot("no-row"); print(home.debugDescription) }
        rest(3); shot("gallery-medium")
        if large { home.swipeLeft(); rest(2); shot("gallery-large") }
        let add = home.buttons.matching(NSPredicate(format: "label CONTAINS[c] 'Add Widget'")).firstMatch
        if add.waitForExistence(timeout: 5) { add.tap() } else { shot("no-add"); print(home.debugDescription) }
        rest(2)
        let done = home.buttons["Done"]
        if done.waitForExistence(timeout: 4) { done.tap() } else { XCUIDevice.shared.press(.home) }
        rest(2)
    }

    func testWidget() {
        makeYours()
        rest(3)
        XCUIDevice.shared.press(.home); rest(1)
        home.swipeLeft(); rest(1)
        addWidget(large: true)
        for i in 0..<4 { rest(i == 0 ? 6 : 0.7); shot("widget-large-\(i)") }
        // The bars, wherever the widget has come to lie.
        let card = home.descendants(matching: .any).matching(NSPredicate(format: "label CONTAINS '6 pm' OR label CONTAINS[c] 'Pixel Weather'"))
        print("found \(card.count) parts of the widget")
        let hour = home.buttons["6 pm"].firstMatch
        if hour.waitForExistence(timeout: 5) {
            hour.tap(); rest(3); shot("widget-touched-18")
            home.buttons["1 pm"].firstMatch.tap(); rest(3); shot("widget-touched-13")
            rest(30); shot("widget-back-to-now")
        } else { print(home.debugDescription); XCTFail("no hours to touch") }
        addWidget(large: false)
        rest(6); shot("widget-both")
        rest(10)
    }
}
