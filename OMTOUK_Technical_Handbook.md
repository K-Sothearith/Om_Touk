# OM TOUK — Technical Handbook

**Project:** Om Touk (អ៊ុំទូក)  
**Genre:** Single-player 3D arcade boat racing  
**Engine:** Unity 6000.3.8f1 (Unity 6)  
**Repository:** https://github.com/K-Sothearith/Om_Touk  
**Document status:** Implementation blueprint, not a description of completed systems  
**Approval:** Game concept pending lecturer validation

---

## 1. Purpose and document conventions

This handbook translates the proposed gameplay into a practical architecture and development specification for a three-week, four-person Unity project. It separates:

- **Verified:** Confirmed from the repository's tracked files.
- **Required / planned:** Intended functionality to implement.
- **Recommended:** Engineering choices that can be changed during development.
- **Optional:** Scope-expansion items only after the minimum playable game is stable.

**Planned system should not be marked as complete until it compiles, works in Play Mode and passes its acceptance checks.** Preserve these distinctions as the project evolves.

## 2. Current repository baseline (verified)

| Item | Current state |
|---|---|
| Unity Editor | `6000.3.8f1` in `ProjectSettings/ProjectVersion.txt` |
| Universal Render Pipeline | `com.unity.render-pipelines.universal` `17.3.0` |
| Input System | `com.unity.inputsystem` `1.18.0` |
| Unity Splines | _[To be added]_ |
| Scene | `Assets/Scenes/SampleScene.unity` |
| Third-party assets | Four imported packs from the Unity Asset store |
| Race scene, mechanics, AI and builds | No implementation yet |

The manifest also includes other Unity packages; their presence does not imply those packages are used by this game's design. A package such as AI Navigation does not replace the planned spline-based boat route system.

## 3. Functional targets and non-goals

### Essential deliverables

1. One functional player-controlled boat with stable movement and steering.
2. Three AI-controlled boats sharing the same race rules and collision constraints.
3. Five authored spline routes, with three different routes randomly assigned to bots each race.
4. Randomized bot personality configurations affecting speed and/or stamina behavior.
5. A start countdown, active race state, finish detection, standings and results display.
6. Rhythmic paddling, temporary acceleration boost and stamina depletion/recovery.
7. One river track with two obstacle types, collision feedback and bank recovery.
8. A playable third-person camera, HUD, main/pause/results screens and basic tutorial.
9. Khmer-inspired riverbanks and five visual scenery zones, using assets selectively.
10. Minimal sound feedback and functional restart/replay flow.

### Explicit non-goals for the three-week baseline

Online multiplayer, machine-learning opponents, dynamic global pathfinding, open-world travel, interior exploration, complex deformable water simulation, multiple race tracks and a custom boat editor.

### Potential stretch features

Difficulty modes, additional boat skins, advanced overtaking, mid-race lane changes, environmental animations, richer crowd effects, nighttime variants and extended audio.

## 4. Racing simulation and coordinate conventions

**Recommended:** Use the Unity world plane `X/Z` for horizontal navigation and `Y` for water height. Put the main river water surface at a documented reference height (e.g., `waterY = 0`) and keep boat physics in world units (approximately metres).

Define a consistent forward-axis convention for boat prefabs (recommended: local **+Z** forward), and use that convention in player, bots, cameras and route-following scripts. Use a shared `BoatStats` configuration for speed and acceleration so bots and player are tuned comparably.

**Recommended boat model:** A Rigidbody-based arcade controller. Apply forward acceleration, cap forward speed and control yaw rotation using Rigidbody-safe methods in `FixedUpdate`. Add visually convincing bobbing and banking on a separate model child rather than letting water forces destabilize the whole collision body.

Avoid forcing a spline-following transform each frame if the boat uses Rigidbody physics. Instead, compute a look-ahead steering target along the spline, then let the same motion controller accelerate and turn toward it.

## 5. Proposed gameplay state machine

```text
Boot / MainMenu
      |
      v
Tutorial (optional) --> PreRaceSetup
                         |
                         v
                     Countdown
                         |
                         v
                       Racing <---- Resume
                         |  \        ^
                         |   -> Paused
                         v
                    RaceFinished
                         |
                         +--> Results --> Rematch / MainMenu
```

Suggested top-level `GameState` values: `MainMenu`, `PreRace`, `Countdown`, `Racing`, `Paused`, `Results`. Avoid complicated cross-scene singleton webs; the race flow should have one clearly documented owner.

**Rules:**
- Input that accelerates the boat is disabled until the countdown completes.
- The timer begins when racing starts and stops when the player's finish is registered (and/or when the full race is adjudicated; choose one consistent rule).
- Race results are final and should never be overwritten by later trigger events.
- Pause freezes time-dependent gameplay consistently and audio/UI remain navigable.
- Restart resets bot assignments, boat states, stamina, countdown, timer, progress and any transient effects.

## 6. Player boat controller

**Inputs (proposed):** A/D or Left/Right steering, Space rhythmic paddling, Esc pause. The team should finalize propulsion behavior during the first prototype.

**Recommended:** The boat continuously moves at a minimum race pace when racing, and timed Space presses add propulsion. This matches the proposed controls better than requiring a separate accelerator input.

### Key states and properties

- Forward velocity and target speed (metres/second)
- Steering input, yaw rate and turn responsiveness
- Current stamina, maximum stamina, drain and regeneration rate
- Paddling window phase and combo/feedback state
- Collision slowdown and temporary recovery state
- Current race progress and finished status

**Physics details:** Use `Rigidbody`, appropriate `Collider` shapes and consistent collision layers. Freeze unintended Rigidbody rotations if necessary. Never continuously teleport a dynamic Rigidbody through obstacles. Smooth camera tracking should observe the physics update without adding jitter.

### Acceptance checks

- Boat remains afloat-looking and upright across normal driving and turns.
- Steering changes heading predictably at low and high speeds.
- Player cannot bypass the starting countdown.
- Collisions slow or redirect the boat without clipping, permanent immobilization or unrealistic launching.
- Pressing restart returns the boat to its starting point with a valid speed and camera state.

## 7. Rhythmic paddling, stamina and boost

**Recommended mechanic:** A repeating beat/timing cycle, where pressing Space within accuracy windows applies a paddle impulse. Classify input as `Perfect`, `Good` or `Miss` using timing tolerances.

Example only (to be balanced during playtesting):

| Input grade | Timing relative to target beat | Speed contribution |
|---|---|---|
| Perfect | Within tight tolerance | High |
| Good | Within wider tolerance | Moderate |
| Miss | Outside valid window | Little or none |

Timing should be based on a monotonic race timer or audio-synchronized phase, not on counting frame numbers. Account for key-down edges (not every frame the key stays held). Provide readable HUD feedback and optionally an audio cue.

**Stamina proposal:** Successful propulsion impulses spend stamina; stamina regenerates after a short recovery interval. When empty, cap the ability to boost rather than halting the boat entirely. Make stamina and movement systems independent enough that balance values can be adjusted without rewriting physics code.

Potential configuration data: `beatInterval`, `perfectTolerance`, `goodTolerance`, `perfectImpulse`, `goodImpulse`, `staminaCost`, `regenDelay`, `regenRate`, `maxStamina`, `boostSpeedCap`. These are parameter names, not verified script fields.

**Acceptance checks:** One press triggers one scoring event; no boost before race start or while paused; stamina stays in valid bounds; missed presses do not generate unlimited speed; UI reflects the actual stamina and timing windows.

## 8. Spline-based AI navigation

### Spline concept

A spline is a smooth curve defined by control points. For Om Touk, use **five hand-authored racing curves** over the same river. The player is not bound to a spline; the bots follow assigned spline *targets* and remain subject to boat physics and collisions.

**Setup requirement:** Install `com.unity.splines` using Unity Package Manager; confirm the package version supported by the project and commit updated `Packages/manifest.json` and lockfile. Do not assume it is installed because this design mentions it.

### Route assignment algorithm

At start or restart:

1. Validate that all five spline routes are present, enabled, and usable.
2. Shuffle or sample **three distinct route indices without replacement**.
3. Assign one of these routes to each AI bot.
4. Assign one of the configured bot personalities to each bot (with or without replacement, according to final design; recommend distinct personalities per race).
5. Reset route-distance and progress tracking, and spawn boats at safe, non-overlapping start locations.

If a route is missing or invalid, fail visibly in development builds and avoid producing a silently broken bot. With only three unique valid routes, the system can still run as a documented fallback if supported; fewer than three valid paths is a setup error.

### Following a route

For each bot, estimate its closest spline progress `s`, look ahead to `s + lookAheadDistance`, obtain the spline target position and tangent, calculate desired yaw and steering, and feed that into the boat movement controller. Use stable spline-distance sampling or a documented approximation; spline parameter `t` in `[0,1]` is not generally proportional to travelled metres.

Bots should not snap back to the curve after collision. Apply a temporary recovery steering bias toward a forward look-ahead point, with conservative acceleration until safely back on the route.

### Fairness and path authoring

- Each route must remain within navigable river boundaries with a boat-width clearance margin.
- All five routes share the same start/finish region and direction.
- Compare and playtest physical route lengths; a shorter path should not yield an unavoidable advantage.
- Avoid permanently placing a mandatory collision directly on any bot path.
- Place intentional risk areas only if collision avoidance or recoverability is implemented and balanced.
- Use Gizmos to display route index, tangent/look-ahead target and invalid sections in the Editor.

### Acceptance checks

Every route can be completed; bots do not turn around at sharp bends; no repeated collisions with riverbanks; bots finish after running into reasonable obstacles; different routes are assigned at restart; progress and ranking are not corrupted by route differences.

## 9. AI racing personalities

Separate **navigation** (where the boat should go) from **behavior** (how fast and when to boost). A lightweight finite-state machine or rule-based controller is sufficient. Machine-learning AI is not required.

| Personality | Proposed behavior | Technical tuning |
|---|---|---|
| Aggressive | Frequent acceleration and boosts, quick early pace | High acceleration/boost frequency; more stamina expenditure |
| Balanced | Stable speed and moderate stamina use | Medium acceleration and balanced thresholds |
| Endurance | Saves stamina early and increases pace late | Conservative early boost, strong end-phase reserve |
| Sprinter | Repeated short bursts with recovery intervals | Boost bursts, cooldown and recovery schedule |
| Unpredictable | Variable paddling rhythm and boost decisions | Seeded random intervals within safe limits |

**Design constraint:** Do not give personalities arbitrary, unbeatable base speeds. They should have distinct tactical profiles with similar overall expected finishing performance. Allow tuning independent of route selection so route fairness can be tested separately.

Suggested internal states: `FollowingRoute`, `Boosting`, `Recovering`, `CollisionRecovery`, `Finished` (optional separate `PreRace`). Bots may share player stamina and impulse logic, but AI paddling accuracy can be simulated rather than passing virtual key presses through the human input system.

**Reproducibility:** Log or optionally set an RNG seed in development builds to replay a particular assignment and test a specific bug.

## 10. Race progress, ranking and finish detection

With different route shapes and lengths, **do not compare each bot's spline-local percentage** against the player's or another bot's percentage.

**Recommended:** Define one shared *race reference spline* or set of ordered checkpoints along the river centerline. Project all four boats onto this common path (with safeguards against nearby parallel bends), then calculate the distance advanced toward the finish.

- Update ranking by descending shared progress distance, breaking near-ties with a stable tie rule.
- Add ordered checkpoint gates if the river loops near itself; prevent shortcuts and finish-trigger exploits.
- Use one authoritative finish plane/trigger spanning the navigable river.
- Record results once; optionally wait for all bots to finish or use a documented timeout after the player finishes.
- Display ordinal places 1st–4th, timer and race completion status.

**Acceptance checks:** Overtaking updates place correctly; crashes do not cause teleport-like ranking jumps; all routes rank fairly; leaving/re-entering the finish trigger does not create duplicate results; restarting clears previous records.

## 11. Obstacles, collisions and recovery

Two baseline obstacle types: **floating wooden logs** and **partially submerged rocks**. Avoid hazardous clutter that forces constant collisions on fixed AI paths.

| Interaction | Expected response |
|---|---|
| Boat–log | Slowdown and a small physical or scripted deflection |
| Boat–rock | More noticeable slowdown and redirection |
| Boat–boat | Fair momentum loss; no boat should be an immovable wall |
| Boat–bank | Momentum reduction and gentle redirection back into the river |

Prefer simple, well-fitting colliders; use continuous collision detection selectively for fast bodies. Test at maximum boost velocity, not only base speed. If boats get stuck, first fix colliders/geometry and steering; a fallback unstuck mechanic must not give a competitive shortcut.

**Environmental art is not gameplay collision by default.** Set layer masks and collider requirements intentionally, and do not put hundreds of collision meshes on distant foliage.

## 12. Camera, interface and feedback

**Camera:** A slightly elevated third-person chase camera with damped movement, forward look-ahead and a safe minimum distance. Cinemachine is optional; a custom smooth-follow camera is sufficient for scope.

| Screen/state | Technical responsibilities |
|---|---|
| Main menu | Start game, tutorial, settings and quit |
| Countdown | Display 3–2–1–Go, block premature movement |
| HUD | Place 1/4–4/4, elapsed time, progress, speed, stamina and rhythm grades |
| Pause | Freeze racing and open Resume / Restart / Main Menu |
| Results | Display final placement, time and race-again action |
| Settings | Music and SFX volume controls (with saved preferences if implemented) |

Favor UI events/state updates over every element polling all game systems each frame. Provide effects for perfect strokes, collisions, countdown and finish, but ensure the HUD remains readable with busy scenery.

## 13. Scene and environment construction

### Single-race environment zones

| Zone | Distinctive props |
|---|---|
| Khmer Village | Wooden stilt houses, roofs, fishing docks and huts |
| Riverside Forest | Tropical trees, reeds and riverbank vegetation |
| Agricultural Plains | Rice plots, irrigation channels and sugar palms |
| Tropical Plantation | Banana and other crop fields, farming fences and shelters |
| Festival Finish | Flags, decorations and race-end scenery |

**Recommended implementation:** Start with a stable navigable water corridor and route geometry; add decorative terrain afterward. A spline may also guide a river mesh and object placement tools, but do not couple river generation and AI navigation so tightly that changing visual geometry breaks bot logic.

### Procedural placement guidelines

- Model reusable houses and agricultural props as prefabs with controlled variants.
- Use modular rice clumps, repeated plots and GPU instancing/combining when appropriate; avoid a GameObject per individual stalk.
- Use seeded placement tools for reproducible scenery.
- Leave a safe collision-free buffer near the racing route, the start area and the finish.
- Add distance-based decoration and LOD/culling where justified after profiling.
- Verify imported materials/shaders in URP; fix missing-magenta surfaces before building a whole scene.

### Water presentation

Start with a performant water surface and gentle animated waves/wakes. Use small visual bobbing and pitch/roll on the boat mesh for the appearance of buoyancy; a full physically accurate buoyancy model is outside the initial scope. Ensure the visual water height agrees with boat and bank collision geometry.

## 14. Proposed code architecture

The following is a **suggested responsibility breakdown**, not a claim that these scripts exist:

```text
Assets/
  OmTouk/                         # Create when beginning custom development
    Scenes/
      MainMenu.unity
      Race.unity
    Scripts/
      Core/
        RaceManager.cs            # Countdown, racing, finished, restart
        RaceTimer.cs
      Boats/
        BoatMotor.cs              # Shared physics movement interface
        PlayerBoatInput.cs        # Human control adapter
        PaddlingController.cs
        StaminaController.cs
        BoatCollisionFeedback.cs
      AI/
        AIRouteAssigner.cs
        AISplineFollower.cs
        AIBoatBrain.cs
        AIPersonalityProfile.cs
      Race/
        RaceProgressTracker.cs
        RaceStandings.cs
        FinishLine.cs
      Camera/
        BoatFollowCamera.cs
      UI/
        RaceHUD.cs
        MenuController.cs
        ResultsScreen.cs
      Environment/
        RiverbankPopulator.cs     # Optional editor tooling
    ScriptableObjects/
    Prefabs/
    Materials/
    Audio/
```

**Architecture rule:** Use one shared boat movement implementation for player and bots wherever practical. Controllers should provide desired steering, rowing impulse and boost behavior; they should not each reinvent rigidbody movement. Keep AI behavior, race state and UI separate. Prefer serialized references over hard-coded scene lookups and centralize tunable numbers in configuration objects.

### Proposed system contracts

| Source | Produces | Consumed by |
|---|---|---|
| Player input | Steering and timed paddle actions | Boat motor / paddling controller |
| AI brain | Steering and boost intentions | Shared boat motor / stamina |
| Route assigner | Unique route and personality configuration | AI followers |
| Boat motor | Position, velocity, collision state | Camera, progress, HUD |
| Race manager | State transitions / timing signals | All racers, HUD, audio |
| Progress tracker | Ordered race progress | Standings / finish results |
| Stamina controller | Current stamina and permitted boost | Motor, HUD, AI |

## 15. Development schedule and team integration

The three-week target assumes four contributors and limited availability around other courses.

| Period | Main target | Demonstrable checkpoint |
|---|---|---|
| Week 1 | Baseline player motor, camera, test river, spline route proof, one working bot | Player and bot can travel from start to finish in a plain test scene |
| Week 2 | Three bots, assignments, personalities, core paddling/stamina, ranking, menus, Khmer-themed scenery | Full playable race loop without polish |
| Week 3 | Audio, rowing visuals, balance, optimization, bug fixing, presentation and builds | Stable release candidate and tested gameplay recording |

**Feature freeze:** Do not add major mechanics once the Week 2 playable race loop is complete. Prioritize correctness of movement, bot race completion, results and restart before visual effects.

### Suggested four-person ownership

| Responsibility | Suggested owner |
|---|---|
| Player boat physics, paddling and stamina | Developer A |
| Splines, AI route assignments and personalities | Developer B |
| River environment, Khmer scenery, materials and reusable assets | Developer C |
| Race state, rankings, UI, audio and integration QA | Developer D |

Set up stable interfaces before parallel branches begin. Work in focused feature branches and use pull requests; avoid simultaneous editing of the same Unity scene or prefab. If all four developers need scene changes, prepare additive prefabs/sub-scenes and assign a designated integration owner.

### Definition of done for each feature

1. Compiles without new errors; committed scene/prefab references resolve.
2. Runs in a clean project import and under Unity Play Mode.
3. Handles restart and repeated play (not just the first run).
4. Tested for relevant collisions, pauses and edge cases.
5. Integrated into the current race scene without regressions.
6. Recorded as **implemented** only after actual verification.

## 16. Imported asset inventory (verified)

Four packs exist under the tracked `Assets` folder:

| Pack | Repo folder | Source |
|---|---|---|
| Low Poly Trees and Vegetation – Pack | `Assets/Low Poly Trees and Vegetation - Pack/` | https://assetstore.unity.com/packages/3d/environments/low-poly-trees-and-vegetation-pack-265300 |
| WOODLAND – Free Modular Village & Forest Kit | `Assets/WoodlandVillageFree/` | https://assetstore.unity.com/packages/3d/environments/fantasy/woodland-free-low-poly-modular-village-forest-kit-424362 |
| Stylized Low Poly Village & Nature | `Assets/StylizedLowPolyVillageNature/` | https://assetstore.unity.com/packages/3d/environments/stylized-low-poly-village-nature-428444 |
| Low-Poly Farm Pack | `Assets/Aletheia-Low_Poly_Farm_Pack/` | https://assetstore.unity.com/packages/3d/props/low-poly-farm-pack-395940 |

Assets are third-party; respect their licenses. Use the packs as reusable source material, not as a justification to mix incompatible visual themes. Construct custom Khmer architecture as needed and attribute additions appropriately.

## 17. Testing plan

| Area | Minimum tests |
|---|---|
| Player input | Turns correctly, pause blocks actions, no held-key repeated paddle scoring |
| Physics | Boat stays in bounds, collides safely with rocks/logs/other boats, remains upright |
| Paddling | Timing thresholds correct, only one score per press, stamina clamps |
| Spline AI | All five routes navigable; three distinct assignments; no reverse driving or permanent stalls |
| AI personalities | Distinct profiles produce visible but fair behavior; all can complete race |
| Race progress | Rankings stable through bends/near crossings; no route-local percentage bugs |
| Race state | Countdown, timer, pause, completion, restart and rematch consistent |
| UI | HUD matches simulation; menus work via keyboard/mouse |
| Visuals | URP materials work, scenery has sensible performance and collision boundaries |
| Build | Standalone launch, controls, audio and results verified on each published platform |

**Suggested evidence for the lecturer:** a short screen recording of the test river, one manual player pass, a bot following a spline, the three-bot route assignment, and a screenshot of imported environmental assets. Only include evidence that genuinely exists at the time of the progress review.

## 18. Risks and fallback decisions

| Risk | Mitigation | Scope fallback |
|---|---|---|
| Bot oscillation at sharp curves | Look-ahead steering, speed limits, smoothing and debug gizmos | Simplify tight river bends |
| Spline path collisions | Validate route clearance and obstacle placement | Remove mandatory hazards from bot lanes |
| Inconsistent standings | Shared reference centerline plus checkpoints | Simplify river geometry to prevent ambiguous projections |
| Rigidbody jitter / buoyancy complexity | Separate visuals from collision body; interpolation | Visual bobbing instead of physical buoyancy |
| Khmer-specific asset shortages | Use stylized custom prefabs and adapt general free packs | Focus authenticity on recognizable silhouettes and landmarks |
| Huge crop counts | GPU instancing / combine meshes / culling | Reduce density and use larger field patches |
| Complex rowing animations | Simple synchronized loops | Basic paddle motion or visual beat feedback |
| Scene merge conflicts | Prefab-centric collaboration and one integration owner | Integrator assembles scene from teammates' prefabs |
| Feature creep | Week 2 freeze and essential-first implementation | Defer difficulty and advanced overtaking |

## 19. Configuration and decisions to finalize

These are intentionally **unresolved** and must not be assumed implemented:

- [ ] Lecturer approval of final concept and scope.
- [ ] Movement mode: automatic base propulsion plus rhythm boost (recommended) or manual alternative.
- [ ] Final boat speed, steering, stamina, rhythm windows and boost balance.
- [ ] Unity Splines package installation and route authoring method.
- [ ] Whether personality selection is unique within one race.
- [ ] Race length and map scale (2–4 minutes is a design target, not a measured result).
- [ ] Race-completion rule: show results when player finishes or after all racers finish.
- [ ] Exact obstacle behavior and collision penalties.
- [ ] Final racing boat visual design and source of rowing animations.
- [ ] Release targets, build links, screenshots and gameplay recording.
- [ ] Team assignments, test evidence and verified development milestones.

## 20. Current implementation status

**Verified at document preparation:** the Unity project, sample scene, URP/Input System package records and four imported environmental asset folders are present on the repository's `main` branch. No playable race, scripts or builds are asserted as completed.

**Recommended first implementation milestone:** install Splines, construct a temporary river corridor, build a stable player boat motor and test one bot steering along a safe spline. This is enough to demonstrate authentic development progress before the entire environment is finished.

---

*Maintain this handbook as the game's verified design and implementation evolve. Do not leave proposed class names, thresholds or test results presented as confirmed code.*
