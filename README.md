# Om Touk (អុំទូក)

*A single-player 3D Khmer longboat racing game inspired by Cambodia's Bon Om Touk Water Festival.*

Om Touk is a single-player Unity game created for the CADT Game Development final project. Race a traditional Khmer longboat against three AI opponents along a scenic Cambodian river through a village, riverside forest, farmlands, and festival finish.

## Objective and rules

Cross the festival finish line ahead of three rival AI boats in the shortest possible time.

- **Play** launches the official competitive race against **three AI opponents**. Pass all **checkpoints** in order and cross the finish line to record your placing, completion time, and collected coins.
- **Practice** opens a shorter, deserted solo river course with **no houses, no coins, and no AI rivals**. After the countdown and a brief **2-second straight launch**, follow the interactive 5-step tutorial to learn steering, rhythmic paddling, obstacle avoidance, and crossing the finish line. Practice runs never affect official records.
- **Personal Records** (accessible from its own dedicated screen on the Main Menu) displays your best time, last official race time, last finishing position, total completed races, total collected coins, and recent run history. Records are saved locally.
- The **Paddle Rhythm** indicator runs continuously during racing. Press **Space** (or gamepad South) near the center target to earn **GOOD** or **PERFECT** strokes, build a combo, and trigger a speed boost. Boost fades while you coast or turn sharply.
- **Obstacles** include floating logs, river rocks, mangroves, and riverbanks. Colliding with them slows you down or deflects the hull; if you become stuck while trying to move, the automatic **recovery system** returns your boat safely to the course.
- **Restart** resets the boat, clock, checkpoints, coins (in Racing), AI opponents, and tutorial progress (in Practice).
- The race timer counts **up** to measure your run; it is not a countdown.

## Course zones and game modes

### Official racing course (`Racing.unity`)

| Zone | Area | Description |
|---|---|---|
| CP-0 | Khmer Village Start | Starting line framed by stilt houses, docks, flags, and festival spectators |
| CP-1 | Riverside Forest | Shaded riverbank stretch with mangroves, river rocks, and floating logs |
| CP-2 | Farmlands & Paddies | Open river corridor bordered by rice paddies, banana rows, and palms |
| CP-3 | Mid-Course Stretch | Winding navigation section with tighter obstacle placement and racing lines |
| CP-4 | Festival Finish | Final approach through Cambodian flags and pavilions to the finish gate |

### Interactive practice tutorial (`PracticeTutorial.unity`)

After the **3-2-1-GO!** countdown and a **2-second** straight auto-cruise, the tutorial guides you through five steps. Steps 1–3 pause for the displayed keyboard or gamepad input. The boat demonstrates each action and automatically steers back toward the river center. Free steering and paddling start at step 4.

| Step | Title | Instruction | Goal |
|---|---|---|---|
| 1/5 | **Steer Left** | `Tap A or Left Arrow to steer left.` | Trigger a left turn |
| 2/5 | **Steer Right** | `Tap D or Right Arrow to steer right.` | Trigger a right turn |
| 3/5 | **Rhythmic Paddling** | `Press Space to paddle in rhythm.` | Perform a paddle stroke with the rhythm bar visible |
| 4/5 | **Avoid the Obstacle** | `Steer around the obstacle ahead.` | Navigate past the floating log |
| 5/5 | **Reach the Finish Line** | `Reach the finish line to complete your practice.` | Cross the finish gate to complete Practice |

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| **Steer** | **A / D** or **← / →** | Left stick |
| **Paddle (on beat)** | **Space** | South face button |
| **Pause / resume** | **Esc** | Start / Menu |
| **Restart** | **R** (on results, **Enter** activates the selected button) | Select or Pause / Results button |
| **Menu navigation** | **Arrow keys / W / A / S / D**, **Enter**, **Esc** (Back) | D-pad, South (Submit), East (Back) |

## Unity version and requirements

| Component | Version / requirement |
|---|---|
| Unity Editor | **6000.3.8f1** (Unity 6) |
| Render pipeline | Universal Render Pipeline **17.3.0** |
| Input | Unity Input System **1.18.0** |
| Splines | Unity Splines **2.8.2** |
| Source assets | **Git LFS** required for binary assets |
| Controls | Keyboard (or compatible gamepad) |
| Available standalone builds | **macOS** and **Windows 64-bit** |

Package versions are recorded in `Packages/manifest.json` and `Packages/packages-lock.json`.

## Gameplay video

**[Om Touk Walkthrough](https://youtu.be/SESn1CiXBAQ)**

## GitHub Repository

**[Om Touk Repository](https://github.com/K-Sothearith/Om_Touk)**

## Setup and play in Unity

1. Install **Git LFS**, **Unity Hub**, and Unity Editor **6000.3.8f1**. Include **Mac Build Support** for macOS builds or **Windows Build Support (Mono)** for Windows builds.
2. Clone the repository and pull LFS assets:

   ```bash
   git lfs install
   git clone https://github.com/K-Sothearith/Om_Touk.git
   cd Om_Touk
   git lfs pull
   ```

3. In Unity Hub, choose **Add project from disk** and select the cloned folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. Open the project with Unity **6000.3.8f1** and wait for assets and packages to finish importing.
5. Open **`Assets/Scenes/MainMenu.unity`**.
6. Press **Play**. From the menu, choose **Play** (`Racing.unity`), **Personal Records**, **Practice** (`PracticeTutorial.unity`), or **Quit**.
7. Press **Esc** during a run to pause, restart, switch to Practice, or return to the Main Menu.

Open the existing scenes directly; scene-generation tools are not required to play. Unity generates its local cache folders on first import.

## Playable build — macOS

1. Download and extract the latest macOS build archive from **[GitHub Releases](https://github.com/K-Sothearith/Om_Touk/releases/tag/v1.0.0)**.
2. Open **`Om Touk.app`** on macOS.
3. Choose **Play**, **Personal Records**, or **Practice** using a keyboard or gamepad.

## Playable build — Windows 64-bit

1. Download the latest Windows build archive from **[GitHub Releases](https://github.com/K-Sothearith/Om_Touk/releases/tag/v1.0.0)**.
2. Use **Extract All** to extract the complete archive.
3. Open **`Om Touk.exe`** inside the extracted folder.
4. Keep the executable, data directory, and all accompanying DLLs together in the same folder.

Build files are ignored by Git and distributed separately through **[GitHub Releases](https://github.com/K-Sothearith/Om_Touk/releases)**.

## Team members and contributions

| Team member | Role | Technical contributions |
|---|---|---|
| Kong Sothearith | Project Lead, Environment Designer & AI Boats | Create an immersive Cambodian environment along the river, AI Opponents, Spline Navigation, AI Boat Personalities, Project Integration, Testing and Optimization |
| Kov Cheaching | Core Gameplay & UI Developer | Player Controls, Boat Physics, Camera, Paddling Mechanics, Boat Models, Crew Animation and Documentation |
| Sakal Munyreach | Race & Systems Developer | Practice Scene, Race Progression, and Ranking |
| Sereywath Rathanak | Assets, Animation & UI Developer | Local Game Data, Game Interfaces (Menu & HUD), and Audio |

## Asset credits

### Environment and boats

The race scene uses selected meshes from these Unity Asset Store packs through Om Touk scenery prefabs.

| Asset pack | Source | Use in Om Touk | Imported folder |
|---|---|---|---|
| **Low Poly Trees and Vegetation – Pack** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/low-poly-trees-and-vegetation-pack-265300) | Trees, foliage and riverbank vegetation | `Assets/Low Poly Trees and Vegetation - Pack/` |
| **WOODLAND – Free Modular Village & Forest Kit** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/fantasy/woodland-free-low-poly-modular-village-forest-kit-424362) | Wooden structures, scenery and village details | `Assets/WoodlandVillageFree/` |
| **Stylized Low Poly Village & Nature** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/stylized-low-poly-village-nature-428444) | Village props, nature and riverside decoration | `Assets/StylizedLowPolyVillageNature/` |
| **Low-Poly Farm Pack** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/props/low-poly-farm-pack-395940) | Crop fields and farming props | `Assets/Aletheia-Low_Poly_Farm_Pack/` |
| **Yughues Free Palm Trees** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/vegetation/trees/yughues-free-palm-trees-13540) | Riverbank palm models and textures | `Assets/Yughues Free Palm Trees/` |
| **Mini Chibi \| Free Demo** | [Unity Asset Store](https://assetstore.unity.com/packages/256316) | Crew character meshes and skeletons used by the Om Touk rower rig | `Assets/Mini Chibi Free Demo/` |

The racing longboat, generated river terrain, stilt houses, rice paddies, banana rows, and festival structures are Om Touk project assets. The festival's Cambodian flag texture is a rasterization of public-domain artwork. [Boat model](Assets/OmTouk/Models/Boat) · [Environment assets](Assets/OmTouk/Environment) · [Flag of Cambodia source and licensing](https://commons.wikimedia.org/wiki/File:Flag_of_Cambodia.svg)

### Collectible coins and HUD

- The in-world collectible uses `SM_Rewards_Coin` from **PolyOne Studio's Free Pack - Rewards**, wrapped in the Om Touk coin prefab for pickup behavior. The store lists the pack under the **Standard Unity Asset Store EULA**. [Asset Store listing](https://assetstore.unity.com/packages/3d/props/free-pack-rewards-430860) · [Om Touk coin prefab](Assets/OmTouk/Prefabs/OmTouk_Coin.prefab)
- The coin icon shown on the HUD is generated by the project's coin setup tool. [HUD coin icon](Assets/OmTouk/UI/OmTouk_CoinIcon.png)
- The standalone app icon is original Om Touk release artwork.

### Audio

| Sound | Source and credit |
|---|---|
| Paddle splash | Adapted from **Paddles rowing on a calm water stream** by **brunoboselli**. The project uses a filtered, faded mono excerpt from the public preview. [Original Freesound recording](https://freesound.org/people/brunoboselli/sounds/249707/) · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Boat water loop, stone impact, and wood and bank impact | Synthesized for Om Touk |
| Countdown tap, race start, race finish, and recovery cue | Synthesized for Om Touk |

[Audio clips](Assets/OmTouk/Audio) · [Audio credit file](Assets/OmTouk/Audio/Credits.txt)

Third-party asset ownership remains with its creators.

## Tutorial references and scripting assistance

| Reference / assistant | Contribution |
|---|---|
| **Unity Documentation** | Unity 6 URP, Input System, Splines, and Physics references |
| **OpenAI ChatGPT / Codex** | Planning, Environment Design, Implementation Assistance and Documentation |
| **Google Antigravity** | Boat Design, Game Interfaces Design and Practice tutorial |

All AI-usage are validated. The team reviewed, integrated, and tested the game.

## Project status

The full racing game, AI opponents, checkpoint/recovery systems, dedicated **Personal Records** screen, and interactive **Practice** mode are implemented.
