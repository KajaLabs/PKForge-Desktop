# PKForge on a computer

PKForge for Windows, macOS and Linux. It is the Android app's own code (pages, pixel art, engines, sounds),
drawn in a window, with the same features and the same ROM hack support.

## Start

On Windows, run the setup, or unpack the zip anywhere and run `PKForge.exe`. Elsewhere, unpack the archive and run
`PKForge`. .NET comes with it.

- **Windows** (10 or later): the program isn't signed. If SmartScreen stops it: More info, Run anyway. The setup
  needs no administrator; run a newer one over it to update. Uninstalling keeps your settings, Bank and restore points.
  If the window stays black, start it with `PKForge.exe --software`: it then draws without the graphics card. Under
  Wine, use the Linux version instead: Wine's own text drawing can crash this one.
- **macOS** (14 or later): the app isn't notarized. Before the first start:
  `xattr -dr com.apple.quarantine PKForge.app`
- **Linux** (x64, glibc): needs X11 or XWayland, fontconfig, and GTK 3 or a desktop portal for the file dialogs.

Settings, the Bank and restore points are in `%LOCALAPPDATA%\PKForge`, `~/Library/Application Support/PKForge` or
`~/.local/share/PKForge`. For a portable copy, make a folder named `PKForge-data` next to the program.

## Emulators

Press A on Home (or Settings, Games and folders) and choose the emulator's folder. The dialog opens in the usual
place when it exists. Close the game before you edit it.

| Console | Emulators |
| --- | --- |
| Game Boy, Game Boy Color | RetroArch, mGBA, VBA-M, BizHawk, SameBoy |
| Game Boy Advance | RetroArch, mGBA, VBA-M, BizHawk |
| Nintendo DS | melonDS, DeSmuME, RetroArch, BizHawk |
| GameCube, Wii | Dolphin |
| Nintendo 3DS | Azahar, Lime3DS, Citra |
| Nintendo Switch | Eden, Ryujinx, Citron, Suyu, yuzu, and their forks |

Any other folder of `.sav`, `.srm` or `.dsv` files works with *Other emulator*, and one file with *Single save file*.

## Controls

The hints at the bottom of the screen show keys while you use the keyboard, and buttons while you use a controller.

| Keyboard | Controller | Usually |
| --- | --- | --- |
| Arrows | D-pad, left stick | Move |
| Enter, Space, X | A | Choose, grab |
| Esc, Backspace, Z | B | Back |
| S | X | Actions, card |
| A | Y | Select, add games |
| Q / W, Page Up / Page Down | L / R | Previous / next box or page |
| Tab, F1 | + | Menu |
| E, right Shift | − | Boxes, search |
| I J K L | Right stick | Tabs, zoom in the park |
| C | R3 | |
| F11, Alt+Enter | | Full screen |

**Mouse:** everything works with the mouse alone.

| Mouse | What it does |
| --- | --- |
| Click | Choose; the hints at the bottom of the screen are buttons too |
| Drag a Pokémon | Move it, or swap it with another |
| Click a Pokémon twice | Pick it up; the wheel turns boxes, a click puts it down |
| Right-click a Pokémon or a game | Its actions, its card |
| Right-click anywhere else, or the side button | Back; puts back what you hold |
| Wheel | Turn boxes, scroll lists, zoom in the park |

**Controllers:** Xbox, PlayStation, Nintendo and others known to SDL, plugged in at any time. A is the button
marked A (✕ on PlayStation).

## Updates

PKForge looks for a new version when it starts (Settings, Help and about, Check for update). Installed with the Windows
setup, it updates itself; the other packages open the download page. Updates come from the repository that built your
copy. A copy you built yourself doesn't look for any.

The desktop version has its own numbers: a new PKForge adds to the middle one (1.1.0), a change to the desktop version
to the last (1.0.1). About PKForge and each release say which PKForge it is made from.

That repository's `desktop` workflow looks for a new PKForge once a day, merges it, runs the tests and publishes the
packages. If both changed the same lines it opens an issue instead: run `tools/take-upstream.sh v3.3.3`, settle the
files it names, commit and push. GitHub pauses the daily run after 60 days without a push; the Actions page turns it on again.

## Different from Android

- The second screen is a window of its own, off until you turn it on in Settings, Look and feel.
- There are no home-screen widgets.
- A computer has no step counter: the Pokéwalker walks while PKForge is open.

## Build it

With the .NET 10 SDK:

```sh
dotnet run --project src/PKForge.Desktop
dotnet test tests/PKForge.Desktop.Tests
tools/package-desktop.sh dist        # win-x64 linux-x64 osx-arm64 osx-x64
```

`src/PKForge.Desktop` compiles `src/PKForge.App` with `DESKTOP` defined and replaces what talks to Android.
`external/Avalonia.Controls.Maui` is the Avalonia backend for .NET MAUI (MIT) with changes marked `PKForge Desktop`.

PKForge is by [sofianeelhor and contributors](https://github.com/sofianeelhor/PKForge), under the GPLv3, and so is
this version. The licences of what comes with it are in `assets/licenses`.
