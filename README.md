Squidweird


A 2D Unity platformer prototype where the player uses multiple “tentacles” as a
physics-based grappling and swinging system. The project focuses on grappling
mechanics, platforming, and experimental interactions (e.g., temporary platforms
between two anchors).

**Features** 
- Multiple tentacles with spring physics, target tracking, and break logic under high force.
- Grappling to anchor points with dynamic strand length.
- 2D platforming with jump/run, respawn system, and level progression.
- UI menu and audio/SFX management.

**Controls (Default)** 
- `A/D`: Move
- `Space`: Jump
- `Left Mouse`: Attach active tentacle 
- `Right Mouse`: Detach active tentacle
- `Mouse Wheel` or `1`-`5` : Switch active tentacle
- `W/S`: Extend/shorten tentacle
- `E`: Detach all tentacles
- `F`: Grow new segemnts starting from the anchor you are attached to
- `C`: Cut active tentacle
- `Q`: Auto attach to a neare anchorpoint (available if anchor pulsates)
- `O,P`: zoom-in and out
- `Esc`: In-game menu

**Requirements** - Unity `6000.2.9f1` (see `ProjectSettings/ProjectVersion.txt`)

**Run the Game** 1. Open the project in Unity. 2. Load
`Assets/Scenes/Menu.unity`. 3. Press Play.

or use the BeardClimbing.exe in the EXE Folder

**Build Scenes (Order)** 1. `Assets/Scenes/Menu.unity` 2.
`Assets/Scenes/LevelTutorial.unity` 3. `Assets/Scenes/Level_3.unity` 4.
`Assets/Scenes/Level_4_Enemies.unity` 5. `Assets/Scenes/MainScene.unity`

**Project Structure (Partial)** - `Assets/Scenes/`: Game and test scenes -
`Assets/Scripts/`: Gameplay logic (movement, grappling, enemies, UI, audio) -
`Assets/Prefabs/`, `Assets/Animations/`, `Assets/Art/`: Content and assets -
`ProjectSettings/`: Unity project settings

**Notes** - Grappling logic lives in `Assets/Scripts/BeardGrapplingSystem.cs`. -
Player movement is implemented in `Assets/Scripts/Walking.cs`.

**Known Issues** 
- You may encounter invisible walls; you can overcome them by
jumping or briefly moving in the opposite direction.
- If you run into issues with your tentacles, press `K` to reload the tentacles.
