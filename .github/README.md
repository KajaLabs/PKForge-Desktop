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

- [PKForge](https://github.com/sofianeelhor/PKForge) by sofianeelhor and contributors, the app this is a port of
- [Avalonia](https://avaloniaui.net) and [Avalonia.Controls.Maui](https://github.com/AvaloniaUI/Avalonia.Controls.Maui), the desktop window (MIT)
- [SDL](https://www.libsdl.org), controllers and sound (zlib), through [SDL3-CS](https://github.com/ppy/SDL3-CS)

And everyone PKForge credits:

- [PKHeX](https://github.com/kwsch/PKHeX) by Kaphotics and every contributor over the
  years, the engine everything runs on
- [spritedmistery](https://www.instagram.com/spritedmistery/), the PKForge logo, the app's
  look, its color schemes and logos (the Gengar, Delta and shiny achievement themes included),
  its buttons, and the Poképark's map
- [Anti](https://tristan-serva-com.l.ink/), the music
- [Leaf](https://www.instagram.com/leaf.bro/), the sound effects of the menus and the voices of
  the talking boxes
- AlchemyBats, the tileset the Poképark's map is built on (tiles by AlchemyBats)
- [PKHeX-Plugins / Auto Legality Mod](https://github.com/santacrab2/PKHeX-Plugins), the
  offline legalizer built into the app
- [Project Pokémon's EventsGallery](https://github.com/projectpokemon/EventsGallery), the
  Wonder Cards of the Mystery Gift database
- [FlagsEditorEX](https://github.com/fattard/FlagsEditorEXPlugin) by fattard, the names of
  Legends: Z-A's flags in the flag editor (GPL-3.0)
- [PKSM](https://github.com/FlagBrew/PKSM), the pixel chrome this UI builds on (GPL-3,
  see [UI attribution](../src/PKForge.App/Resources/UI/ATTRIBUTION.md))
- [SteamGridDB](https://www.steamgriddb.com), cartridge icons, second-screen logos, and
  hero banners for the game library (community submissions; see
  [game art attribution](../src/PKForge.App/Resources/GameArt/ATTRIBUTION.md))
- [Pokémon Showdown](https://pokemonshowdown.com) by [Smogon](https://www.smogon.com) and
  the artists of its sprite projects, front sprites and box icons; its tiers and random
  battle sets (MIT, see [battle data attribution](../src/PKForge.Domain/Resources/ATTRIBUTION.md))
- [Smogon usage statistics](https://www.smogon.com/stats/), through
  [data.pkmn.cc](https://data.pkmn.cc), the numbers of the battle helper
- [PMDCollab SpriteCollab](https://sprites.pmdcollab.org) and its artists, the Poképark's
  animated sprites and portraits (CC BY-NC 4.0), fetched at runtime and credited by name in
  the park
- [PokeAPI](https://pokeapi.co), item art and cries fetched at runtime and cached on device,
  and the evolution data of the Poképark (BSD-3)
- [Open-Meteo](https://open-meteo.com), the Poképark's real weather (CC BY 4.0)
- The data of the ROM hacks: [PUSE](https://github.com/Zannael/PUSE) (Unbound, MIT),
  [Rad-Red-4.1-Team-Exporter](https://github.com/eliyahu1702/Rad-Red-4.1-Team-Exporter),
  [pokeemerald-expansion](https://github.com/rh-hideout/pokeemerald-expansion) by RHH,
  [soulgold](https://github.com/Eemeliri/soulgold),
  the Elite Redux team, G0LD and Ruki Studios (GS Chronicles), Team Lumi and
  [BlupBlurp](https://github.com/BlupBlurp) (Luminescent Platinum), and the artists of the hacks' own sprites (see
  [sprite attribution](../src/PKForge.App/Resources/Showdown/ATTRIBUTION.md))
- Fonts: NDS12 by [Caveras](https://www.caveras.net) (CC BY-NC-SA 3.0) and Rounded M+ by The
  Rounded M+ Project Authors (SIL OFL 1.1)
- [ZXing.Net](https://github.com/micjahn/ZXing.Net), QR codes (Apache-2.0)
- [game-icons.net](https://game-icons.net) (CC-BY 3.0, © Lorc, Delapouite, Guard13007,
  Carl Olsen and other contributing artists), UI symbols
- [Bulbagarden Archives](https://archives.bulbagarden.net), Pokérus status sprites
- Sprites and Pokémon names © Nintendo, Creatures Inc., GAME FREAK inc.

The desktop logo is based on spritedmistery's PKForge logo.

## License

GPLv3, same as PKForge. Some art, fonts and data have their own licenses, listed above. Not affiliated with Nintendo, Game Freak, The Pokémon Company or the PKForge team.

---

<p align="center">
  Desktop port by<br /><br />
  <a href="https://github.com/KajaLabs"><picture>
    <source media="(prefers-color-scheme: dark)" srcset="../docs/images/kajalabs-dark.png" />
    <img src="../docs/images/kajalabs-light.png" alt="KajaLabs" width="200" />
  </picture></a>
</p>
