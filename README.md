# Pixel Weather

A small pixel world for your desktop and phone that shows the time and the weather where you are. The sun, the light, the clouds, the rain and every colour follow the real hour and the real forecast.

![Four hours of weather](docs/screenshot.png)

## Download

| | File | Needs |
|---|---|---|
| **Windows** | [PixelWeather.zip](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather.zip) | Windows 10 or 11 |
| **Linux** | [PixelWeather-linux.tar.gz](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather-linux.tar.gz) | 64-bit Intel or AMD, a system from 2022 or later |
| **Android** | [PixelWeather.apk](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather.apk) | Android 8 or newer |

On a PC the widget is one file: about 200 KB on Windows, 2.2 MB on Linux. Versions after 1.0.4 have a second one beside it, for the terminal. No browser inside, nothing to install.

## Start on Windows

1. Download `PixelWeather.zip` and **unzip it** (right-click, *Extract All*) into a folder you will keep, such as `Documents\PixelWeather`.
2. Double-click `PixelWeather.exe`.
3. Type your city, press Enter, pick it from the list, and press OK.

**"Windows protected your PC"?** The program is not signed, because a certificate costs money every year. Choose *More info*, then *Run anyway*, if you trust where you got it. A PC with *Smart App Control* turned on may refuse it completely. You can also build it yourself, see below.

It needs Windows 10 or 11 with .NET Framework 4.8, which is part of Windows 11 and of up-to-date Windows 10.

## Start on Linux

1. Unpack `PixelWeather-linux.tar.gz` into a folder you will keep.
2. Double-click `PixelWeather` in it, or run `./PixelWeather` in a terminal.
3. Type your city, press Enter, pick it from the list, and press OK.

It needs a 64-bit Intel or AMD PC, a system from 2022 or later (glibc 2.34: Ubuntu 22.04, Mint 21, Debian 12, Fedora 36 or newer), and GTK 3 for its menu, which most desktops have.

It is the same widget, drawn by the same code. What differs:

- Its menu and city window look like the rest of your desktop.
- It is an X11 program, so a Wayland desktop shows it through Xwayland. There it cannot see all other windows, so it may go on drawing while covered.
- Wallpaper colours work on GNOME, KDE Plasma and XFCE, and on simple desktops that announce their wallpaper the usual way.
- In WSL it is an ordinary window among the others, not one that stays on the desktop.

So far it has been run on Ubuntu 24.04 in WSL only, on a test desktop, not on a PC with Linux installed.

## Start in a terminal

The same picture, in characters. In versions after 1.0.4, `PixelWeatherTerminal` lies beside the widget in the Windows and Linux downloads. Run it in a terminal:

```
PixelWeatherTerminal          (on Linux: ./PixelWeatherTerminal)
```

The first time it takes over the widget's city, or asks for one. Press `?` for its keys: the arrows look through the day, `C` changes the city, `Q` quits. It fills the window, so a larger window shows more of the picture; the least is 38 by 20 characters.

`PixelWeatherTerminal --once` draws one picture and leaves it standing, and `--help` lists the rest. It looks best in a terminal with all colours, such as Windows Terminal. It keeps its settings in a folder called `terminal` beside the widget's, does not follow the wallpaper, and cannot know when its window is covered, so it goes on drawing then. `A` turns the movement off.

## Start on Android

1. Open `PixelWeather.apk` on the phone and allow the install.
2. Open the app, choose a city, and tap *Add to home screen*.
3. Hold the widget to resize it. Made about square, it also shows the hours of the day.

More about it in [mobile/android](mobile/android/README.md).

<img src="docs/screenshot-android.png" width="320" alt="The widget on an Android phone">

## Update

Your city and settings stay in each case.

- **Windows:** right-click the widget and choose *Exit*. Download [PixelWeather.zip](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather.zip), unzip it, copy the new `PixelWeather.exe` over the old one, and start it.
- **Linux:** right-click the widget and choose *Exit*. Download [PixelWeather-linux.tar.gz](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather-linux.tar.gz), unpack it, copy the new `PixelWeather` over the old one, and start it.
- **Android:** download [PixelWeather.apk](https://github.com/rishabh1057d/pixel-weather/releases/latest/download/PixelWeather.apk) on the phone and open it. Do not remove the old app first. The widget stays where it is.

Put the new program in the same folder as the old one: the settings are kept beside it.

**From 1.0.3 on, it tells you.** Once a day it asks GitHub for the number of the latest version. If there is a newer one, a small dot appears in the corner of the card and the right-click menu starts with *Update available*, which opens the download page. The Android app looks when you open it, and shows a button there. *Check for updates* turns this off. Versions 1.0 to 1.0.2 cannot tell you, so update those once by hand.

[Nightly versions](https://github.com/rishabh1057d/pixel-weather/releases/tag/nightly) are built from the newest code, for trying out.

## Use on a PC

- **Move it:** drag the picture.
- **Resize it:** drag an edge or a corner. It leans towards 276, 552 and 828 px, which are the sharpest.
- **Look through the day:** drag along the bars at the bottom. Click the sky to return to now.
- **It shows:** the city, the weather, the day's high and low, the date, and one line of what matters now, such as "Rain at 4 pm", "Feels like" or the next sunrise. The moon has its real phase, and crosses the sky from sunset to sunrise.
- **Its colours follow your wallpaper:** nights, mornings, sunsets, rain and snow take on its hues, and change when it does. Turn off *Match my wallpaper* in the right-click menu for the original colours. A moving wallpaper from another program is not seen; it goes by the one set in Windows.
- **Everything else:** right-click. Sizes, temperature or time as the big numbers, °C or °F, 12 (with am/pm) or 24 hours, city, always on top, lock, animation, start with Windows (on Linux: start when I log in), exit.
- **Lost it?** Start the program again and it comes to the front.

**To remove it:** turn off *Start with Windows* (*Start when I log in*) in the menu, choose *Exit*, and delete the folder.

## How light it is

**Windows,** measured over ten minutes on a laptop with an i5-13450HX (16 threads), while also being dragged about now and then:

- **Memory:** 25 to 31 MB, and steady.
- **Processor:** 0.2% of the whole in clear weather, 0.4% in rain, and practically none while covered.
- **Graphics card:** Windows lists no use by the widget itself. Windows does a little work to put it on the screen, too little to tell apart from the rest.

**Linux,** measured for some seconds at a time in WSL on the same laptop: 11 to 13 MB, about 21 MB after a lot of looking through the hours, and 2% (3% in rain) of one of the 16 threads. Practically none while covered.

It draws 12 frames a second (24 in rain), and nothing at all while other windows cover it, the PC is locked or the screen is off. Battery saver halves the rate. *Animation* in the menu turns the movement off.

## Privacy

It sends the name you search for, and your city's position rounded to about a kilometre, to [Open-Meteo](https://open-meteo.com) for the forecast, once an hour. Once a day it asks GitHub for the number of the latest version, which *Check for updates* turns off. There is no account, no tracking and no other connection. The wallpaper is only looked at on your PC. Settings stay in the program's own folder, or on Linux in `~/.config/pixelweather` if that folder cannot be written to.

## Build it yourself

**Windows:** double-click `build.bat`. It uses the C# compiler that is already part of Windows, and builds the widget and the terminal version.

**Linux:** `linux/build.sh` (`linux/build.sh terminal` for the terminal version), with gcc and the .NET 10 SDK unpacked in `~/pixelweather-build/sdk`. The result needs no .NET.

`tests/README.md` tells how the picture is checked, cell by cell, against the original (without a wallpaper's colours).

## Credits

Made by [rishabh1057d](https://github.com/rishabh1057d). For the scene, font, weather data and licences, see [NOTICE.md](NOTICE.md).
