# Game Bar Clock

An Xbox Game Bar widget that shows the time with a stopwatch underneath. Pin it and it stays on screen over your game.

## Features
- Clock in 24-hour or 12-hour format, with optional seconds
- Stopwatch with start/pause and reset, optional tenths of a second. It keeps counting while hidden and survives restarts.
- Stopwatch on/off: turn it off for a clock-only widget.
- Settings window (the gear on the widget), styled like Game Bar's own Audio widget: font, weight, sizes, color, background opacity and button placement. Changes apply live.
- The widget window resizes itself to fit the text.
- **Center dot**: a dot in the middle of the screen, switched on and off from the clock's settings (it is not a separate entry in the Widgets menu). It centers itself each time it opens, and the clock reopens it if Game Bar closed it. Settings: show/hide, size (2-32 px), dark outline, and nudge left/right/up/down to line it up exactly.
- Log file at `%LOCALAPPDATA%\Packages\GameBarClock_*\LocalState\widget.log` (settings has an "Open log folder" button).

## Install

### Get the files
Open the **Actions** tab, open the newest **Build widget** run, and download `GameBarClock-1.0.N` at the bottom of the page (downloading needs a GitHub sign-in). Unzip it. To install on another PC, copy the unzipped folder to a USB stick.

`N` is the build number. Every file name below uses the number of the build you downloaded.

### Quick install (PowerShell)
In the unzipped folder, run `powershell -ExecutionPolicy Bypass -File .\install.ps1`. The first run asks for admin rights once, to trust the app's certificate. Then go to [Open the widget](#open-the-widget).

### Install without PowerShell
For PCs where PowerShell is blocked. The same steps are in `INSTALL-WITHOUT-POWERSHELL.txt` inside every download, with that build's file names filled in.

Step 1 needs admin rights once per PC. On a shared or public PC (school, work, net cafe), ask whoever runs it to do step 1. Don't try to get around their locks.

1. **Trust the certificate** (admin, first time only on that PC). Windows only installs apps it can verify, and this app is signed with its own certificate, so Windows has to be told to trust it once.
   1. Double-click `GameBarClock_1.0.N.0_x64.cer`, then click **Install Certificate...**
   2. Store Location: **Local Machine**, click **Next**, and approve the admin prompt.
   3. Choose **Place all certificates in the following store**, click **Browse...**, pick **Trusted People**, click **OK**.
   4. Click **Next**, then **Finish**. You should see "The import was successful."

   Or do the same in a Command Prompt opened with **Run as administrator**, inside the unzipped folder:
   ```cmd
   certutil -addstore TrustedPeople GameBarClock_1.0.N.0_x64.cer
   ```
   The `.cer` file is only the public half of the certificate and can't sign anything.
2. **Install the app** (no admin needed): double-click `GameBarClock_1.0.N.0_x64.msix`. App Installer opens; click **Install** (or **Update**).
3. **Only if App Installer says a framework or dependency is missing:** open `Dependencies\x64`, double-click each `.appx` there and install it, then repeat step 2. Most Windows 11 PCs already have them.

**Updating:** double-click the newer `.msix`. The certificate stays trusted, so step 1 isn't needed again on that PC. If it says the app is in use, close Game Bar and try again.

| What you see | Fix |
|---|---|
| "publisher certificate could not be verified" (0x800B0109) | Step 1 wasn't done, or the certificate went into the wrong store. Redo step 1: **Local Machine**, **Trusted People**. |
| No admin prompt in step 1, or "Access is denied" | You don't have admin rights on that PC. Ask its owner. |
| Windows asks "How do you want to open this file?" for the `.msix` | App Installer is missing or blocked. Install **App Installer** from the Microsoft Store, or ask the owner. |
| "blocked by your organization", or a policy or sideloading error | The PC's admin has turned off app installs. Only they can allow it. |
| `Win+G` does nothing, or there's no Widgets menu | Game Bar is turned off or removed on that PC. Ask the owner. |
| The widget is gone after a restart | Some public PCs reset themselves on every reboot. Install again each visit. |

**Removing it** (for example, from someone else's PC):
- App: **Settings > Apps > Installed apps > Game Bar Clock > ... > Uninstall**.
- Certificate (admin): press `Win+R`, run `certlm.msc`, open **Trusted People > Certificates**, right-click **GameBarClock** and choose **Delete**.

### Open the widget
1. Press `Win+G`, open the Widgets menu, choose **Clock and stopwatch** and pin it.
2. For the dot, open the clock's gear, press **Center dot** at the top, and pin the dot.
3. If the Center dot area ever catches mouse clicks, turn on click-through for it in Game Bar's widget menu.

## Build
Every push to `main` builds a signed x64 package on GitHub Actions (`windows-2022`, which has the UWP tools).
The signing certificate comes from two repository secrets: `SIGNING_PFX_BASE64` and `SIGNING_PFX_PASSWORD`.

Project layout:
- `src/GameBarClock/ClockWidgetPage.*`: the widget (clock, stopwatch, auto-resize)
- `src/GameBarClock/DotWidgetPage.*`: the Center dot widget (self-centering, logs its placement; hidden from the menu, opened through `DotLauncher` in `Core/Commands.cs`)
- `src/GameBarClock/SettingsPage.*`: the settings window shared by both widgets
- `src/GameBarClock/Core/`: settings storage, stopwatch state, fonts/colors helpers, logger
- `tools/make-icons.py`: regenerates the icons; `tools/get-fonts.ps1`: downloads the bundled OFL fonts
- `tools/install.ps1` and `tools/INSTALL-WITHOUT-POWERSHELL.txt`: the install script and the no-PowerShell steps, both copied into every build download
