# Om Touk (អុំទូក)

Om Touk is a single-player 3D boat-racing game made for the CADT Game Development final project. It draws on Cambodia’s Bon Om Touk Water Festival. Race a Khmer longboat against three AI crews through a village, riverside forest, fields, plantation and festival finish.

## Play

- **Play** starts the full race. After the countdown, steer around logs, rocks, riverbanks and other boats. Follow the checkpoints, collect coins and cross the finish line to see your placing and time.
- **Practice** opens a shorter solo course with guidance for steering, rhythmic strokes, paddle boost and avoiding an obstacle. Practice is excluded from official results.
- **Personal Records** shows your best and last official times, last placing, completed races, total collected coins and recent runs. Records are stored locally.
- The race HUD shows live standings, elapsed time, speed, course progress, coins and the paddle rhythm. Time strokes near the center of the rhythm indicator to build boost. Boost fades while you coast.

| Action | Keyboard | Gamepad |
|---|---|---|
| Steer | **A / D** or **← / →** | Left stick |
| Paddle | **Space** | South face button |
| Pause or resume | **Esc** | Start / Menu |
| Restart | **R**. On results, **Enter** activates the selected button | Use the restart button on pause or results |

## Installation

The standalone archives include a macOS application and a Windows x86-64 player. Extract the archive for your platform. On macOS, open `Om Touk.app`. On Windows, open `Om Touk.exe` with its data directory and DLLs in the same folder.

To open the source project, install Git LFS and Unity **6000.3.8f1**, then clone the repository and open it through Unity Hub. Let the editor import assets and packages. The project uses URP **17.3.0** and the Unity Input System **1.18.0**.

```bash
git lfs install
git clone https://github.com/K-Sothearith/Om_Touk.git
cd Om_Touk
git lfs pull
```

Open `Assets/Scenes/MainMenu.unity` and enter Play Mode. Play opens `Racing.unity` and Practice opens `PracticeTutorial.unity`.

## Team members and contributions

| Member | Role | Responsibilities |
|---|---|---|
| Kong Sothearith | Environment & Level Designer | Transforming the existing river prototype into an immersive Cambodian environment  |
| Kov Cheaching | Core Gameplay Developer | Player controls, boat physics, camera, paddling mechanics and technical integration |
| Sakal Munyreach | AI & Race Systems Developer | AI opponents, spline navigation, race progression, ranking and race rules |
| Sereywath Rathanak | Assets, Animation & UI Developer | Boat models, crew animation, game interfaces, audio and visual feedback |

## Asset credits

### Environment and boats

The race scene uses selected meshes from these Unity Asset Store packs through Om Touk scenery prefabs.

| Asset pack | Source | Use in Om Touk | Imported folder |
|---|---|---|---|
| **Low Poly Trees and Vegetation – Pack** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/low-poly-trees-and-vegetation-pack-265300) | Trees, foliage and riverbank vegetation | `Assets/Low Poly Trees and Vegetation - Pack/` |
| **WOODLAND – Free Modular Village & Forest Kit** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/fantasy/woodland-free-low-poly-modular-village-forest-kit-424362) | Wooden structures, scenery and village details | `Assets/WoodlandVillageFree/` |
| **Stylized Low Poly Village & Nature** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/stylized-low-poly-village-nature-428444) | Village props, nature and river-side decoration | `Assets/StylizedLowPolyVillageNature/` |
| **Low-Poly Farm Pack** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/props/low-poly-farm-pack-395940) | Crop fields and farming props | `Assets/Aletheia-Low_Poly_Farm_Pack/` |
| **Yughues Free Palm Trees** | [Unity Asset Store](https://assetstore.unity.com/packages/3d/vegetation/trees/yughues-free-palm-trees-13540) | Riverbank palm models and textures | `Assets/Yughues Free Palm Trees/` |
| **Mini Chibi \| Free Demo** | [Unity Asset Store](https://assetstore.unity.com/packages/256316) | Crew character meshes and skeletons used by the Om Touk rower rig | `Assets/Mini Chibi Free Demo/` |

The racing longboat, generated river terrain, stilt houses, rice paddies, banana rows, and festival structures are Om Touk project assets. The festival’s Cambodian flag texture is a rasterization of public-domain artwork. [Boat model](Assets/OmTouk/Models/Boat) · [Environment assets](Assets/OmTouk/Environment) · [Flag of Cambodia source and licensing](https://commons.wikimedia.org/wiki/File:Flag_of_Cambodia.svg)

### Collectible coins and HUD

- The in-world collectible uses `SM_Rewards_Coin` from **PolyOne Studio’s Free Pack - Rewards**, wrapped in the Om Touk coin prefab for pickup behavior. The store lists the pack under the **Standard Unity Asset Store EULA**. [Asset Store listing](https://assetstore.unity.com/packages/3d/props/free-pack-rewards-430860) · [Om Touk coin prefab](Assets/OmTouk/Prefabs/OmTouk_Coin.prefab)
- The coin icon shown on the HUD is generated by the project's coin setup tool. [HUD coin icon](Assets/OmTouk/UI/OmTouk_CoinIcon.png)

### Audio

| Sound | Source and credit |
|---|---|
| Paddle splash | Adapted from **Paddles rowing on a calm water stream** by **brunoboselli**. The project uses a filtered, faded mono excerpt from the public preview. [Original Freesound recording](https://freesound.org/people/brunoboselli/sounds/249707/) · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Boat water loop, stone impact, and wood and bank impact | Synthesized for Om Touk. |
| Countdown tap, race start, race finish, and recovery cue | Synthesized for Om Touk. |

[Audio clips](Assets/OmTouk/Audio) · [Audio credit file](Assets/OmTouk/Audio/Credits.txt)

The standalone app icon is original Om Touk release artwork.

Third-party assets remain the intellectual property of their respective creators.

## Development references

The team used Unity documentation and OpenAI ChatGPT / Codex for planning, implementation assistance and documentation.
