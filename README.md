# Godot Space Shooter

A 2D top-down shoot 'em up built in **Godot 4.6 with C#**, inspired by the arcade classic Xenon 2. Fight through seven levels per cycle, stack weapon upgrades and escorts, and beat the boss before the next, harder cycle begins.

> Built as a university team project (team of 3) and shared as a portfolio piece. See [LICENSE](LICENSE).

## Features

- **Enemies:** drones, rushers, spinners, homing mines, wall crawlers, turrets, pods that burst into spores, breakable asteroids and a three-phase boss
- **Power-ups:** eleven types, including spread shots, homing missiles, shields and escort craft
- **Data-driven levels:** each level is one table entry of spawn tracks, and health and spawn rates scale every cycle
- **Adaptive music:** level tracks crossfade, and boss fights layer a random mix of five synchronised stems
- **Procedural scenery:** drifting rock formations in open space and jagged cave walls that act as cover
- **Progression that saves:** top-15 high scores, thirteen achievements, a power-up index and settings
- **Full interface:** start menu, HUD, pause, options, level cards and death screen, usable by keyboard or gamepad

## My Contributions (Jatanjeet Singh)

I was responsible for audio, the user interface and progression, plus a large part of the enemies and upgrades.

- **Audio:** the sound effect manager and the music manager, including the crossfades and layered boss stems
- **Interface:** start menu, HUD, pause menu, options, high scores, death screen, level cards, achievements and power index. The HUD updates through signals instead of polling.
- **Power-ups and weapons:** the power-up system, clone and wingtip escorts, missiles and homing missiles
- **Enemies:** seven types: spinner, homer, loner, wall hugger, organic gun, pod and spore
- **Levels:** rebuilt the level manager from hard-coded branches into a data table, which took the game from four stages to seven, and added scenery switching between stages

**Hardest bug:** spinners all appeared at the left edge even though their spawn positions were random. The spawner added each one to the scene before setting its position, so `_Ready()` recorded a start of zero. I fixed the order and made the enemy robust to it, then found and fixed the same bug in the wall hugger.

## Running the Game

You need the **.NET version of Godot 4.6** and the **.NET 8 SDK**.

1. Clone the repository.
2. In Godot, click **Import** and choose `space_shooter/project.godot`.
3. Click the hammer icon to build the C# code, then press **F5**.

Or from a terminal, with Godot on your PATH:

```text
dotnet build space_shooter/SpaceShooter.sln
godot --headless --path space_shooter --import
godot --path space_shooter
```

## Controls

| Action | Key |
|---|---|
| Move | WASD / Arrow keys |
| Fire | Space |
| Pause | Esc |

## Project Structure

```text
space_shooter/
├── scripts/    C# code: enemy, player, powerups, projectiles, managers, scenery, ui
├── scenes/     Godot scenes for the game world and managers
├── UI/         menu and HUD scenes
├── shaders/
└── assets/     sprites, fonts, music and sound effects
docs/
└── TECHNICAL.md    enemies, levels, tuning, audio and scenery in detail
```

## Credits

- **Art:** the sprites, tiles, fonts and logos are from *Xenon 2* and *Xenon 2000* and belong to their copyright owners, including The Bitmap Brothers. They were supplied as a starter kit, are used here for a non-commercial student project, and are planned to be replaced. This project is not affiliated with or endorsed by the owners.
- **Music:** tracks by [Abstraction](https://abstractionmusic.com) (Benjamin Burnes), going by the files' own tags. Some tracks carry no author tag.
- **Sound effects:** from free sound packs, many by [rubberduck](https://opengameart.org/users/rubberduck) on OpenGameArt.

## Contact

**Jatanjeet Singh**: [jsgk1056@gmail.com](mailto:jsgk1056@gmail.com) | [LinkedIn](https://www.linkedin.com/in/jatanjeet-singh-317961332/) | [GitHub](https://github.com/Wincerys)
