# Pixel Weather 1.0.4

**Fixed on Windows:** the picture could stand still although nothing covered it. Some programs, such as overlays of graphics cards and screen recorders, keep an unseen window over the whole screen, and the widget took it for a real one.

**Also fixed on Windows:** the widget could still disappear while the desktop's right-click menu was open. The fix in 1.0.3 did not work on every PC.

**Fixed on Linux:** the temperature, and city names in some scripts, were missing on systems with a new FreeType, such as Arch. On GNOME the widget no longer shows over other windows while you switch workspaces.

**New on Windows, Linux and Android:** the moon crosses the sky from sunset to sunrise.

Thanks to Kaustubh and Komali0208, who sent in fixes for this version.

## How to update from an older version

If you have 1.0.3, the widget tells you about this version. Versions 1.0 to 1.0.2 cannot, so update those by hand. Your city and settings stay.

- **Windows:** right-click the widget and choose *Exit*. Unzip the new `PixelWeather.zip`, copy `PixelWeather.exe` over the old one, and start it.
- **Linux:** right-click the widget and choose *Exit*. Unpack the new `PixelWeather-linux.tar.gz`, copy `PixelWeather` over the old one, and start it.
- **Android:** open the new `PixelWeather.apk` on the phone. Do not remove the old app first.

---

**Pixel Weather** is a pixel landscape for your desktop and phone that follows the real hour and the real forecast.

- The sun, the light, rain, snow and the moon's real phase, always moving
- The date, the day's high and low, and one line of what matters now, such as "Rain at 4 pm"
- A 12-hour clock with am/pm, or 24 hours
- Look through the day along the bars, and click the sky to return to now
- Colours that follow your wallpaper, which can be turned off

**Windows 10 and 11:** download `PixelWeather.zip`, unzip it, and double-click `PixelWeather.exe`. Windows may warn that the program is not signed: choose *More info*, then *Run anyway*.

**Linux:** download `PixelWeather-linux.tar.gz`, unpack it, and start `PixelWeather`. It needs a 64-bit Intel or AMD PC with a system from 2022 or later. It has been tested on Ubuntu 24.04 in WSL, and in a GNOME session.

**Android 8 or newer:** download `PixelWeather.apk`, open it on the phone and allow the install. Then open the app, choose a city, and tap *Add to home screen*.

Credits are in `NOTICE.md`.
