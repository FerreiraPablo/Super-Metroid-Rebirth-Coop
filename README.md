# Super Metroid: Rebirth — Co-op

A fork of [**Super Metroid: Rebirth**](https://github.com/MrJackSpade/SuperMetroidDecomp) (the ground-up Godot 4.7.2 / .NET 10 rewrite of *Super Metroid*) adding **up to 4-player local co-op** with dynamic **Fit-All camera** (default), **Split-Screen** and **Teleport** camera modes, a **native pixel-art co-op HUD**, shared menu control, and a full suite of **optional accessibility features** (all disabled by default so the game plays like original Rebirth + Co-op out of the box).

Nothing of the original game is shipped: you supply your own **Super Metroid Japan/USA NTSC v1.0 ROM**, and all graphics, sounds, and room data are extracted locally on your machine.

<table>
  <tr>
    <td align="center"><img src="Docs/images/coop/coop-01-landing-site.png" alt="Four Samuses arriving at the gunship in the rain at the Landing Site"><br><sub>Landing Site (Crateria)</sub></td>
    <td align="center"><img src="Docs/images/coop/coop-02-kihunters-brinstar.png" alt="Four-player squad engaging Kihunters in Brinstar with visor cones"><br><sub>Kihunters in Brinstar</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="Docs/images/coop/coop-03-grapple-norfair.png" alt="Co-op players swinging across the lava cavern in Norfair on Grapple Beams"><br><sub>Grapple Beam in Norfair</sub></td>
    <td align="center"><img src="Docs/images/coop/coop-04-red-brinstar.png" alt="Four players platforming and firing over spikes in Red Brinstar"><br><sub>Red Brinstar</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="Docs/images/coop/coop-05-fireflea-brinstar.png" alt="Squad navigating the dark Fireflea cavern in Green Brinstar with visor lights"><br><sub>Fireflea in Green Brinstar</sub></td>
    <td align="center"><img src="Docs/images/coop/coop-06-wrecked-ship.png" alt="Players exploring the Wrecked Ship basement beneath the glowing hatch"><br><sub>Wrecked Ship</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="Docs/images/coop/coop-07-flyway.png" alt="Mid-air Screw Attack and spin-jump action against Mellas in the Flyway"><br><sub>Flyway</sub></td>
    <td></td>
  </tr>
</table>

*16:9 (1920×1080) simulated co-op showcase previews using Rebirth's real in-game captures, extracted sprites, suit hue rotation, and co-op HUD.*

---

## 4-Player Local Co-op Features

- **Drop-In 1–4 Player Local Co-op:** Player 1 plays with keyboard and/or the first controller pressed in menus. Players 2–4 press **Start** on their own gamepads during gameplay to drop right in beside Player 1 (joined in press order).
- **Co-op Camera Modes (`Settings → Gameplay → Co-op Camera`):**
  - **Fit All (default):** Dynamically zooms and frames the camera to keep all living players in view.
  - **Split-Screen:** Same-room split-screen panes (2P side-by-side, 3P 2-top + 1-bottom, 4P 2×2 quadrants) with LT/RT warp support.
  - **Teleport:** Classic single camera that automatically warps off-screen followers back to an ally after a short grace period.
- **Distinct Suit Hues:** Each joined player receives an automatic colour-wheel hue rotation across Power, Varia, and Gravity suits (Blue, Green, Pink) while beam colours remain cartridge-accurate.
- **Minimalist Native Co-op HUD:** Drawn beneath the top strip showing each joined player's coloured 9×7 pixel-art Samus helmet, Energy Tank pips, native energy digits (`00–99`), slim micro health bar, armed secondary tag (`M` / `S` / `P` / `G` / `X`), and revive countdown / pulsing `START` prompt.
- **Shared Arsenal, Independent Health:** All players share equipment, Energy Tank capacity, and ammo pools while tracking their own current energy. Energy drops heal only the player who collects them; ammo drops refill the shared pool.
- **Full Room Cooperation:** Any player can shoot, bomb, grapple, open doors, ride elevators, and use save/refill stations. Enemies target the nearest living player with no friendly fire.
- **Door & Elevator Sync:** Walking through a door or riding an elevator brings all living allies along, with a 2-second return-door guard so nobody bounces back through.
- **Shared Menu & Prompt Control:** Any joined player can press **Start** to pause, navigate the Pause/Equipment/Options menus, and answer Save & Refill prompts.
- **Drop-In Revive:** If a player dies while teammates live, they wait 10 seconds and press **Start** on their gamepad to rejoin at full energy beside the nearest living ally. A full party wipe triggers the standard game over.
- **Cartridge-Faithful Single-Player & TAS Sync:** With 1 player (or with **TAS Sync** enabled), every update matches the original SNES cartridge frame-for-frame.

---

## Optional Accessibility & Recovery Features

All accessibility features are **disabled by default** (and automatically locked off under **TAS Sync**) so the game plays identically to original *Super Metroid: Rebirth* with Co-op out of the box. Enable any of them individually under **Settings → Gameplay → Accessibility**:

- **Easy Wall Jump:** Touching a wall mid-air while spinning sticks Samus to it facing outward; press **Jump** to spin-jump to the opposite wall, or hold **Down** to drop cleanly.
- **Grapple Auto Aim:** Snaps the fired Grapple Beam toward the nearest valid grapple block within a forgiving cone.
- **Hold to Grapple:** Holding the Grapple button automatically latches onto the first grapple block that enters range.
- **Grapple Indicator:** Highlights the nearest grapple block in range with a subtle pulsing corner-bracket reticle tinted to each player's colour.
- **Keep Grapple Blocks:** Stops temporary/disappearing grapple blocks from crumbling away when latched or released.
- **Falling Platforms:** Configurable delay for sinking/crumbling platforms (`NORMAL` default, `2X DELAY`, `4X DELAY`, `8X DELAY`, or `NEVER FALL`), covering both crumble blocks and Wrecked Ship/Ocean sinking platforms.
- **Map Click Teleport:** Left-click any room cell on the Pause Map to teleport all players there.
- **Quick Start:** Skip the intro, title screen, and file select on launch and load straight into the last used save slot (`Quit to Title` still returns to the title/Mods screen).
- **Quick Save (`F5`), Quick Load (`F9`), & Warp to Entry (`F8`):** Instant room checkpoints (`saves/quicksave.dat`) and softlock recovery back to the current room's entry point without losing progress (also accessible as buttons in the Accessibility menu for controller users).
- **Moon Jump (Cheats/Debug Menu):** Hold or tap Jump mid-air to rise indefinitely for any player.
- **Diagnostic Crash Logging:** Writes session breadcrumbs and unhandled crash stack traces to `logs/rebirth.log` beside the executable.

---

## Core Rebirth Features (Upstream)

All features from upstream [Super Metroid: Rebirth](https://github.com/MrJackSpade/SuperMetroidDecomp) are included:

- **Cartridge-Accurate Simulation:** Frame-for-frame match to the original SNES cartridge (verified against full 100% recorded runs).
- **Visuals & Audio:** Native 16:9 widescreen, dynamic lighting and shadows, 3D depth effects, RetroArch shader filters, and custom MSU-1 music packs.
- **Control Styles:** Classic, Modern, Custom, and GBA Controls (via mod), plus Auto Run, Charge Saw, and custom controller layouts.
- **Quality of Life:** VARIA Hard Mode, Fast Doors, Fast Elevators, Fast Saves, No Save Prompt, No Save Pause, No Item Fanfare, Respin, Speedkeep, Infinite Space Jump, Down-to-Turn, VARIA Map Tiles, clear time to the second, and `.srm`/`.sav` save import.
- **Mods & Languages:** Built-in MODS page supporting Randomizers, SpriteSomething Samus sprite sets, Redux/Heavy Physics, custom rooms/enemies/bosses, and 6 built-in languages (English, Japanese, Brazilian Portuguese, Spanish, French, Italian).

---

## How to Set Up and Play

You need your own **Super Metroid Japan/USA NTSC v1.0 ROM** (`.smc` or `.sfc`), unheadered or with a 512-byte copier header. PAL images, other revisions, and patched ROMs are not supported.

1. Run `SuperMetroidRebirth.exe` (keep `SuperMetroidRebirthAssets.exe` and `data_Engine_windows_x86_64\` beside it).
2. On first launch, choose your NTSC v1.0 ROM and wait while the game extracts its assets locally.
3. In menus, press any button on the gamepad for **Player 1** (or use keyboard). During gameplay, **Players 2–4** press **Start** on their gamepads to join.

---

## Building from Source

This fork uses a forked `Engine` submodule ([`FerreiraPablo/SMEngine`](https://github.com/FerreiraPablo/SMEngine)) containing the co-op and accessibility engine hooks:

```bash
git clone --recursive https://github.com/FerreiraPablo/Super-Metroid-Rebirth-Coop.git
cd Super-Metroid-Rebirth-Coop
pwsh -File Tools/build-godot.ps1 -Project Game
```

See [Game/README.md](Game/README.md) and [Docs/godot-architecture.md](Docs/godot-architecture.md) for full Godot 4.7.2 (.NET 10) setup details.

---

## Credits

- **Upstream Project:** [Super Metroid: Rebirth](https://github.com/MrJackSpade/SuperMetroidDecomp) by MrJackSpade and contributors.
- Menus use Patrick H. Lauke's FontStruct fonts *"Super Metroid (Large) (SNES)"* and *"Super Metroid (SNES)"* (CC-BY 3.0) and Google's [Noto Color Emoji](https://github.com/googlefonts/noto-emoji) (SIL OFL 1.1). See [Game/CREDITS.md](Game/CREDITS.md).
- Hard mode, quality-of-life options, and maps follow [VARIA Randomizer](https://github.com/theonlydude/RandomMetroidSolver); the Redux mod follows Super Metroid Redux.
