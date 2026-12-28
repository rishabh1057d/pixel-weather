# Pixel Weather on an iPhone

An app and a home screen widget with the picture of the Windows widget, and six scenes of its own: misty hills, blossoms, lanterns, northern lights, a beach and fireflies. All of them live through the same day and the same weather. The words stand where the Android widget has them. It is a test: there is no download yet.

- `Core/Scene.hpp` and `Core/Overlay.hpp` are made from `src/*.cs` by `tools/port.py`. Never edit them. `tools/Reference.cs` and `tools/compare.cpp` prove that they draw the same, cell by cell.
- `Core/Extra.hpp` has the iPhone's own scenes, `Core/pixel.h` is what Swift sees of it all.
- `Core/Own.hpp` has the small things that make a card somebody's own: two people on a jetty with their puppy, a house on the other shore whose windows light up in the evening of another city, shooting stars, stars of one's own, and special days with lanterns or with balloons and fireworks. Each can be switched off in the app.
- Special days and one's own stars are read from `Shared/Personal.json`. **It is empty here, and stays so**: fill it in inside the finished app, as `Shared/Personal.swift` says, so that nobody's birthday ends up in the open.
- `Shared/MovingPicture.swift` explains how a widget can move. The idea is from [WidgetAnimation](https://github.com/brycebostwick/WidgetAnimation) by Bryce Bostwick. The picture is a loop of five seconds; `tools/fonts.py` makes the fonts for it.
- A widget cannot be dragged, only touched: on the large one, touching a bar glides to its hour, and touching the sky goes back. The glide is a row of pictures that each appear once, see `Glide`. In the app the hour can be dragged, too.
- `Shared/Facts.swift` is `src/Facts.cs` once more: change both. `tools/FactsTest.swift` has the cases.
- `Shared/Wishes.swift` hands the settings from the app to the widget. If the program that signs the app does not allow that, the widget is set by holding it and tapping *Edit Widget*.
- `.github/workflows/iphone.yml` builds the app on GitHub, with **Xcode 16.4 on purpose**: people report that widgets built with Xcode 26.1 or later stand still on iOS 26.1 and later. The file is not signed for a phone. A program such as Sideloadly signs it with a free Apple account, for 7 days at a time. It also uses the app and the widget on a simulated phone and keeps pictures and a film of that.

The widget talks to Open-Meteo and to nobody else.
