# Pixel Weather for Android

A home screen widget: the time, the weather and the city over the moving picture. Android 8 or newer.

- **Install:** open `PixelWeather.apk` on the phone and allow the install. Open the app, choose a city, tap "Add to home screen".
- **Shows:** the time and date, the temperature with the day's high and low, the weather, the city, and one line of what matters now: rain, snow, storms or fog within 12 hours, a sunrise or sunset within two, how warm it feels if that differs by 3 degrees, or else the next sunrise or sunset.
- **Large size:** made about square, it has the bars of the hours. Android has no dragging inside a widget, so they are tapped: the picture shows that hour of today until the sky is tapped. Then it glides back to now, with the light and the land changing on the way.
- **Clock:** 12 hours with am/pm, or 24. It starts as the phone has it, and a switch in the app changes it.
- **Colours:** follow the wallpaper: Android tells apps its colours, never the picture. A new wallpaper shows within a minute. "Match my wallpaper" in the app turns it off.
- **Moon:** has its real phase. It crosses the sky from sunset to sunrise, which is only for looks: the real one keeps other hours.
- **Resize:** hold the widget and drag its edges. The pencil there changes the city.
- **Tap:** opens the phone's alarms, or returns to now from another hour.
- **Updates:** when opened, at most once a day, the app asks GitHub for the number of the latest version, and shows a button if there is a newer one. "Check for updates" turns it off.
- **Movement:** can be switched off in the app. It rests while the widget is out of sight and while Battery Saver is on.

## How it moves

Android widgets cannot draw by themselves; they show pictures that an app hands over, up to about 15 MB on a 1080 by 2400 screen. So the app draws one loop of 2.4 seconds (1.2 in rain and snow) and the home screen plays it. Only what moves is in the loop. In a normal minute only the clock is drawn again; the loop is redrawn every 3 to 10 minutes, and every minute in rain and snow.

Measured on a moto g73 5G (Android 14): the lake moves 10 times a second, rain and snow about 9. While the home screen is in view, playing takes 140 to 260 ms of one processor core a second (the phone has eight), against 8 ms with the movement off, and nothing measurable behind another app. There is no lightning.

## Building

`build.ps1` needs a JDK 17 and Google's command-line tools in `mobile/.sdk` (build-tools 34.0.0, platform android-34). `signing/` is made on the first build and is not in git. Keep a copy of it: without it, an update cannot be installed over an earlier version.

`Facts.java` and `Version.java` have twins in `src/` (`Facts.cs`, `Update.cs`): change both. `tests/port.py` makes `Scene.java` and `Overlay.java` from the C# in `src/`; do not edit them by hand. `Golden.java` compares them with the original, `Seam.java` checks that the loops close, `FactsTest.java` checks the moon and the line, `Moons.java` draws the moon to look at, and the scripts try the app on a phone over USB.
