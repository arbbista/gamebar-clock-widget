# Game Bar Clock

An Xbox Game Bar widget that shows the time with a stopwatch underneath. Pin it and it stays on screen over your game.

## Features
- Clock in 24-hour or 12-hour format, with optional seconds
- Stopwatch with start/pause and reset, optional tenths of a second. It keeps counting while hidden and survives restarts.
- "Show stopwatch" setting: turn it off for a clock-only widget (its hotkeys are released too).
- Settings window (the gear on the widget) for font, weight, sizes, color, background opacity, button placement and hotkeys. Changes apply live.
- Global hotkeys through the Game Bar SDK. Defaults: `Ctrl+Alt+S` start/pause, `Ctrl+Alt+R` reset.
- The widget window resizes itself to fit the text.
- **Center dot**: a dot in the middle of the screen, switched on and off from the clock's settings (it is not a separate entry in the Widgets menu). It centers itself each time it opens, and the clock reopens it if Game Bar closed it. Settings: show/hide, size (2-32 px), dark outline, and nudge left/right/up/down to line it up exactly.
- Log file at `%LOCALAPPDATA%\Packages\GameBarClock_*\LocalState\widget.log` (settings has an "Open log folder" button).

## Install
1. Download the latest `GameBarClock-1.0.N` artifact from the Actions tab and unzip it.
2. Run `powershell -ExecutionPolicy Bypass -File .\install.ps1`. The first run asks for admin rights once, to trust the self-signed certificate.
3. Press `Win+G`, open the Widgets menu, choose **Clock and stopwatch** and pin it. For the dot, open the clock's gear, turn on **Show center dot**, and pin the dot.
4. If the Center dot area ever catches mouse clicks, turn on click-through for it in Game Bar's widget menu.

## Build
Every push to `main` builds a signed x64 package on GitHub Actions (`windows-2022`, which has the UWP tools).
The signing certificate comes from two repository secrets: `SIGNING_PFX_BASE64` and `SIGNING_PFX_PASSWORD`.

Project layout:
- `src/GameBarClock/ClockWidgetPage.*`: the widget (clock, stopwatch, hotkeys, auto-resize)
- `src/GameBarClock/DotWidgetPage.*`: the Center dot widget (self-centering, logs its placement; hidden from the menu, opened through `DotLauncher` in `Core/Commands.cs`)
- `src/GameBarClock/SettingsPage.*`: the settings window shared by both widgets
- `src/GameBarClock/Core/`: settings storage, stopwatch state, fonts/colors/hotkeys helpers, logger
- `tools/make-icons.py`: regenerates the icons; `tools/get-fonts.ps1`: downloads the bundled OFL fonts
