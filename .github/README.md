<p align="center"><img src="../docs/images/logo-desktop-banner.png" alt="PKForge Desktop" width="480" /></p>

<p align="center">
  <a href="https://github.com/KajaLabs/PKForge-Desktop/releases/latest"><img src="https://img.shields.io/github/v/release/KajaLabs/PKForge-Desktop?label=Release&color=42BFE8" alt="Latest release" /></a>
  <a href="https://github.com/KajaLabs/PKForge-Desktop/releases"><img src="https://img.shields.io/github/downloads/KajaLabs/PKForge-Desktop/total?label=Downloads&color=278ACD" alt="Downloads" /></a>
  <a href="https://github.com/KajaLabs/PKForge-Desktop/actions/workflows/desktop.yml"><img src="https://img.shields.io/github/actions/workflow/status/KajaLabs/PKForge-Desktop/desktop.yml?branch=desktop&label=Build" alt="Build" /></a>
  <img src="https://img.shields.io/badge/Windows%20%7C%20macOS%20%7C%20Linux-2B4E95" alt="Windows, macOS and Linux" />
  <a href="../LICENSE"><img src="https://img.shields.io/badge/License-GPLv3-blue" alt="GPLv3" /></a>
</p>

[PKForge](https://github.com/sofianeelhor/PKForge) is a Pokémon save editor and bank for Android. This is an unofficial port of it to PC.

<p align="center"><img src="../docs/images/desktop-unbound.png" alt="A Pokémon Unbound save open in PKForge Desktop" width="100%" /></p>

## Download

Get it from the [latest release](https://github.com/KajaLabs/PKForge-Desktop/releases/latest).

| System | File |
| --- | --- |
| Windows 10 and later | `setup.exe`, or the `win-x64` zip if you don't want to install it |
| macOS 14 and later | `osx-arm64` (Apple silicon) or `osx-x64` (Intel) |
| Linux | `linux-x64` |

Nothing is signed. Windows will warn you: click **More info**, then **Run anyway**. On a Mac, run `xattr -dr com.apple.quarantine PKForge.app` first. The Mac builds haven't been tried on a real Mac yet, so tell me if yours works.

## What's different from the Android app

- Mouse, keyboard and controller support. The button hints change to match what you're using.
- Links to PC emulators: mGBA, melonDS, RetroArch, Dolphin, Azahar, Ryujinx, Eden and [more](../docs/DESKTOP.md#emulators).
- The Windows setup version updates itself. New PKForge releases get built here automatically.

The rest is the same, ROM hacks included: Unbound, Radical Red, Luminescent Platinum and the others PKForge supports. The [PKForge wiki](https://github.com/sofianeelhor/PKForge/wiki) covers the features, and [the desktop guide](../docs/DESKTOP.md) covers controls, folders and building from source.

Close your game before editing, and keep a backup of your save.

## Bugs

Open an issue here, not on the PKForge repo. They didn't make this port.

## Credits

PKForge is made by [sofianeelhor and contributors](https://github.com/sofianeelhor/PKForge). The logo is based on the original by [spritedmistery](https://www.instagram.com/spritedmistery/). Full list in [PKForge's credits](../README.md#credits).

GPLv3, same as PKForge. Some art, fonts and data have their own licences, listed in the credits. Not affiliated with Nintendo, Game Freak, The Pokémon Company or the PKForge team.

---

<p align="center">
  Desktop port by<br /><br />
  <a href="https://github.com/KajaLabs"><picture>
    <source media="(prefers-color-scheme: dark)" srcset="../docs/images/kajalabs-dark.png" />
    <img src="../docs/images/kajalabs-light.png" alt="KajaLabs" width="200" />
  </picture></a>
</p>
