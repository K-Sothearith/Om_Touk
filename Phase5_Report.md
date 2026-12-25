# Om Touk — Phase 5 report

Work is on feature/final-polish, based on the fetched origin/main at b40b9d1. The original main checkout had local edits to the race scene and README, so Phase 5 used a separate worktree. The feature branch is local and awaiting integration approval.

## SCRUM-39 — Shared Khmer-themed UI

[FestivalUi.cs](Assets/OmTouk/UI/FestivalUi.cs) provides shared colors, type sizes, panel and border styling, button states, and a woven diamond heading rule. The gold trim and red primary actions take their cues from festival longboats. Warm ivory text and dark wood panels carry the menu theme. The race uses opaque river-teal surfaces, with gold, mint, and coral for position, timing feedback, and other state changes.

The theme is reusable from uGUI screen builders. It uses the project's existing sliced panel sprites and uGUI font. The coin icon and rhythm marker keep their distinct functions. Nominal contrast is 6.4:1 for ivory on the primary hover color and 6.9:1 for muted ivory on the HUD inset.

## SCRUM-40 — Screens and racing HUD

The left-aligned title card leaves the river and boats visible from the menu camera. The tutorial groups the objective, four controls, and timing tips. Pause and results use centered panels. Results show completion time, best time, attempt, coins, and standings.

Runtime styling covers the existing main menu, instructions from menu and pause, pause, countdown and GO, racing HUD, recovery notice, and results. The HUD shows live timer and best time, distance and progress, position and standings, speed, rhythm and grades, coins, and keyboard or gamepad control indicators. The canvas preserves a 1920 × 1080 reference area across the desktop aspect ratios tested.

[RaceCountdownFinishUI.cs](Assets/OmTouk/Scripts/Core%20Gameplay/RaceCountdownFinishUI.cs) applies the theme to the serialized overlay hierarchy and keeps its existing button bindings. [RaceCountdownFinishUI.FestivalTheme.cs](Assets/OmTouk/Scripts/Core%20Gameplay/RaceCountdownFinishUI.FestivalTheme.cs) handles overlay layout and styles. [RaceCountdownFinishUI.GameplayHud.cs](Assets/OmTouk/Scripts/Core%20Gameplay/RaceCountdownFinishUI.GameplayHud.cs) uses the shared HUD styling. [OmToukRaceSetup.cs](Assets/OmTouk/Scripts/Editor/OmToukRaceSetup.cs) drops old layout-coordinate checks so the existing refresh tool accepts the new layout.

The fetched main branch has one enabled game scene, OmTouk.unity. Its disabled SampleScene contains a camera, light, and volume. Other source scenes include asset demos, examples, and a recovery scene. The game baseline has no boat-selection screen, dynamic boat-switching flow, settings screen, or stamina system. A new Practice scene and local progress storage were outside Phase 5.

## SCRUM-41 — Palm trees

The feature worktree uses the straight and bent single-palm meshes and the shared diffuse and normal textures from the user's import. The straight model provides the tall single-trunk silhouette closest to the requested sugar-palm reference. The two Om Touk prefabs use an opaque trunk material and a two-sided alpha-clipped frond material in URP Lit. Both materials share the original texture atlases and enable instancing. The palm renderers use no shadow casting or probe sampling. The scene uses 55 instances and about 51,700 triangles across the full course. [Yughues Free Palm Trees, Unity Asset Store](https://assetstore.unity.com/packages/3d/vegetation/trees/yughues-free-palm-trees-13540)

| River section | Palms |
| --- | ---: |
| Khmer Village | 12 |
| Forest Riverside | 4 |
| Agricultural Plains | 18 |
| Tropical Plantation | 12 |
| Festival Settlement | 9 |

Trees range from approximately 10.5 to 16.6 m tall. Placement used terrain raycasts, variable spacing and yaw, and clearance from existing scenery. A sampled crown-bounds check recorded 50.4 m as the closest approach to the river centerline. The added hierarchy has no colliders or runtime behaviors. The existing scenery groups, checkpoints, camera, finish line, and 187 obstacle colliders retained their original scene data.

- Scene placements live under **Environment / Festival River Palms** in [OmTouk.unity](Assets/Scenes/OmTouk.unity).
- The [Om Touk palm assets](Assets/OmTouk/Environment/Scenery/Palm%20Trees) contain the Straight River Palm and Bent River Palm prefabs and the Yughues Palm Trunk and Yughues Palm Fronds materials.
- The [Yughues asset subset](Assets/Yughues%20Free%20Palm%20Trees) includes both FBX models, both TGA maps, and Unity import metadata with their original GUIDs.

## Validation

Validated in Unity 6000.3.8f1 with URP 17.3.0 on Apple M5 Pro. The desktop layout probe inspected six screen states at 1920 × 1080, 1280 × 800, 1440 × 1080, and 2560 × 1080. The bounds pass found no off-screen graphics. The captures were reviewed for readability and overlap. The Unity references consulted were the installed uGUI docs for Canvas, Multi-Resolution UI, Canvas Scaler, Basic Layout, Rect Transform, EventSystem, Input Modules, Graphic Raycaster, and the TextMesh Pro overview.

The final Play Mode lap passed all 35 checks and finished in 1:47.66 as displayed by the results panel. The obstacle-aware virtual gamepad crossed CP-1 through CP-4 in order. Keyboard Escape and the Back button worked in the tutorial. The pause flow froze physics and the timer, returned from the tutorial to Pause, and resumed cleanly. Both restart paths and return to the main menu passed. The standings updated while racing, and all three AI boats progressed. Results showed unfinished opponents at the moment the player finished. The follow camera stayed within about 28.2 m of the player's boat. Coin coverage included the 36-coin course total, player-only collection, hiding collected coins, duplicate rejection, and the HUD count. The lap also picked up coins on the course.

At 1280 × 720, paired median Editor renders with a pixel readback measured 2.69 → 3.08 ms with palms at Khmer Village and 2.73 → 3.17 ms at Agricultural Plains. Each comparison used five captures per state after warm-up. These are spot measurements on the authoring host. Target hardware and standalone player performance remain unmeasured.

The stock Phase E4 driver stalled before CP-1, as documented in the Phase 4A baseline. Phase 5 used a temporary obstacle-aware driver and the existing race-check assertions. Unity's batch Editor also emitted a startup exception from its Search indexer, outside the game logic under test. See the [validation record](Docs/Phase5/Validation.txt).

## Screenshots

| Screen or view | Capture |
| --- | --- |
| Main menu | [1920 × 1080](Docs/Phase5/Screenshots/01-main-menu.png) · [2560 × 1080](Docs/Phase5/Screenshots/01-main-menu-2560x1080.png) |
| Tutorial | [1920 × 1080](Docs/Phase5/Screenshots/02-tutorial.png) |
| Racing HUD | [1920 × 1080](Docs/Phase5/Screenshots/03-racing.png) · [1280 × 800](Docs/Phase5/Screenshots/03-racing-1280x800.png) |
| Pause | [1920 × 1080](Docs/Phase5/Screenshots/04-pause.png) |
| Results | [1920 × 1080](Docs/Phase5/Screenshots/05-results.png) · [1440 × 1080](Docs/Phase5/Screenshots/05-results-1440x1080.png) |
| Countdown | [1920 × 1080](Docs/Phase5/Screenshots/06-countdown.png) |
| Riverbank palms | [Khmer Village](Docs/Phase5/Screenshots/07-village-palms.png) · [Agricultural Plains](Docs/Phase5/Screenshots/08-farm-palms.png) |

## Commits

| Issue | Commit |
| --- | --- |
| SCRUM-39 Establish Khmer-themed UI design system | 42f4cd4 |
| SCRUM-40 Redesign game screens and racing HUD | b56520a |
| SCRUM-41 Integrate palm trees into river environment | ecb648d |

## Definition of Done

- [x] Shared UI palette, typography, panel styles, button states, and ornament are reusable.
- [x] Existing user-facing screens, overlays, and racing HUD use the festival style.
- [x] The enabled scene has valid race references, one EventSystem, and one gameplay canvas.
- [x] Timer, standings, progress, speed, rhythm, coins, and control hints are covered.
- [x] The physical race reaches all checkpoints and the festival finish.
- [x] Pause, tutorial return, resume, restart, and return to the menu pass in Play Mode.
- [x] The Yughues assets render with URP materials and the palm instances have no colliders.
- [x] Representative desktop screenshots and the validation record are saved.
- [x] The three requested Jira commits exist on the local feature branch.
- [ ] Branch integration awaits user approval.
