# Crystal Maze

A 3D top-down maze game made in **Unity 6** with **C#** for our final semester project in *Game Programming Using Unity* (Riphah International University).

You are trapped in a maze guarded by robots. In each of the **3 levels**, find all the crystals to open the exit gate, then escape before the timer runs out. Guard robots patrol the corridors and chase you when they see you. Spike traps pop out of the floor, and hearts restore your health. Every level is a new maze with more crystals, more traps and faster robots.

![Gameplay](Docs/Screenshots/02_Gameplay.png)

## Team

- Muhammad Tawha
- Muhammad Hammad

## Features

- **3 levels** that get harder:

  | | Level 1 | Level 2 | Level 3 |
  |---|---|---|---|
  | Crystals | 3 | 4 | 5 |
  | Guard robots | 4 | 5 | 6 |
  | Robot chase speed | 4.2 | 4.6 | 5.0 |
  | Spike traps | 3 | 5 | 7 |
  | Time limit | 2:30 | 2:30 | 3:00 |

- **3D player movement and jumping** using a Rigidbody and Unity's new Input System (keyboard or gamepad). The walls are taller than the jump, and an invisible ceiling makes sure nobody can jump over them.
- **Guard robot AI** built on Unity's **NavMesh**:
  - robots patrol between points
  - they use line of sight (a Raycast) to spot you, then turn their eye red and chase you
  - they lose interest when you break line of sight
- **Spike traps** that pop up and down on a loop (jump over them or time your run)
- **Crystals** to collect. The **exit gate** opens with an animation once you have all 3.
- **Heart pickups** (+1 health, up to 5)
- **Health system** with a short invincibility "blink" after taking damage
- **HUD** showing the level, crystals, hearts and a countdown timer (turns red when time is low), plus on-screen messages
- **Total time** for the whole run, and the **best escape time** saved with PlayerPrefs
- **Try Again** on the Game Over screen restarts the level you lost on
- **Pause menu** (Esc / P) with Resume and Main Menu buttons
- **6 scenes**: Main Menu (with How To Play), Level 1, Level 2, Level 3, Game Over and Victory
- **Animations**: spinning crystals and hearts, spike traps, gate door opening, hovering robots, pulsing title
- **Sound effects and music**: crystal collect, heart pickup, hurt, jump, robot alert, gate opening, victory, game over and background music
- **Smooth camera** that follows the player from above

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | W A S D / Arrow keys | Left stick |
| Jump | Space | A button |
| Pause | Esc or P | Start |

## How to win and lose

- **Finish a level:** collect all of its crystals, then walk through the open exit gate. The next level starts.
- **Win:** escape through the gate of Level 3.
- **Lose:** your health reaches 0 (robots and spikes cost 1 heart each), or the timer reaches 0.
- After losing you can **Try Again** (same level) or go back to the **Main Menu**. After winning you can **Play Again** from Level 1.

## Technologies used

- Unity 6 (6000.3.26f1), 3D template with the Built-in Render Pipeline
- C#
- Unity Input System (Input Actions asset)
- AI Navigation package (NavMeshSurface and NavMeshAgent) for robot pathfinding
- Rigidbody physics, colliders, triggers and Raycasts
- Animator Controllers and Animation Clips
- TextMeshPro for UI text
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

### Make a new Windows build
Go to `File > Build Profiles > Windows`. Check that the six scenes are listed with MainMenu first, then click **Build** and choose the `Builds/Windows` folder.

## Project structure

```
Assets/
  Animations/   Animation clips and Animator Controllers
  Audio/        Music and sound effects
  Input/        GameControls input actions (Move, Jump, Pause)
  Materials/    Colors and textures for the walls, floor, robots and pickups
  Prefabs/      Player, GuardRobot, Crystal, Heart, SpikeTrap, ExitGate, Wall
  Scenes/       MainMenu, Level1, Level2, Level3 (each with its NavMesh data), GameOver, Victory
  Scripts/      All C# scripts (see below)
  Sprites/      HUD icons, floor tile and game icon
Docs/           Screenshots and other documents
```

## Scripts

| Script | What it does |
|---|---|
| `PlayerController` | Moves and rotates the player, jumps when grounded, takes damage from robots and spikes, and blinks while invincible |
| `CameraFollow` | Smoothly follows the player from above |
| `GuardRobot` | Patrols between points with a NavMeshAgent, chases the player when it can see them, and pauses briefly after a hit |
| `Crystal` | Collected on touch and tells the GameManager |
| `HeartPickup` | Gives +1 health (only if health isn't full) |
| `ExitGate` | Plays the opening animation and turns its light green, then wins the game when the player walks in |
| `GameManager` | One per level. Tracks crystals, health and the timer, updates the HUD, loads the next level when the gate is reached, and handles winning and losing |
| `PauseMenu` | Pauses and resumes the game with `Time.timeScale` |
| `SceneLoader` | Button functions: Play, Try Again, Main Menu, Quit |
| `ResultScreen` | Shows the level reached, crystals, total time and best escape time on the Game Over and Victory screens |

## Screenshots

| Main Menu | How To Play |
|---|---|
| ![Main Menu](Docs/Screenshots/01_MainMenu.png) | ![How To Play](Docs/Screenshots/01b_HowToPlay.png) |
| **Level 1** | **Paused** |
| ![Level 1](Docs/Screenshots/02_Gameplay.png) | ![Paused](Docs/Screenshots/03_Paused.png) |
| **Level 2** | **Level 3** |
| ![Level 2](Docs/Screenshots/06_Level2.png) | ![Level 3](Docs/Screenshots/07_Level3.png) |
| **Victory** | **Game Over** |
| ![Victory](Docs/Screenshots/04_Victory.png) | ![Game Over](Docs/Screenshots/05_GameOver.png) |

## Credits

- All 3D models are built from Unity's primitive shapes (cubes, spheres, capsules, cylinders).
- The music, sound effects, HUD icons, floor texture and game icon were made by us for this project.
- Font: Liberation Sans (included with TextMeshPro).
- Built with Unity, the Unity Input System and the AI Navigation package.
