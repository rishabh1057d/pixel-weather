# Guidelines for agents

Pixel Weather is one weather widget in three ports: Windows, Linux and Android. A fourth, in `terminal/`, draws it in characters on Windows and Linux. They should look the same and say the same. Most mistakes here come from changing one port and forgetting the others, so start with the map below.

## The ports

| | Windows | Linux | Android |
|---|---|---|---|
| **Code** | `src/` | `linux/`, and eight files of `src/` | `mobile/android/` |
| **Language** | C# 5, .NET Framework 4.8 | C#, .NET 10 NativeAOT | Java 11 without Gradle, API 26 and up |
| **Drawn with** | Win32 layered window, GDI+ | X11 (Xwayland on Wayland), FreeType | pictures handed to the home screen as a loop |
| **Build** | `build.bat` | `linux/build.sh` | `mobile/android/build.ps1` |
| **Package** | `package.ps1` | `linux/package.sh` | the same `build.ps1` |

### How they share code

- **Shared by Windows and Linux:** `Scene.cs`, `Overlay.cs`, `Facts.cs`, `Weather.cs`, `Settings.cs`, `Update.cs`, `Presenter.cs` and `WidgetWindow.cs` in `src/`. One edit changes both.
- **Twins:** `Desktop.cs`, `Http.cs`, `Lettering.cs`, `Native.cs`, `Program.cs`, `Startup.cs`, `Surface.cs` and `Wallpaper.cs` exist in both `src/` and `linux/`. They do the same job on each system. `src/SetupDialog.cs` is the twin of the city window in `linux/Dialogs.cs`.
- **The terminal version:** `terminal/` is C# 5 as well, since Windows' own compiler builds it. It takes `Scene.cs`, `Overlay.cs`, `Facts.cs`, `Weather.cs`, `Settings.cs` and `Update.cs` from `src/`, and `Http.cs` and `Startup.cs` of each system. `Windows.cs` and `Linux.cs` in it are twins. `Widget.cs` follows `src/WidgetWindow.cs` (the words, the hour's spring, fetching) and `Card.cs` follows how `src/Presenter.cs` picks its inks: change both sides.
- **Made for Android by a script:** `Scene.java` and `Overlay.java` come from the C#. Never edit them. Change the C#, then run `python3 mobile/android/tests/port.py`. If the script says `not found`, the C# it looks for has changed: update the script too.
- **Copied to Android by hand:** change both sides.

| C# in `src/` | Java in `mobile/android/src/app/pixelweather/` |
|---|---|
| `Facts.cs` | `Facts.java` |
| `Update.cs` | `Version.java` (comparing), `Updates.java` (asking) |
| `Weather.cs` | `Forecast.java` |
| `Wallpaper.cs` | `Wallpaper.java` |

### What to change where

- **The picture or its colours:** `src/Scene.cs` or `src/Overlay.cs`, then `port.py`.
- **The line of what matters now, the moon:** `Facts.cs` and `Facts.java`, with a case in both `FactsTest` files.
- **Reading the forecast:** `Weather.cs` and `Forecast.java`.
- **The menu or a setting:** `Settings.cs` and `WidgetWindow.cs` cover both PCs. Android has its own in `SettingsActivity.java`.
- **A new file in `src/`:** `build.bat` takes every file there for the widget, but names those of the terminal version; so does `terminal/PixelWeatherTerminal.csproj`. Linux does not: if it needs the file, add it to `linux/PixelWeather.csproj`. Add it to `linux/tests/Tests.csproj` and `tests/build.ps1` if the tests need it.

If a change cannot or should not reach every port, say so in the pull request.

## Rules

- **C# 5 only in `src/`.** Windows' own compiler builds it, so no `$"..."`, `?.`, `nameof`, `=>` members or `out var`. A Linux build will not warn you. `linux/` may use newer C#.
- **No Linux code in `src/`,** and no Windows code in the eight shared files. What needs the system goes in a twin.
- **No new dependencies.** No NuGet packages, no AndroidX, no Gradle. The programs are small on purpose.
- **Keep it light.** Nothing is drawn while the widget is covered, locked away or on a dark screen. On Linux, GTK, curl and image loading run in a helper process (`Child.cs`), so they never stay in the widget's memory.
- **The Linux program must run on glibc 2.34.** `linux/build.sh` stops if it would need another version.
- **System libraries change.** `linux/Lettering.cs` reads FreeType's structures directly, and CI has an older FreeType than rolling distros such as Arch. After changing it, run `Tests large` on a new FreeType too.
- **Desktops differ.** The tests run under openbox, which behaves unlike GNOME or KDE. After changing the window's type, layer or states in `linux/Desktop.cs`, try GNOME too, with a switch between workspaces.
- **Privacy.** The widget talks to Open-Meteo and to GitHub (for the latest version number), and to nobody else. Positions are sent with two decimals at most. No tracking. If this changes, the Privacy part of `README.md` must too.
- **Polar days are real.** Open-Meteo gives a sunset equal to the sunrise when the sun stays down, and 24 hours later when it stays up. A sunset can also fall after midnight.
- **Licence.** The scene is ported from a chatcn component that is not open source; read `NOTICE.md`. Do not take it out as a component, and do not commit `reference/`.
- **Secrets.** Never commit `mobile/android/signing/`, and never replace the key: phones refuse updates signed with another one.

## Checks

Run what your change touches. `tests/README.md` describes every test.

**Linux** (gcc, zlib's development files and the .NET 10 SDK):

```
bash linux/build.sh
bash linux/build.sh terminal
bash linux/build.sh tests
bin/linux/Tests facts
bin/linux/Tests large
bin/linux/Tests terminal
```

**Android, on any system** (Python 3 and JDK 17). The first command must leave no changes that you have not committed:

```
python3 mobile/android/tests/port.py
cd mobile/android
javac -d build/facts src/app/pixelweather/{Scene,Facts,Version}.java tests/FactsTest.java
java -cp build/facts app.pixelweather.FactsTest
```

**Windows** (PowerShell):

```
.\build.bat
.\tests\build.ps1
.\bin\FactsTest.exe
.\bin\Terminal.exe
```

**The running widget on Linux** (Xvfb, openbox and xdotool, unpacked where `linux/tests/desk.sh` looks for them):

```
export LANG=C.UTF-8
bash linux/tests/run.sh behave 87
bash linux/tests/run.sh desktop 88
```

- With a US locale, the Fahrenheit checks of `behave` fail.
- When it is night in Chennai, the test's city, "the hour follows the hand" can fail. Compare with `main` before blaming your change.

Plain `bin/linux/Tests` and the `Golden` tests need files that are not in git, so they fail on a fresh copy.

CI builds Windows and Linux, runs `FactsTest` in both languages, and checks that `port.py` gives the Java that is committed. It does not build the APK, look at the picture or run the widget. For anything that shows, look at it, and say in the pull request what you could not test.

## Style

- Match the file you are in: short methods, few comments, and comments in plain English that say why.
- Words on screen are short and plain, and the same in every port.
- Commit titles say what changes for the user, with the port in front if it is only one: `Linux: draw the big temperature with new versions of FreeType`.
- If users will notice a change, update `README.md`, and `docs/README-zip.txt`, `docs/README-linux.txt` or `mobile/android/README.md` where they mention it.

## Releases

Leave versions, tags and `docs/release-notes.md` alone unless you are asked to prepare a release. A tag publishes to everyone, and running widgets then tell their users about it. The steps are in `tests/README.md`.
