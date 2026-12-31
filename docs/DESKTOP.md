# Desktop guide

Setup, controls and building for PKForge on Windows, macOS and Linux. For the app itself, see the
[PKForge wiki](https://github.com/sofianeelhor/PKForge/wiki).

## Install

On Windows, run the setup, or unpack the zip anywhere and run `PKForge.exe`. On macOS, unpack and open `PKForge.app`.
On Linux, unpack and run `./PKForge`. .NET is included.

- **Windows** 10 or later. Not signed: click **More info** > **Run anyway**. No admin rights needed. Uninstalling keeps
  settings, the Bank and restore points.
  - Black window: run `PKForge.exe --software`. The setup installs it in `%LOCALAPPDATA%\Programs\PKForge\app`.
  - Wine: use the Linux build, this one can crash
- **macOS** 14 or later, experimental: not tested on a real Mac yet. Not notarized: run `xattr -dr com.apple.quarantine PKForge.app` before the first start.
- **Linux** x64, glibc. Needs X11 or XWayland, fontconfig, and GTK 3 or a desktop portal for the file dialogs.
  `./install.sh` adds it to the applications menu, `./install.sh --remove` takes it out.
  - Black window: run `./PKForge --software`

Settings, the Bank and restore points are in `%LOCALAPPDATA%\PKForge`, `~/Library/Application Support/PKForge` or
`~/.local/share/PKForge`. For a portable copy on Windows or Linux, make a folder named `PKForge-data` next to the
program. The `PKFORGE_DATA` environment variable sets any other folder.

## Emulators

Choose **Add** on Home (A on the keyboard, Y on a controller) and pick the emulator's folder. Close the game before
editing.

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

There are two layouts. Pick one at the first start, or later in Settings > Look:

- **Mouse and Keyboard**: every screen has a back arrow and buttons for what you can do.
- **Controller**: the hints at the bottom of the screen show what each button does.

The mouse, the keyboard and a controller work in both. Menu names here are from the Mouse and Keyboard layout. The
Controller layout has longer ones, like *Look and feel* for *Look*.

| Keyboard | Controller | Action |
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
| C | R3 | Play the Pokémon's cry |
| F11, Alt+Enter | | Full screen |

Letter keys go by position, so on AZERTY and QWERTZ use the keys in the same places.

| Mouse | Action |
| --- | --- |
| Click | Choose |
| Drag a Pokémon | Move it, or swap it with another |
| Right-click a Pokémon or a game | Its menu, its card |
| Right-click elsewhere, or side button | Back (not on Home) |
| Wheel | Turn boxes, scroll lists, zoom in the park |

Xbox, PlayStation, Nintendo and most other controllers work. A is the button marked A, or ✕ on PlayStation.

## Updates

PKForge checks for updates at startup, or from Settings > Help > Check for update. The Windows setup version can update
itself, the others open the download page. Self-built copies don't check.

Desktop has its own version numbers. Each release's title says which PKForge version it's based on.

## Differences from Android

- The second screen is a separate window, off by default. Turn on *Second window* in Settings > Look.
- No home-screen widgets
- The Pokéwalker walks while PKForge is open, since there's no step counter

## Building

With the .NET 10 SDK:

```sh
git submodule update --init --recursive
dotnet run --project src/PKForge.Desktop
dotnet test tests/PKForge.Desktop.Tests
tools/package-desktop.sh dist        # win-x64 linux-x64 osx-arm64 osx-x64
```

`src/PKForge.Desktop` compiles `src/PKForge.App` with `DESKTOP` defined and replaces what talks to Android.
`external/Avalonia.Controls.Maui` is the Avalonia backend for .NET MAUI (MIT) with changes marked `PKForge Desktop`.

GPLv3, same as [PKForge](https://github.com/sofianeelhor/PKForge) by sofianeelhor and contributors. Third-party licenses
are in the `assets/licenses` folder of each download.

## Releases

The `desktop` workflow checks for a new PKForge release daily, merges it, runs the tests, tries the setup on Windows and
publishes. If anything fails it opens an issue. Pushing app changes to the `desktop` branch also publishes a release.

For merge conflicts, or when GitHub refuses the merge because PKForge changed its workflows, run
`tools/take-upstream.sh <tag>`, fix any listed files, commit and push. GitHub pauses the daily run after 60 days without
activity. Turn it back on from the Actions page.
