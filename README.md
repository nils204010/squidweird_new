=# BeardSwing

A 2D Unity platformer prototype where the player uses multiple “beard strands” as a physics-based grappling and swinging system. The project focuses on grappling mechanics, platforming, and experimental interactions (e.g., temporary platforms between two anchors).

**Features**
- Multiple beard strands with spring physics, target tracking, and break logic under high force.
- Grappling to anchor points with dynamic strand length.
- 2D platforming with jump/run, respawn system, and level progression.
- UI menu and audio/SFX management.

**Controls (Default)**
- `A/D`: Move
- `Space`: Jump
- `Left Mouse`: Shoot/extend active strand
- `Right Mouse`: Detach active strand
- `Mouse Wheel` or `1` - `5` : Switch active strand
- `W/S`: Extend/shorten strand
- `E`: Detach all strands
- `C`: Cut active string
- `Q`: Special action (when exactly 2 strands are attached to different anchors and are short enough, creates a platform + boost)
- `O,P`: zoom-in and out 
- `Esc`: In-game menu

**Requirements**
- Unity `6000.2.9f1` (see `ProjectSettings/ProjectVersion.txt`)

**Run in Editor**
1. Open the project in Unity.
2. Load `Assets/Scenes/Menu.unity`.
3. Press Play.

**Build Scenes (Order)**
1. `Assets/Scenes/Menu.unity`
2. `Assets/Scenes/LevelTutorial.unity`
3. `Assets/Scenes/Level_3.unity`
4. `Assets/Scenes/Level_4_Enemies.unity`
5. `Assets/Scenes/MainScene.unity`

**Project Structure (Partial)**
- `Assets/Scenes/`: Game and test scenes
- `Assets/Scripts/`: Gameplay logic (movement, grappling, enemies, UI, audio)
- `Assets/Prefabs/`, `Assets/Animations/`, `Assets/Art/`: Content and assets
- `ProjectSettings/`: Unity project settings

**Notes**
- Grappling logic lives in `Assets/Scripts/BeardGrapplingSystem.cs`.
- Player movement is implemented in `Assets/Scripts/Walking.cs`.

**Known Issues**
- You may encounter invisible walls; you can overcome them by jumping or briefly moving in the opposite direction.
- If you run into issues with your tentacles, press `K` to reload the tentacles.

