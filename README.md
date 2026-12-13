# Game Bar Clock

An Xbox Game Bar widget that shows the time with a stopwatch underneath. Pin it and it stays on screen over your game.

## Features
- Clock in 24-hour or 12-hour format, with optional seconds
- Stopwatch with start/pause and reset, optional tenths of a second. It keeps counting while hidden and survives restarts.
- Settings window (the gear on the widget) for font, weight, sizes, color, background opacity, button placement and hotkeys. Changes apply live.
- Global hotkeys through the Game Bar SDK. Defaults: `Ctrl+Alt+S` start/pause, `Ctrl+Alt+R` reset.
- The widget window resizes itself to fit the text.
- Log file at `%LOCALAPPDATA%\Packages\GameBarClock_*\LocalState\widget.log` (settings has an "Open log folder" button).

## Install
1. Download the latest `GameBarClock-1.0.N` artifact from the Actions tab and unzip it.
2. Run `powershell -ExecutionPolicy Bypass -File .\install.ps1`. The first run asks for admin rights once, to trust the self-signed certificate.
3. Press `Win+G`, open the Widgets menu, choose **Clock and stopwatch** and pin it.

## Build
Every push to `main` builds a signed x64 package on GitHub Actions (`windows-2022`, which has the UWP tools).
The signing certificate comes from two repository secrets: `SIGNING_PFX_BASE64` and `SIGNING_PFX_PASSWORD`.

Project layout:
- `src/GameBarClock/ClockWidgetPage.*`: the widget (clock, stopwatch, hotkeys, auto-resize)
- `src/GameBarClock/SettingsPage.*`: the settings window
- `src/GameBarClock/Core/`: settings storage, stopwatch state, fonts/colors/hotkeys helpers, logger
- `tools/make-icons.py`: regenerates the icons; `tools/get-fonts.ps1`: downloads the bundled OFL fonts
