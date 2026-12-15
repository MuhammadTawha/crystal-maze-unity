# Crystal Maze

A 3D top-down maze escape game made in **Unity 6** with **C#** for our final semester project in *Game Programming Using Unity* (Riphah International University).

You are trapped in a maze guarded by robots. Collect every crystal to open the exit gate, then escape before the timer runs out. There are **4 levels**, and **every maze is generated new each time you play**. Each level adds a new twist: first you only survive, then you fight back with a power-up, then the lights go out, and in the finale a boss called **The Warden** hunts you through the biggest maze of all.

![Level 1 intro](Docs/Screenshots/02_Level1_Intro.png)

## Team

- Muhammad Tawha
- Muhammad Hammad

## The four levels

| | 1. Survival | 2. Fight Back | 3. Lights Out | 4. The Warden |
|---|---|---|---|---|
| New twist | Learn the basics: avoid robots, collect crystals | **Pulse Core** power-up: glow and smash robots | **Darkness** (lantern only) + **Chrono Core** time freeze | **Boss chase**: The Warden + every power-up |
| Maze size (blocks) | 17 x 13 | 21 x 15 | 23 x 17 | 27 x 19 |
| Dead ends opened up | 45% | 30% | 20% | 10% (most dead ends) |
| Crystals | 3 | 4 | 5 | 6 |
| Guard robots | 3 | 5 | 6 | 7 + The Warden |
| Robot patrol / chase speed | 2.4 / 4.0 | 2.7 / 4.4 | 3.0 / 4.8 | 3.3 / 5.2 |
| Robot brain | see and chase | + run away from a powered player | + search where they last saw you | + call nearby robots for help |
| Spike traps / hearts | 2 / 1 | 4 / 2 | 6 / 2 | 8 / 3 |
| Time limit | 2:30 | 3:00 | 3:30 | 5:00 |
| Look | cool blue neon | sunset orange | near-black, violet, fog | crimson, red fog |

## Features

- **Procedural mazes.** A recursive-backtracker algorithm builds a new maze each time a level starts. Some dead ends are then opened up to make loops, and fewer are opened on later levels. A breadth-first search checks every maze before it is used: the exit and every crystal must be reachable, and the best route must fit easily inside the time limit. A maze that fails is thrown away and a new one is made.
- **Runtime NavMesh.** The robots' walkable area is baked while the game runs (`NavMeshSurface.BuildNavMesh()`), so the AI works on mazes that did not exist before the level started.
- **Guard robot AI** with six behaviours: patrol, chase (line of sight with a Raycast), search (remembers where it last saw you), flee (from a powered-up player), frozen and stunned. Smarter behaviours are switched on in later levels.
- **Pulse Core** (level 2+): for 8 seconds the player glows (aura ring, sparks, light) and runs 20% faster. Robots turn blue and run away, and touching one destroys it with an explosion, a sound, camera shake and a short slow-motion moment. Kills in a row give **combo** points. A countdown ring on the HUD shows the time left, and the aura flickers and ticks in the last 2 seconds. Destroyed robots warp back in after 10 seconds.
- **Chrono Core** (level 3+): freezes every robot (and the Warden) for 6 seconds, tints the screen icy blue and slows the music down.
- **The Warden** (level 4): a boss that wakes up when you take the first crystal. It always knows where you are, gets faster with every crystal you collect, and has a 3-hit health bar. Hit it while glowing to stun it and send it away.
- **Darkness** (level 3): the only light comes from the player's lantern, the robots' eyes and the crystals.
- **Score system**: crystals, robots, hearts, power-ups and Warden hits give points. At the end of a level you get a time bonus, a health bonus and a +500 flawless bonus, plus a rating of up to 3 stars.
- **Level transitions**: each level opens with a title card while the camera shows the whole maze and then flies down to the player. Reaching the exit plays a fanfare and confetti, the camera pulls back, and a stats card counts up your time, crystals, robots destroyed, hearts lost, bonuses and stars.
- **Victory screen** with full run stats: final score, rank (S/A/B/C), total time, crystals, robots destroyed, hearts lost, Warden result, stars and a per-level table. High score and best time are saved with PlayerPrefs.
- **Main menu** with Level Select (levels unlock as you beat them and show your best stars), How To Play and a slowly orbiting 3D diorama.
- **Exit arrow**: once the gate is open, a green arrow at the player's feet points to it, and a fountain of green light marks the gate.
- **Look and feel**: a different color theme, lighting, fog and post-processing (bloom, vignette, color grading) for every level. Neon wall edges, particle effects, screen flashes, camera shake and screen fades between scenes.
- **Audio**: a different music track for each level, plus 19 sound effects (power-up, explosion, freeze, Warden roar, level complete fanfare, stat ticks, star dings and more).
- **Pause menu** (Esc / P) with Resume, Restart Level and Main Menu. **Game Over** with Try Again (same level) and Main Menu.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | W A S D / Arrow keys | Left stick |
| Jump | Space | A button |
| Pause | Esc or P | Start |
| Skip the level intro | Any key | |
| Menus | Mouse, or arrow keys + Enter | D-pad + A |

Tip for demos: pressing **F2** on the main menu unlocks every level in Level Select.

## How to win and lose

- **Finish a level:** collect all of its crystals, then walk through the open exit gate.
- **Win:** escape through the gate of Level 4. The Victory screen shows your full stats.
- **Lose:** your health reaches 0 (robots, the Warden and spikes cost 1 heart each), or the timer reaches 0.
- After losing you can **Try Again** (same level) or go back to the **Main Menu**.

## Technologies used

- Unity 6 (6000.3.26f1), 3D, Built-in Render Pipeline
- C#
- Unity Input System (Input Actions asset)
- AI Navigation package (NavMeshSurface baked at runtime, NavMeshAgent)
- Post Processing Stack v2 (bloom, vignette, color grading, chromatic aberration)
- Rigidbody physics, colliders, triggers and Raycasts
- Animator Controllers and Animation Clips (gameplay objects and UI)
- Particle Systems
- TextMeshPro UI
- Git and GitHub for version control

## How to run

### Play the Windows build
1. Go to the **Releases** page of this repository and download **`CrystalMaze-Windows.zip`**.
2. Unzip it and run **`CrystalMaze.exe`**. Keep the other files and folders next to the `.exe`.
3. If Windows SmartScreen warns about an unknown app, click **More info > Run anyway**. The game is not code-signed.

### Open the project in Unity
1. Install **Unity 6000.3.26f1** (or any newer Unity 6 version) through Unity Hub.
2. In Unity Hub choose **Add > Add project from disk** and select this folder.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

The level scenes look almost empty in the editor: the maze is generated when you press Play. Each level's size, number of robots and other settings are on its **MazeGenerator** object.

### Make a new Windows build
Go to `File > Build Profiles > Windows`. Check that the seven scenes are listed with MainMenu first, then click **Build** and choose the `Builds/Windows` folder.

## Project structure

```
Assets/
  Animations/   Animation clips and Animator Controllers (pickups, robots, Warden, gate, UI pop-ins)
  Audio/        4 music tracks and the sound effects
  Fonts/        Russo One font (SIL Open Font License)
  Input/        GameControls input actions (Move, Jump, Pause)
  Materials/    Per-level wall, edge and floor materials, plus pickups, robots and particles
  Prefabs/      Player, GuardRobot, Warden, Crystal, Heart, PulseCore, ChronoCore, SpikeTrap, ExitGate, Wall
    Effects/    Particle effects (explosions, bursts, confetti, fireworks, warp-in)
  Scenes/       MainMenu, Level1-Level4, GameOver, Victory
  Scripts/      All C# scripts (see below)
  Settings/     Post-processing profiles (one per scene)
  Sprites/      HUD icons, floor tile and game icon
Docs/           Screenshots and other documents
```

## Scripts

| Script | What it does |
|---|---|
| `MazeGenerator` | Builds the level's random maze (recursive backtracker), opens some dead ends, places the exit, crystals, robots, traps and pickups, checks the maze with a BFS, then bakes the NavMesh |
| `GameManager` | One per level. Runs the level states (intro, playing, level complete, game over), tracks crystals, health, timer, score and power-ups, and saves results with PlayerPrefs |
| `HUD` | Shows everything on screen: counters, score pop-ups, messages, power-up timers, boss bar, the level intro card and the stats card |
| `PlayerController` | Movement, jumping, damage and blinking, the Pulse Core aura, destroying robots while powered up, and the exit arrow |
| `GuardRobot` | NavMesh robot with patrol, chase, search, flee, frozen and stunned behaviours. It is destroyed by a powered player and respawns later |
| `WardenBoss` | The level 4 boss: sleeps, wakes up, always hunts the player, speeds up with each crystal, and takes 3 hits |
| `PowerUp` | Pulse Core or Chrono Core pickup that comes back 20 seconds after it is used |
| `CameraFollow` | Smooth follow camera with a maze overview, a level-complete pull-back and camera shake |
| `Crystal` / `HeartPickup` | Pickups with particle bursts and sounds |
| `ExitGate` | Opens with an animation and a green beacon, and completes the level |
| `PauseMenu` | Pauses and resumes with `Time.timeScale` |
| `SceneLoader` | Scene changes with a fade to black (Play, Level Select, Try Again, Restart, Main Menu, Quit) |
| `MenuScreen` | Main menu: high score, Level Select locks and stars, orbiting camera |
| `ResultScreen` | Game Over and Victory stats |

## Screenshots

| Main Menu | Level Select |
|---|---|
| ![Main Menu](Docs/Screenshots/01_MainMenu.png) | ![Level Select](Docs/Screenshots/01d_LevelSelectUnlocked.png) |
| **Level 1: Survival** | **Level 2: Pulse Core** |
| ![Level 1](Docs/Screenshots/03_Level1.png) | ![Level 2](Docs/Screenshots/04_Level2_Pulse.png) |
| **Level 3: Lights Out** | **Level 3: Time Freeze** |
| ![Level 3](Docs/Screenshots/06_Level3_Dark.png) | ![Freeze](Docs/Screenshots/07_Level3_Freeze.png) |
| **Level 4: The Warden** | **Level 4 intro** |
| ![Level 4](Docs/Screenshots/08_Level4_Warden.png) | ![Level 4 intro](Docs/Screenshots/08a_Level4_Intro.png) |
| **Level complete** | **Stats card** |
| ![Level complete](Docs/Screenshots/09_LevelComplete.png) | ![Stats](Docs/Screenshots/10_StatsCard.png) |
| **Victory** | **Game Over** |
| ![Victory](Docs/Screenshots/11_Victory.png) | ![Game Over](Docs/Screenshots/12_GameOver.png) |

## Credits

- All 3D models are built from Unity's primitive shapes (cubes, spheres, capsules, cylinders, quads).
- The music, sound effects, HUD icons, floor texture and game icon were made by us for this project.
- Fonts: **Russo One** by Jovanny Lemonad (SIL Open Font License 1.1, license in `Assets/Fonts/RussoOne-OFL.txt`) and Liberation Sans (included with TextMeshPro).
- Built with Unity, the Unity Input System, the AI Navigation package and the Post Processing Stack v2.
