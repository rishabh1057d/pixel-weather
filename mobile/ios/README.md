# Pixel Weather on an iPhone: a test

It answers one question: does the water move in a home screen widget? There is no weather in it yet, only five seconds of a clear night that repeat, and a clock.

- `Widget/MovingPicture.swift` explains how the picture moves. The idea is from [WidgetAnimation](https://github.com/brycebostwick/WidgetAnimation) by Bryce Bostwick.
- `tools/Frames.cs` draws the pictures in `Widget/Frames` with the scene of the Windows widget. `tools/fonts.py` makes the font.
- `.github/workflows/iphone.yml` builds `PixelWeather.ipa` on GitHub, with **Xcode 16.4 on purpose**: people report that widgets built with Xcode 26.1 or later stand still on iOS 26.1 and later. The file is not signed. A program such as Sideloadly signs it with a free Apple account, for 7 days at a time.
