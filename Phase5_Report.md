# Om Touk — Phase 5 report

Work is on feature/final-polish, based on the fetched origin/main at b40b9d1. The original main checkout had local edits to the race scene and README, so Phase 5 used a separate worktree. The feature branch is local and awaiting integration approval.

[Jump to the current Phase 5.1 art direction and captures](#phase-51--khmer-festival-sport).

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

## Phase 5.1 — Khmer Festival Sport

The approved heritage palette carries over into a new visual hierarchy. The three HTML reference files in Docs/UI/Inspo were identical ChatGPT page saves, so the visual review used the two supplied JPEGs and public screenshots for the three missing references. Art of Rally informed restraint, Ghost of Tsushima informed environmental framing and negative space, and Hades informed the use of a small set of thematic marks. The Mario Kart image showed how to keep racing telemetry clear at the edges, and Forza showed how a strong player summary can coexist with the full standings. [Art of Rally title screen](https://www.mobygames.com/game/150686/art-of-rally/screenshots/windows-apps/1095007/) · [Ghost of Tsushima menu reference](https://gamergen.com/actualites/ce-week-end-sur-gamergen-com-laura-bailey-de-the-last-of-us-part-ii-menacee-traduction-bancale-de-ghost-of-tsushima-et-un-gros-framerate-pour-dirt-5-sur-ps5-313714-1) · [Hades interface reference](https://www.shacknews.com/article/126048/hades-ps5-hands-on-impressions-hells-bells-and-whistles)

- **Title and pause.** The title opens onto a sharp view of the river and starting boats. The typography sits on the left over a tapered contrast gradient. Pause shifts the controls to the right so the race remains visible.
- **Shared design.** The original silhouettes use a raised prow, paddle-shaped focus mark, and repeating woven diamonds. Primary actions use heritage red. Secondary actions use quieter wood surfaces that brighten on hover and focus. The already-imported Oswald face draws attention to names and race values, while the uGUI body font carries control text. State tints run for 140 ms, and menu and recovery entrances fade in over 180 ms using unscaled time.
- **Race HUD.** Position and elapsed time lead the hierarchy. A single telemetry surface houses coins and speed. The race-distance readout, full live standings, best time, speed maximum, and control indicators remain available. The bottom-center rhythm instrument is wider and remains connected to the original timing windows and grade feedback.
- **Results and countdown.** The finishing place and completion time lead the results, with best time, attempt, and coins beneath them. A flat ruled table keeps all racers visible. Countdown and recovery use the same tapered shapes and clear type at a smaller scale.
- **Practice.** Per review, the tutorial stays removed. Practice remains in the main and pause menus with empty click events. The results summary stays separate from the standings table so it can be reused if Personal Records gets its own screen.

The first capture pass exposed missing contrast surfaces in the screenshot path. The refinement uses standard uGUI Images with small generated masks, a single coin-and-speed surface, and a quieter standings table with a highlighted player row. The project uses its existing uGUI setup and installed font assets. The scene edits are confined to UI records and the display-font reference. The river, palm instances, and gameplay assets are outside this change.

### Phase 5.1 screenshots

The Phase 5 screenshots above are historical. These five captures show the refined screens at 1920 × 1080.

| Screen | Capture |
| --- | --- |
| Main menu | [View screenshot](Docs/UI/Phase51/Screenshots/01-main-menu.png) |
| Countdown | [View screenshot](Docs/UI/Phase51/Screenshots/02-countdown.png) |
| Active race | [View screenshot](Docs/UI/Phase51/Screenshots/03-racing.png) |
| Pause | [View screenshot](Docs/UI/Phase51/Screenshots/04-pause.png) |
| Results | [View screenshot](Docs/UI/Phase51/Screenshots/05-results.png) |

### Phase 5.1 validation

Unity 6000.3.8f1 compiled the game. The independent capture and regression laps each passed 36 Play Mode checks with the obstacle-aware virtual gamepad. The capture lap crossed all four downstream checkpoints, finished in 1:47.66, and kept the follow camera within 28.1 m of the boat. It verified countdown, live race values, opponent movement, coin collection, results, pause and resume, restart, and return to menu. A separate menu check confirmed pointer tint and focus-paddle movement. Practice remained unwired from both menus.

All five screen states passed the bounds check at 1920 × 1080, 1280 × 800, 1440 × 1080, and 2560 × 1080. The final captures were reviewed together for placement, readable values, button states, and consistency. [Phase 5.1 validation results](Docs/UI/Phase51/Validation.txt)
