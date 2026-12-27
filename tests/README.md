# Tests

The original source of the scene is not kept here. To compare with it, save the component linked in `NOTICE.md` as `reference/scene.ts` (the scene) and `reference/pixel-weather.tsx` (the component).

- `make-golden.mjs` draws 952 frames with the original (`node --experimental-strip-types tests/make-golden.mjs`).
- `Walls.cs` draws the card in the colours of any wallpapers given to it, to look at.
- `FactsTest.cs` checks the moon's phase, the line of what matters now, and the sun near the poles.
- `Golden.cs` draws the same frames with the port and compares every cell, colour and label.
- `Even.cs` checks that no cell is wider than another at 121 sizes.
- `Terminal.cs` checks that what the terminal version sends gives the picture it means. `bin/Terminal.exe png` also draws it to `tests/out/`, to look at. On Linux: `bin/linux/Tests terminal`.
- `Shots.cs` draws PNG files at several sizes and times one frame. `Net.cs` tries the city search and failures.
- `behave-*.ps1` and `soak.ps1` drive a running widget and log its memory, CPU and GPU.
- `Under.cs` imitates a PC whose desktop rises when it is clicked, and checks that the widget stays in view: `bin/Under.exe WIDGET.exe DATA-FOLDER`.
- `Rest.cs` lays seen and unseen windows over the widget, and checks that the picture rests only while it is really hidden: `bin/Rest.exe WIDGET.exe DATA-FOLDER`. It fills the screen for some seconds.
- `update.ps1` checks the notice of a newer version in a running widget, and asks GitHub once. On Linux: `linux/tests/run.sh update 89`.
- `MakeIcon.cs` draws the icon.

`tests/build.ps1` builds them all.

On every push and pull request, `.github/workflows/build.yml` builds the Windows and Linux programs, runs `FactsTest` in C# and Java, and checks that `port.py` still gives the Java that is kept here.

## Releases

`.github/workflows/release.yml` builds the three downloads on GitHub:

- **Every night,** if anything changed, as a pre-release called `nightly`. *Run workflow* on the Actions page does it at once.
- **On a tag:** set the version in `src/Update.cs` and `mobile/android/AndroidManifest.xml` (`versionCode` too), write `docs/release-notes.md`, and push a tag such as `v1.0.3`. It stops if these do not agree.

The APK is signed with two repository secrets: `ANDROID_KEYSTORE` (`signing/release.jks` in base64) and `ANDROID_KEYSTORE_PASSWORD`. Without them a nightly version has no APK, and a release is not published.

## Linux

`linux/build.sh tests` builds `bin/linux/Tests`, which draws the same frames and checks the same facts. It also compares text and whole cards with what Windows drew: run `bin/Letters.exe` and `bin/Cards.exe` on Windows first. `bin/linux/Tests large` checks that the installed FreeType draws the big numbers.

`linux/tests/run.sh behave 87` and `linux/tests/run.sh desktop 88` drive the widget with a simulated mouse and keyboard, each on a virtual desktop of its own. They need Xvfb, openbox and xdotool. `walls.sh` tries the wallpaper settings of several desktops.
