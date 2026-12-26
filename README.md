# OM TOUK (អុំទូក)

*A Khmer-inspired 3D boat-racing game set along the rivers and countryside of Cambodia.*

Om Touk is a planned single-player arcade racing game created as a Game Development final project at CADT. Inspired by Cambodia's traditional boat races during **Bon Om Touk (Water Festival)**, the game brings traditional longboats, rural landscapes and competitive racing into a stylized 3D setting.

> **Development status:** Early development. The Unity project and four environmental asset packs have been added to the repository. The gameplay features described below are **planned**, not yet verified as implemented. The concept is pending lecturer approval.

## Objective and rules (planned)

Race a traditional Khmer longboat against **three computer-controlled opponents (Bots)** and cross the finish line in first place.

- Four boats compete in each race: the player's boat and three AI-controlled boats.
- Use **rhythmic paddling** to gain speed, while managing stamina for temporary boosts.
- Steer around river obstacles and avoid collisions with other boats or riverbanks, which may reduce momentum.
- Watch your race position and progress as you approach the festival finish line.
- Each AI boat will receive one of **five predefined racing paths** and a racing personality, producing different matchups between races.
- Finish the race to see your placing and completion time; race again to improve your performance.

## Racing environment (planned)

One continuous river track is envisioned, divided into five recognizable scenery zones. The visual direction is **stylized low-poly Khmer countryside**, with no a literal reconstruction of a specific Cambodian location.

| Zone | Environment |
|---|---|
| 1 — Khmer Village | Traditional wooden stilt houses, thatched huts and river docks |
| 2 — Riverside Forest | Tropical vegetation, bamboo, trees and winding riverbanks |
| 3 — Agricultural Plains | Rice paddies, sugar palms, irrigation channels and rural farms |
| 4 — Tropical Plantation | Banana trees, crops, fences and small shelters |
| 5 — Festival Finish | Cambodian-inspired banners, decorations and a celebratory race finish |

## Main game features (planned)

| Feature | What players can expect |
|---|---|
| Third-person boat racing | Navigate the river while seeing the racing boat and nearby rivals |
| Rhythmic paddling | Time strokes to gain extra acceleration |
| Stamina and boosts | Balance bursts of speed with recovery |
| Three racing opponents | Race against computer-controlled boats with distinct behavior |
| Randomized racing paths | Opponents are assigned different predefined routes each race |
| River obstacles | Avoid logs and rocks that interrupt your momentum |
| Race ranking | Follow your position, progress and finishing time |
| Khmer-inspired atmosphere | Traditional longboats, countryside scenery and festival elements |

## Controls (proposed)

| Input | Action |
|---|---|
| **A / D** or **Left / Right** | Steer left / right |
| **Space** | Paddle in rhythm / contribute to boosting |
| **Esc** | Pause or resume |
| On-screen buttons | Navigate menus and restart a race |

*Boat propulsion behavior and final key bindings will be confirmed during implementation.*

## Interface (planned)

| Screen | Planned content |
|---|---|
| Main Menu | Play, How to Play, Settings, Exit |
| Tutorial | Brief racing objectives and controls |
| Gameplay HUD | Position, time, progress, stamina, speed and paddling indicator |
| Pause Menu | Resume, Restart, Main Menu |
| Results | Final placing, race time, rematch and main menu |
| Settings | Basic audio controls |

## Development environment

The repository currently contains a Unity project with the following verified configuration:

| Component | Version / detail |
|---|---|
| Unity Editor | **6000.3.8f1 (Unity 6)** |
| Render pipeline | **Universal Render Pipeline 17.3.0** |
| Input package | **Unity Input System 1.18.0** |
| Language | C# (planned gameplay implementation) |
| Unity Splines | **In Planning** |
| Target platform | Laptops for both Window and Mac |

Refer to `Packages/manifest.json` and `Packages/packages-lock.json` for package records.

## GitHub repository

**[Om Touk — GitHub repository](https://github.com/K-Sothearith/Om_Touk)**

Clone the repository:

```bash
git clone https://github.com/K-Sothearith/Om_Touk.git
cd Om_Touk
```

## Setup in Unity

1. Install **Unity Hub** and Unity Editor **6000.3.8f1**.
2. Clone or download this repository.
3. In Unity Hub, use **Add project from disk** and select the folder containing `Assets`, `Packages` and `ProjectSettings`.
4. Open the project and let Unity import the assets and packages.
5. Open **`Assets/Scenes/SampleScene.unity`** to inspect the initial scene.

> The repository's current sample scene is not a playable Om Touk racing level. Gameplay setup instructions will be added once the first playable scene is implemented.

## Playable builds

**macOS:** _[Currently Unavailable]_  
**Windows:** _[Currently Unavailable]_

Installation and launch instructions: _[To be added after builds are validated]_

## Gameplay screenshots and video

Screenshots: _[To be added]_  
Gameplay video: _[To be added]_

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

Third-party assets remain the intellectual property of their respective creators.

## Tutorials, references and development assistance

| Source / tool | Contribution |
|---|---|
| Unity documentation | _[To be added]_ |
| OpenAI ChatGPT / Codex | Game planning and documentation drafting; [More: To be added] |

The team will review and test the work from any AI's works.

## Project status

- **Current:** Unity project initialized; four environmental asset packs imported into the repository.
- **Next:** Confirm concept approval, establish the initial race prototype, implement player boat movement and spline route foundations.
- **Not yet confirmed:** Functional boat racing, AI opponents, paddling, environment layout, UI, audio, tested builds or release video.

See [OMTOUK_Technical_Handbook.md](OMTOUK_Technical_Handbook.md) for the proposed technical architecture and implementation plan.
