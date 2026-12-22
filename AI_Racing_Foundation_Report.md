# Om Touk AI Racing Foundation

## A. Executive summary

The playable scene now has five saved, full-course AI splines and a reusable AI boat prefab. The existing RaceManager starts three opponents, assigns distinct random routes for each attempt, and reuses the same boats on restart. AI driving uses the player boat's Rigidbody movement and the existing finish trigger.

## B. Initial project inspection

- The workspace was on `main`. The default working-tree check hit a read-only Git LFS temporary directory. A read-only status check with the LFS filter disabled listed hydrated binary assets and showed no pre-existing source or scene changes in the phase's files.
- `Assets/Scenes/OmTouk.unity` is the enabled build scene. It had one player hull, a following camera, the course environment, the river centerline, start and finish markers, and the countdown, telemetry, pause and finish UI. The sample scene is disabled in build settings.
- The player boat uses a composite of three box colliders with planar Rigidbody constraints and a shared hull physics material. The race scene scales it 3×, giving a center collider about 1.98 m wide and a total collision hull about 8.25 m long. The merged player controller handles rhythmic paddle timing, boost, steering and waterline stability.
- The river centerline supplied player distance and progress. The scene had no AI route pool, AI boat, opponent controller, checkpoint progression or shared finishing order. The finish gate and results were player-specific.
- The Phase E3 environment report documents the course and obstacle placement. The Phase E4 integration report documents the restored gameplay, camera and HUD links, and confirms that stamina and typed obstacle penalties had already been removed from the active controller.

## C. Implementation details

### SCRUM-18 — Five racing routes

The **AI Racing Routes** scene object contains five independent Unity SplineContainers. They run from approximately Z=10 to Z=3809, across the existing finish gate at Z=3803. Their start positions are spread across the river at X=-14, -8, 5, 10 and 15 m, with the player at X=0. The routes use smooth knots derived from the river course with lateral adjustments around rocks and logs. The final gate approaches remain laterally separated. Routes 1–5 measure 4,101.9 m, 4,098.9 m, 4,098.6 m, 4,098.7 m and 4,107.0 m respectively. Adjacent routes can converge briefly where logs or rocks narrow the clear corridor.

### SCRUM-19 — Spline following and recovery

`AiBoatController` follows a configurable spline, drives through the same movement code as the player boat, and uses look-ahead steering and turn-dependent speed. Forward probes and a progress watchdog provide local recovery around static obstacles, boats and route deviations. The same baseline tuning applies to all three opponents.

### SCRUM-20 — Opponents and route assignment

`RaceManager` instantiates the AI prefab three times at the selected route starts and assigns stable opponent IDs 1–3. It reuses the instances on subsequent attempts. The manager’s existing player reference identifies the fourth racer. The variant inherits the shared hull and Rigidbody, and the AI component switches its movement controller to AI commands. The player's camera and HUD resolve the player even when opponents are present.

## D. Technical explanation

- The AI samples each assigned spline at about 3 m spacing. Each physics step projects the hull position onto segments near its previous station. The controller aims ahead of that station, which lets the boat steer back toward its original route after a lateral deviation and limits jumps to a distant course segment.
- The controller slows for heading error and bends. The shared controller applies acceleration, braking, yaw rate limits and lateral grip to the Rigidbody. Its normal race command is forward. A stalled boat may use a brief reverse command if the front is blocked and the rear has clearance.
- A waterline sphere cast checks the requested heading. AI boats yield when another hull blocks the route ahead. The progress watchdog can choose a temporary detour, and collision contacts give a stalled hull a direction to separate. A brief, speed-limited planar force helps the hull clear a contact before it resumes route tracking.
- RaceManager validates the five references and performs the first three draws of a Fisher–Yates shuffle at every start and restart. A draw swaps its selection out of the remaining pool. The same route combination can occur on successive attempts.
- AI drive commands are enabled during `Racing`. The shared pause freezes simulation, and the existing finish gate records each opponent's finish once. When the player finishes, RaceManager enters `Finished` and all remaining AI drive targets drop to zero. Opponent finish callbacks are available through `RaceManager.OnOpponentFinished`, with `RacerId`, `HasFinished` and `FinishTime` on the controller.
- The prefab exposes cruise speed (17.4 before the shared hull scale multiplier, about 28.7 m/s in the race scene), minimum look-ahead (14 m), stall timeout (2 s), sphere radius (1.2 m) and probe distance (17 m). The AI variant has a world speed cap of about 38 m/s, with braking and drag tuned for its cruise speed. The scene player cruises at about 25 m/s before rhythmic boosts. The current assigned route appears on the runtime component. RaceManager exposes the prefab and the five route references.

## E. Modified assets

| Asset | Change |
| --- | --- |
| `Assets/Scenes/OmTouk.unity` | Added five route GameObjects and linked them and the opponent prefab on the existing manager. |
| `Assets/OmTouk/Prefabs/OmTouk_AiBoat.prefab` and meta | Added a 3× prefab variant with the AI controller. |
| `AiBoatController.cs` and meta | Added spline navigation, local avoidance, recovery and per-racer finish data. |
| `RaceManager.cs`, `FinishLine.cs` | Added roster configuration, start/reset assignment and opponent finish handling. |
| `Player_controller.cs`, `BoatFollowCamera.cs`, `RaceCountdownFinishUI.cs` | Shared Rigidbody movement and filtered player-only lookup for camera and HUD. |
| `Assets/OmTouk/Scripts/Editor/PhaseE4Validator.cs` | Updated the validation driver to use RaceManager's player reference with four boats in the scene. |

## F. Testing results

Validation ran in Unity 6000.3.8f1 batch mode with real scene colliders and FixedUpdate. Play Mode scenarios advanced the simulation with the Editor clock scaled. The player was held near the launch after the concurrency check so that all opponents could reach the gate without triggering a global finish. One Editor process faulted in Mono during shutdown after logging all final-pace Play Mode assertions and zero gameplay errors.

| Verification | Test and expected result | Actual result | Status |
| --- | --- | --- | --- |
| Automated Editor geometry | Test a hull-sized box at about 1 m intervals facing downstream along all five splines. Clear terrain and static colliders from start to beyond the gate. | A 2.9 × 1.1 × 9.0 m test box returned zero blocked samples on all five final splines. | Pass |
| Serialized scene inspection | Confirm five distinct route links, the prefab reference and preservation of existing scene records. | All links resolve. 3,421 original records are byte-identical. The existing manager and scene root list gained the AI references. Unity reopened the scene successfully for Play Mode. | Pass |
| Automated Play Mode | Four safe spawn positions, zero AI drive during countdown, all four boats move at GO, camera remains on the player and pause freezes AI. | Three AI IDs and one player were present. Collider penetration checks were clear at spawn. All countdown, GO, camera and pause checks passed. | Pass |
| Automated Play Mode | All five routes reach the gate in simultaneous three-opponent races, each callback fires once, and AI finish leaves the player racing. | One run of two races recorded six finishes across all five routes. At the final pace all opponents finished in 144.5–155.3 simulated seconds. The shared finish stopped remaining AI drive, and the run recorded zero runtime errors. | Pass |
| Automated Play Mode | Repeated restarts reuse all three opponent GameObjects, clear their finish state and redraw three different routes within each race. | Twelve repeated restarts in an earlier all-route run and two restarts in the final-pace run preserved the roster and state reset. The runs observed different route combinations. | Pass |
| Automated Play Mode | Give a moving AI a lateral impulse from a clear gap, record contact with a second AI and observe route recovery. | The contact callbacks recorded both hulls touching. They separated, returned to their lanes and finished the full course. | Pass |
| Automated Play Mode | Drive an isolated AI into an existing riverbank and rock and observe physical recovery. | The Rigidbody constraint held the waterline. The boat registered contact in both runs, moved downstream and reached 23.5 m/s after the bank and 28.6 m/s after the rock. | Pass |
| Automated Play Mode stress case | Force two hull centers to within 0.4 m of each other and look for separation under planar constraints. | The overlapping compound hulls remained interlocked in this artificial starting state. | Fail |
| Existing Phase E4 Play Mode validator | Play the player through the full course using simulated input. Verify paddling, camera, timer, progress, the finish panel, pause, restart and environmental collision behavior. | The final-pace scene passed the suite. It recorded a player finish, rhythmic strokes, correct HUD and finish results, rock/log/mangrove and bank contact checks, both restart paths and zero runtime errors. | Pass |
| Final workspace compile | Compile after removing the temporary validation scripts. | Unity 6000.3.8f1 batch process exited with code 0. | Pass |
| Source inspection | Preserve the player-specific input, paddling loop, camera behavior and pre-existing environment and UI configuration. | Player input and paddle formulas were preserved. Camera and HUD fallback now skip AI drivers. The player prefab, environment assets, package versions and HUD assets match the initial state. | Pass |
| Manual gameplay | Check the visual experience, keyboard and pointer interactions, and varied collision angles in a human-driven race. | Headless validation covered the runtime scenarios above. Hands-on visual and keyboard review is pending. | Not Tested |

## G. Remaining issues

- Standings, checkpoint enforcement and a shared results board need the corresponding teammate systems. Use racer identity and the finish event for integration, and measure course progression against a common course reference.
- The current player finish still ends the race globally, so a slower opponent can stop before it reaches the gate in a race the player finishes first.
- The recovery controller handles local avoidance. A forced deep penetration between two compound hulls can still interlock them under planar constraints. A channel fully blocked by moving obstacles can also stop local recovery.
- The active player controller has no stamina system to regression-test. Phase E4 identifies that removal as part of the earlier gameplay merge.

## H. Jira completion assessment

| Issue | Status | Satisfied criteria and evidence | Outstanding work |
| --- | --- | --- | --- |
| SCRUM-18 | Complete | Five distinct, editable splines are serialized in the race scene. All pass the automated hull clearance pass and every route has been driven to the existing finish gate. | Revalidate the routes after future course or obstacle changes. |
| SCRUM-19 | Partial | The shared Rigidbody controller drove all five routes in Play Mode. AI slowed through turns, yielded to traffic and recovered from recorded boat, bank and rock impacts. | The forced deep-overlap case can still stall. Manual coverage across more collision angles is pending. |
| SCRUM-20 | Complete | Unity Play Mode verified one player, three stable AI instances, contact-free spawns, unique randomized route assignments, countdown and pause behavior, individual stops and twelve restarts. The existing player camera remained attached. | Connect AI identities and finish data to the teammate standings and results systems when available. |

## I. Manual testing instructions

1. Open `Assets/Scenes/OmTouk.unity` in Unity 6000.3.8f1. In the Hierarchy, expand **AI Racing Routes** and select each child to view its spline and knots in the Scene view. Confirm that the RaceManager Inspector lists all five routes.
2. Enter Play Mode and wait for the countdown. Expand **RaceManager** and inspect each **AI Opponent**. Check that there are three distinct assigned routes and that the player remains the camera target. Use **A/D** or the arrow keys to steer and **Space** for rhythmic strokes.
3. Follow an opponent through the bends and around the rocks and logs. Nudge an opponent with the player boat and watch for separation, turning back onto the route and continued progress. Observe the Scene view near the finish to check that a crossing opponent stops driving.
4. Pause with **Esc**, resume with the pause controls, and restart with **R** or the existing Restart button. Repeat several times. Check that there are still four boats, the grid and countdown reset, and each group of three route assignments is unique within its attempt.
