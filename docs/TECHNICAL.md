# Technical Guide

How the game is built and tuned. For an overview and how to run it, see the [README](../README.md).

## Autoloads

These must be registered in **Project Settings → Globals → Autoload**. Note that three are scenes, not scripts, because they own child nodes.

| Name | Path | Type |
|---|---|---|
| `ScoreManager` | `scripts/managers/ScoreManager.cs` | Script |
| `HighScoreManager` | `scripts/managers/HighScoreManager.cs` | Script |
| `SettingsManager` | `scripts/managers/SettingsManager.cs` | Script |
| `PowerUpCodex` | `scripts/managers/PowerUpCodex.cs` | Script |
| `AudioManager` | `scenes/managers/AudioManager.tscn` | **Scene** |
| `MusicManager` | `scenes/managers/MusicManager.tscn` | **Scene** |
| `AchievementManager` | `scenes/managers/AchievementManager.tscn` | **Scene** |

`default_bus_layout.tres` must sit in the project root alongside `project.godot`. It defines the **Master**, **Music**, and **SFX** buses that the volume sliders control.

## Enemies

All enemy types extend `Enemy`, which provides health, hit flash, contact damage, score awards, power-up drops, and death audio. Subclasses inherit registration in `LevelManager.ThreatGroup` automatically.

### Drone

- Spawns in groups, moves downward in a fast zig-zag
- Fires aimed shots with a 0.3 second warning cue, only while onscreen and far enough above the player to dodge
- 1 HP, 5000 points

### Rusher

- Spawns in formations (five across, diagonal, split left/right, diamond)
- Can enter from the top or bottom
- 2 HP, 7500 points

### Spinner

- Small, fast, fragile swarm enemy that weaves as it descends
- Three random skins from a shared sheet
- 1 HP, 1000 points
- Normal power-up drop chance is 2% to account for the large swarm sizes.

### Homer

- Seeking mine. Drifts briefly before arming, then accelerates toward the player
- On death only, fires eight HomingProjectiles in a radial burst; ordinary hits do not fire shots
- HomingProjectiles use the 4-by-2 `HomProjc.png` directional sheet with a four-frame (180-degree) offset so they face outward, travel straight at a constant 260 px/s until offscreen, and share normal enemy projectile damage (10)
- Commits to a final run within 60 pixels so it cannot orbit a last-moment dodge
- 6 HP, 9000 points

### Loner

- Heavily armoured drifting hull that does not shoot
- Three grades; higher grades appear in later cycles
- Grade A 4 HP / 8000 points, B 7 HP / 14000, C 11 HP / 22000

### Wall Hugger

- Spawns attached to the inward-facing side of incoming foreground terrain and follows its contour, reversing near the top/bottom of its vertical patrol or neighbouring wall enemies. Survives its original section scrolling away and patrols for about 30 visible seconds before exiting downward.
- Crawlers tilt smoothly with the surface slope while keeping their legs facing the wall, including when reversing direction. Their position fits the rotated feet to the contour, accounting for the enlarged sprite so they stay against the surface rather than buried or hovering.
- Fires a single standard enemy projectile straight outward along its tilt every 3.5 seconds, after a staggered 1.5-3.5 second opening delay. These shots do not aim at the player, travel at 300 px/s, deal 10 damage, and do not block stage clearing. Tune `ShotInterval`, `BulletSpeed` and `BulletDamage` on the crawler scene.
- 5 HP, 11000 points

### Organic Gun

- Spawns at a fixed attachment point on an incoming foreground formation and fires three-shot aimed bursts away from the rock. Only moves with the scrolling scenery.
- Attachment clearance accounts for the enlarged base and nearby terrain across its height, placing the body outside the rock while keeping the base against it.
- Tilts to its attachment surface. The muzzle follows this tilt, while its bursts still aim at the player and stay in the outward-facing half-plane.
- Its sixteen animation frames are a charge cycle driven by the shot countdown, so the muzzle glow peaks exactly as it fires
- Will not fire back into its own wall
- 6 HP, 12000 points

### Pod and Spores

- The Pod is a slow, heavily armoured mini-boss at 24 HP and 40000 points
- Drifts sideways at 20 px/s and descends at 90 px/s (the same downward speed as the Loner), turning inward at the side boundaries
- On death it releases twelve spaced Spores in a loose cluster. They drift down at about 24 px/s and slowly scatter apart; their paths separate instead of crossing, and spores do not physically collide with one another.
- Spores are 1 HP, 3000 points, and drop no pickups

### Breakable Asteroids

Two visual variants, SAster and GAster, with identical behaviour. Sizes are Large, Medium, and Small. Large breaks into three Medium; Medium breaks into three Small. They fall straight or diagonally and create dust when breaking.

Drop chance scales down by size (10% / 3% / 0%) because one Large asteroid produces thirteen kills in total. An even chance across all of them handed out far too many pickups per rock.

Scores are 7500 / 3000 / 1000 for Large / Medium / Small. Clearing a Large and every fragment awards 25500 total.

### Metal Asteroids

MAster asteroids are indestructible. They destroy player bullets on impact and damage the player on contact. Homing missiles deliberately ignore them, since a seeker that locked onto an indestructible target would be wasted.

### Boss

A 2.5 second warning followed by a 2.15 second slide and fade into position. 288 health, starting with one aimed shot every 1.2 seconds. At two-thirds health it fires 50% more often (every 0.8 seconds); at one-third it turns red, adds two side shots per volley, and fires another 30% faster (every 0.615 seconds). Combat text shows remaining HP percentage. Defeating it triggers a one-second sequence of explosions.

To tune, open `scenes/enemy/boss.tscn` and select **Boss**. Adjust **Max Health**, **Shot Interval**, **Bullet Damage**, **Bullet Speed**, **Warning Duration**, **Approach Duration**, and **Spread Angle**. Thresholds are fractions of maximum health, so they scale with health tuning. The boss cannot deal or take damage during its entrance.

Defeating the boss awards 100000 points.

## Power-Ups

Eleven types, each with its own pickup sound and coloured floating label. Some are permanent but deliberately small per pickup, so stacking them over a long run cannot spiral.

| Pickup | Effect | Type |
|---|---|---|
| Weapon | Weapon level +1, widens the shot spread | Permanent, capped at 4 |
| Laser | Fire cooldown -12% | Permanent, capped at 45% of base |
| Missile | Fires a missile every third shot | Permanent |
| Speed | Move speed +8% | Permanent, capped at +40% |
| Clone | Adds a trailing escort drone | Permanent, max 2 |
| Wingtip | Adds a fixed side pod firing angled shots | Permanent, max 2 |
| Shield | Restores 30 energy | Instant |
| Score | +5000 points | Instant |
| Life | Extra life | Instant |
| Invulnerability | 5 seconds of immunity | Temporary |
| Dive | Instant dash plus 2 seconds of immunity | Temporary |

Invulnerability and Dive are deliberately kept temporary; permanent immunity would trivialise the game.

### Drop sources

Pickups come mainly from kills. Each enemy has an exported `PowerUpDropChance` (default 6%) and a much rarer `LifeDropChance` (0.5%, or 50% for anything flagged `IsBoss`). Life is rolled separately and first so it is never crowded out by a regular drop. Asteroids are excluded from Life drops via `CanDropLife`.

A passive `PowerUpSpawner` also drops the occasional pickup every 25–45 seconds, never including Life.

## Escorts

Two companion types, both capped at two and both firing only while the fire button is held. Their timers are staggered so they never fire in lockstep, and they free themselves when the run ends.

- **Clone drone** trails the ship with lag, so it swings out behind during hard turns, and fires straight ahead
- **Wingtip** is bolted rigidly to the ship and fires angled outward, widening your effective cone rather than stacking shots up the middle

## Weapons

| Projectile | Notes |
|---|---|
| Bullet | Base shot. Weapon level 1–4 fires 1–4 bullets in a spread up to ±18° |
| Missile | 3 damage, slower than a bullet, colour tier tracks weapon level |
| Homing Missile | 4 damage, seeks the nearest enemy ahead of it |
| Enemy Bullet | Used by drones, organic guns, and the boss |

Missiles start dumb and begin seeking once the main weapon reaches **level 3**, so the Weapon and Missile pickups compound rather than acting independently.

Homing missiles cap their turn rate at 220°/s so they arc onto a target rather than snapping, can still be outrun, ignore enemies already behind them, and re-acquire every 0.25 seconds rather than every frame. Their sprite snaps to eight fixed headings, matching how the original art was drawn.

## Level System

Seven levels per cycle, defined as a data table in `LevelManager.BuildLevels()`. Each entry specifies how the level ends — a wave count or a duration — and a set of spawn tracks that each fire on their own interval and opening delay. Adding a level is one new entry; the phase logic below it is generic.

| # | Name | Music | Enemies |
|---|---|---|---|
| 1 | Formations | Exploration | Drones, Rushers, occasional asteroid |
| 2 | Asteroid Belt | Exploration | Asteroids, Metal Asteroids, light drone pressure |
| 3 | Swarm | Exploration | Spinner clusters, drone waves, occasional asteroids |
| 4 | Mixed Combat | Action | Drones, Rushers, Asteroids, Homers |
| 5 | Gauntlet | Action | Wall Huggers, Organic Guns, mixed asteroids |
| 6 | Hive | Action | Pods, Loners, Homers, occasional asteroids |
| 7 | Boss | Layered stems | Boss |

Progression runs `Preparing → Spawning → Clearing → Break`. After spawning finishes, the level waits for ordinary enemies, asteroid fragments, and their shots to leave or be destroyed. Wall crawlers, wall turrets, and turret shots persist into the next stage without blocking progression. They remain damageable and valid homing-missile targets. Player shots, pickups, scenery, and visual effects do not hold up progression. Progression stops immediately on game over.

### Tuning

Stage 1 sends six alternating formations; asteroid spawns do not count toward that target. Stages 2-6 spawn for 25, 26, 30, 32 and 34 seconds respectively at the default length scale, followed by clearing time and a 0.5-second break. Persistent wall enemies do not hold up this transition.

Mixed asteroid intervals for stages 1-6 are 5, 0.75, 5, 1.25, 2 and 5 seconds respectively. Stage 2 also retains a dedicated metal asteroid every six seconds. The boss stage has no extra asteroid track.

Select **LevelManager** in `scenes/main/main.tscn`:

| Property | Default | Controls |
|---|---|---|
| Level Length Scale | 1.0 | Multiplies every level's length at once |
| Initial Delay | 2 s | Breathing time when starting a run |
| Transition Delay | 0.5 s | Break after blocking threats clear |
| Health Per Boss / Stage | 0.21 / 0.09 | Additive HP bonuses after the first cycle |
| Enemy Frequency Per Boss / Stage | 0.10 / 0.02 | Additive regular-enemy spawn frequency bonuses |
| Asteroid Frequency Per Boss / Stage | 0.18 / 0.05 | Additive bonuses for breakable and metal asteroid frequency |
| Max Metal Frequency | 2.0 | Caps metal spawns at twice their original frequency |

`Level Length Scale` multiplies both timed levels and wave-count levels. At 1.0 the five timed levels total about 2.5 minutes; at 3.0 they total about 7.3 minutes, which suits the roughly 2-minute music tracks better. It can be changed while running and applies from the next level start.

Per-level values live in the table itself, for cases where one level should be longer than another rather than scaling everything evenly.

The first cycle keeps baseline HP and spawn frequency. Afterwards, each boss cleared adds 21% of original HP, 10% of original enemy frequency, and 18% of original asteroid frequency. Each subsequent stage adds 9%, 2%, and 5% respectively; a boss bonus replaces the stage bonus at cycle boundaries. Bonuses accumulate additively, never exponentially. Stages 8 / 14 / 15 therefore use HP multipliers 1.21 / 1.75 / 1.96, enemy frequency 1.10 / 1.22 / 1.32, and asteroid frequency 1.18 / 1.48 / 1.66. Loner grades still unlock across cycles.

HP is rounded to the nearest integer when each enemy spawns, including bosses, spores and breakable fragments. Existing enemies do not heal or rescale at stage transitions. Metal asteroids stay indestructible. Spawn intervals are divided by frequency; opening delays and stage enemy selections stay unchanged. Metal frequency is capped at 2x in both mixed and dedicated tracks; mixed tracks adjust their metal probability so breakable frequency can continue increasing. Formation stages gain extra waves to preserve approximately their original spawning duration (the first formation spawns immediately). Boss attacks, enemy damage, score and movement speed do not scale.

All asteroid sizes move slightly slower: large asteroids use 95% of their former velocity, medium and small use 90%, for both breakable and metal types. Fragment slowdown is applied once to movement, without compounding across splits.

### UI integration

Find the manager in the `level_manager` group and read `CurrentStage`, `CurrentLevel`, `CurrentCycle`, `CurrentLevelName`, `LevelsPerCycle`, and `Phase`. `CurrentStage` is the single overall counter; `CurrentLevel` (the encounter from 1-7) and `CurrentCycle` are calculated from it. Subscribe to `LevelStarted(int level, int cycle, string levelName)`, `LevelCleared(int level, int cycle)`, and `PhaseChanged(int phase)`; their level argument remains the encounter within the cycle so music and transitions select the correct content.

To skip ahead for testing, temporarily change the `CurrentStage` initializer in `LevelManager.cs`. Stage 10 starts Swarm in cycle 2 with HP x1.39, enemy frequency x1.14 and asteroid frequency x1.28; stage 14 is the second boss. This sets stage difficulty, not player upgrades or score. Restore the initializer to 1 for a normal run.

Read the current properties when connecting, since the manager may already be ready, and disconnect C# event handlers when the UI exits. Connect deferred if your node is a sibling: `LevelManager` joins its group during its own `_Ready`, and sibling `_Ready` order is not guaranteed.

## User Interface

| Screen | Scene | Notes |
|---|---|---|
| Start menu | `UI/start_menu/start_menu.tscn` | Logo, blinking prompt, four options |
| HUD | `UI/hud/hud.tscn` | Score, lives icons, energy bar, weapon level |
| Pause | `UI/pause/pausemenu.tscn` | Resume, Restart, Main Menu, Quit |
| Level transition | `UI/transition/leveltransition.tscn` | Level name card between levels |
| Death screen | `UI/death_screen/death_screen.tscn` | Final score, optional name entry |
| High scores | `UI/high_scores/high_scores.tscn` | Top 15 table |
| Options | `UI/options/options.tscn` | Volume sliders, fullscreen |
| Achievements | `UI/achievements/achievements.tscn` | Progress list, keyboard scrolling, reset |
| Power Index | `UI/powerups/powerindex.tscn` | Power-up encyclopedia, masked until discovered |

All screens share `UI/start_menu/retro_theme.tres`, which supplies the pixel font and button styling.

The HUD syncs through signals rather than polling: `HealthChanged`, `LivesChanged`, and `PlayerDied` from `Player`, `WeaponLevelChanged` from `PlayerWeapons`, and `ScoreChanged` from `ScoreManager`. It warns in the Output panel if any source is missing rather than failing silently.

The pause menu runs with `ProcessMode = Always` so it keeps working while the tree is paused, and clears `GetTree().Paused` before any scene change, since pause state otherwise survives the swap.

High scores persist to `user://highscores.json`. A qualifying score prompts for a name with an explicit Skip option, so nothing is recorded unless the player chooses to.

## Audio

### Sound effects

`AudioManager` owns 26 `AudioStreamPlayer` nodes, one per event, and routes them all to the SFX bus in code so the volume slider works regardless of scene settings. Calling a sound whose stream is unassigned is a silent no-op, so the game runs fine with missing files.

Coverage: menu hover and select, player shoot, hit, death, respawn and dash, enemy hit and explosion, boss warning, shoot, defeat and final explosion, high score, game over, and one distinct sound for each of the eleven pickups.

The boss warning loops as a siren for the duration of the warning phase rather than playing once, and stops when the boss begins its approach.

### Music

`MusicManager` handles three exploration tracks, three action tracks, a menu theme, and five boss stems.

Level tracks crossfade over 1.5 seconds and are chosen randomly from the pool matching the level. Requesting the track that is already playing is ignored, so the start button and the level card both asking for level 1 music will not re-roll it.

Boss music is **layered**: all five stems start in the same frame and loop together, but a random subset of between two and five is left audible while the rest sit at -80 dB. Every fight sounds different while staying perfectly in sync, and layers can be raised or lowered mid-fight without any resync work. When the boss dies the stems fade out and hand back to the level track that was interrupted.

### Settings

`SettingsManager` persists Master, Music, and SFX volumes plus fullscreen to `user://settings.cfg`, and applies them on startup. Volumes are stored linear 0–1 and converted with `Mathf.LinearToDb` only when handed to the AudioServer, since a linear slider mapped straight to decibels puts almost the whole audible range in the top few percent. Zero is special-cased to -80 dB.

## Asset Notes

The original sprite sheets use magenta `(255, 0, 255)` as a colour key, which predates alpha channels in image formats. Godot does not recognise that convention and renders it as solid pink, so all 65 affected sprites were converted to PNG with real transparency. `galaxy2.bmp` and `logo.bmp` were left as-is, since they are meant to be opaque.

The two bitmap font sheets had no glyph metadata, so `.fnt` character maps were generated for both: `font16x16` and `Font8x8`, each covering ASCII 32–127.

`Blocks.png` is the original level-editor tileset. Its top rows are labelled spawn markers naming the intended enemy roster, which is where the Wall Hugger, Pod, Homer, Loner, and Organic Gun designs came from. The remaining 32×32 industrial wall tiles are available for level backgrounds.

## Project Structure

```text
scripts/
├── enemy/
│   ├── Enemy.cs
│   ├── Drone.cs
│   ├── Rusher.cs
│   ├── Spinner.cs
│   ├── Homer.cs
│   ├── Loner.cs
│   ├── Pod.cs
│   ├── Spore.cs
│   ├── WallHugger.cs
│   ├── OrganicGun.cs
│   ├── Boss.cs
│   ├── BreakableAsteroid.cs
│   ├── MetalAsteroid.cs
│   └── spawners/
│       ├── DroneSpawner.cs
│       ├── RusherSpawner.cs
│       └── AsteroidSpawner.cs
│
├── projectiles/
│   ├── Bullet.cs
│   ├── Missile.cs
│   ├── HomingMissile.cs
│   └── EnemyBullet.cs
│
├── powerups/
│   ├── PowerUp.cs
│   ├── PowerUpType.cs
│   ├── PowerUpSpawner.cs
│   └── PowerUpPopup.cs
│
├── effects/
│   ├── Explosion.cs
│   ├── ScorePopup.cs
│   └── AsteroidDust.cs
│
├── managers/
│   ├── LevelManager.cs
│   ├── ScoreManager.cs
│   ├── HighScoreManager.cs
│   ├── HighScoreEntry.cs
│   ├── AudioManager.cs
│   ├── MusicManager.cs
│   ├── SettingsManager.cs
│   ├── AchievementManager.cs
│   ├── Achievement.cs
│   └── PowerUpCodex.cs
│
├── player/
│   ├── Player.cs
│   ├── PlayerVisuals.cs
│   ├── PlayerWeapons.cs
│   ├── CloneDrone.cs
│   └── Wingtip.cs
│
└── ui/
    ├── HUD.cs
    ├── StartMenu.cs
    ├── OptionsMenu.cs
    ├── HighScoresMenu.cs
    ├── DeathScreen.cs
    ├── PauseMenu.cs
    ├── LevelTransition.cs
    ├── AchievementsMenu.cs
    ├── AchievementPopup.cs
    ├── PowerUpIndexMenu.cs
    └── PowerUpStatus.cs
```

```text
assets/
├── 24bit/            sprites, fonts, and generated .fnt maps
└── audio/
    ├── sfx/          26 effect files
    └── music/        12 tracks and boss stems
```

## Development Notes

For fullscreen to work when testing from the editor, open the **Game** tab's menu and turn off **Embed Game on Next Play**, then stop and run again. Godot's embedded game window does not support window-mode changes, even when it floats outside the editor. This is a local editor preference, so each developer must set it for their checkout. Standalone games support the options page's fullscreen toggle normally.

C# does not hot-reload. After editing a script, build with the hammer icon before running, and check the MSBuild panel for errors. If a compile fails anywhere in the project, Godot keeps running the last successful build, which makes new changes appear to have no effect.

## Foreground scenery

Connected foreground walls scroll along both screen edges throughout gameplay, including stage transitions and boss fights. Each side has broad, independently seeded waves overlaid with short angular rock facets and small chips, making the silhouette jagged without returning to long spikes or alternating wide formations and thin necks. Width is limited to 24-154 pixels, with the maximum about 20% narrower than the previous 192-pixel reach. The existing lighter rock face from `Blocks.png` follows this contour, with occasional machinery embedded inside it instead of projecting ledges. Sections sample the same continuous terrain coordinates and overlap by one row, so their edges join without resetting the profile. The dimmer scenery behind them stays decorative; foreground collision outlines follow the visible artwork. Crawlers and turrets follow the underlying smooth profile with a little clearance for the chips, avoiding jitter over each small rock.

- Foreground is indestructible cover: the player stops against it and can slide along its edges without damage or teleporting. Dashes also stop at terrain. If scrolling terrain closes a gap around the ship, overlap recovery moves it inward to the nearest clear position at the same height, with a small clearance and no damage. Clones and wingtips remain harmlessly passable.
- Player bullets, missiles, enemy bullets and Homer death projectiles disappear on impact.
- Regular enemies and the boss ignore foreground collision. Wall huggers and organic guns attach to spaced positions on incoming sections above the screen. Guns remain fixed; huggers continuously crawl up and down, adjusting X gradually around the section's profile and keeping 72 pixels between wall enemies. Foreground scrolls at 35 pixels per second to keep encounters visible longer. Longer sections support multiple enemies. The central corridor stays clear for the boss and player respawn.
- Scenery never counts toward stage clearing and continues scrolling at 35 px/s.

No detached foreground islands spawn inside the playfield; all foreground terrain connects to the outer walls.

Upgrades check the actual terrain outlines with 32 pixels of clearance and 96 pixels of downward lookahead, both at spawn and while falling. Unsafe drops move inward; usable side gaps remain available. Passive upgrades spawn in the central X range 300-660; normal enemy waves also spawn within X 300-660, with formation spacing preserved. Wall huggers and organic guns retain side-wall spawns. Enemies can still move outside that range after spawning, and spores/asteroid fragments originate at their parent enemy.

Select **ForegroundScenery** in `scenes/main/main.tscn` and expand **Rock Edge** in the Inspector. **Jaggedness** (default 24) controls how far rock corners project or recede; **Rock Chunk Size** (default 48 px) controls their vertical spacing, with larger values producing larger, broader chunks and smaller values producing more frequent corners. **Fine Roughness** (default 0) adds tiny edge chips; leave it at zero to avoid a fuzzy outline. Set both Jaggedness and Fine Roughness to zero for the smooth underlying waves. Restart the game after tuning so all generated sections use the same settings. Wall-enemy clearance adjusts with the roughness settings.

The overall width limits and hill frequency remain in `scripts/scenery/ForegroundScenery.cs`. Streaming sections are 384 pixels tall and are separate from Rock Chunk Size. Foreground uses collision layer 6 and detects projectile layers, with a matching solid body that blocks the player.

## Stage scenery switching

Two backdrop systems run side by side and the level table decides which generates. `SceneryGenerator` produces the drifting rock formations of open space; `ForegroundScenery` produces the cave walls described above.

Each `LevelDefinition` carries a `Scenery` value of `Space` or `Cave`, applied at stage start by `LevelManager.ApplyScenery()`. Only the Gauntlet is a cave stage, since it is the one built around wall-mounted enemies.

Switching off does not clear anything: existing walls and rock formations keep scrolling and free themselves at the bottom, so leaving the cave reads as flying out of it. Entering is handled differently. Walls scroll at 35 px/s, so waiting for them would take about 20 seconds of a 32-second stage and the wall enemies would have nothing to mount on until then. `SetGenerating(true, true)` fills the screen in a single frame instead, timed to happen while the level transition card is fading over the top.

`SmoothEdgeX()` is keyed on the live section count rather than the generating flag. When the cave stops generating the last walls are still on screen, and anything mounted on them has to keep tracking the real rock until they are gone. With no sections present it returns the plain screen edge, so crawlers never cling to an invisible surface in open space.

## Achievements

Thirteen achievements, persisted to `user://achievements.cfg`.

| Achievement | Condition |
|---|---|
| First Blood | Score your first points |
| Getting Started | Reach 100,000 points |
| Sharpshooter | Reach 500,000 points |
| Ace Pilot | Reach 1,000,000 points |
| Fully Armed | Reach weapon level 4 |
| Not Alone | Fly with two clone escorts at once |
| Cave Diver | Reach the Gauntlet |
| Into the Hive | Reach the Hive |
| Face to Face | Reach a boss encounter |
| Boss Slayer | Defeat a boss *(hidden)* |
| Full Circle | Complete an entire cycle *(hidden)* |
| Untouchable | Clear a stage without taking damage *(hidden)* |
| Flawless | Reach a boss without losing a life *(hidden)* |

Hidden achievements display as `???` until earned so the list does not spoil later stages.

`AchievementManager` is deliberately self-contained. It listens for `Player`, `PlayerWeapons` and `LevelManager` entering the tree and subscribes to signals those classes already emit, so no gameplay script calls into it and no enemy code needed changing. Hooking on `NodeAdded` rather than once at startup means it keeps working across scene changes.

Unlock toasts slide in from the right for 3.4 seconds and queue rather than stack, since clearing the boss stage can unlock three at once. The toast lives inside the manager's own scene, so it appears over any scene without being added to each one. The achievements screen scrolls with Up/Down, Page Up/Down and Home/End, and has a two-step **RESET** button that needs a second press within three seconds to confirm.

## Power Index

`PowerUpCodex` keeps two separate things: a persistent record of every power-up ever collected, saved to `user://powerups.cfg`, and per-run tallies that reset whenever a new `Player` enters the tree.

The index screen lists all eleven types with names shown as `???` and descriptions withheld until first collected, so it fills in through play rather than being a manual handed over up front.

During a run, `powerupstatus.tscn` shows what is currently active above the weapon level readout, as compact rows such as `WPN x3`, `LSR x2`, `CLN x2`. Only persistent upgrades appear; shield, score, extra life, invulnerability and dive are moments rather than states, and listing them as active would be misleading.

Counting pickups in the codex rather than reading the player's state keeps this out of the gameplay classes entirely. `PowerUp` reports each collection with a single line, and nothing had to be exposed from `Player` or `PlayerWeapons`, whose laser stacks and speed multiplier are private.

## Planned

- Destructible scenery props
- Control remapping in the options menu
- Kill-count achievements, which would need a hook in `Enemy.HandleDeath`
- Additional cycles and enemy variants