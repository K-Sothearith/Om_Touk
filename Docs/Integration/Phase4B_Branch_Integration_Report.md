# Phase 4B — Branch integration

## Starting point

The working tree was clean on `feature/environment` at `62255e6`. A fetch from `origin` advanced the core gameplay and race-systems refs and found the new main-menu branch. Local and remote `merge-test` were both at `6ace4d7`. The local backup branch `backup/merge-test-pre-phase4b` points to that exact commit.

The first-round core gameplay, race-screen and race-systems heads were already ancestors of `6ace4d7`. The E4 integration on that branch had already wired the original countdown, finish, race lifecycle and HUD into the race scene. The fetched branches carried the outstanding work below.

| Teammate | Contribution branch and tip | Outstanding work |
| --- | --- | --- |
| Sothearith | `feature/environment` at `62255e6` | Expanded course, four-racer setup, AI profiles, checkpoint recovery, feedback, Phase 4A terrain and the manual scenery follow-up. |
| Cheaching | `origin/feature/core-gameplay` at `53c769e` | Coin reward prefab and art, river placements, pickup counter and reset handling. |
| Rathanak | `origin/feature/MainMenu-UI` at `e490579` | Rathanak's main menu and How to Play flow from `379b859`, plus Cheaching's menu, overlay and camera polish in `e490579`. The earlier `feature/race-screen` was already in the baseline. |
| Munyreach | `origin/feature/race-systems` at `ac6ae10` | Live standings and racer ordering from the checkpoint roster. |

## Merge order and conflict resolution

1. **Sothearith — `5aa98d6`.** Applied first so the latest scene, course and AI implementation could serve as the base for UI and coin integration. Git merged without conflict. The race scene and all generated meshes matched `62255e6` byte-for-byte at this stage. Unity loaded 701 terrain renderers in the expansion group, five sections, one gameplay camera, and 27 course knots. The first full lap confirmed ordered checkpoints, rhythm input, countdown, pause, race finish and replay without exceptions.
2. **Cheaching — `caa3969`.** Resolved conflicts in `OmTouk.unity` and `RaceCountdownFinishUI.cs`. Retained the accepted world and HUD records and transferred the coin counter, manager, scene links, and prefab instances. Cheaching's branch placed the last reward at roughly world Z 3,664 m on the earlier course. Adapted the 36 coin transforms with his original spline placement routine against the current race start and finish. Coin links use player-aware lookup with AI active. Unity compiled and ran a complete 134.93 s race. The player collected 12 of 36 coins, replay reset the counter, and all three AI racers finished.
3. **Rathanak — `0f19cdd`.** Combined the menu and coin code in the shared controller and Editor setup. Transferred the authored main menu, tutorial, pause and finish overlays, and their embedded art and button bindings. Kept the live timer, progress, rhythm and input-hint hierarchy. The separate recovery scene remains in the repository and is excluded from the build. Unity passed the real Play button, tutorial Back navigation, pause tutorial, resume, replay, and return to the main menu while preserving 12 coin pickups and the counter.
4. **Munyreach — `615b975`.** Resolved the shared HUD conflict by keeping both coin and standings update paths. Used Munyreach's panel builder to save four rows on the existing Canvas. Placed the incoming standings panel below the coin counter because both branches had authored a panel in the same top-left space. Retained the existing VS Code solution setting, which the active editor restored automatically.

## Contribution verification

| Contributor | Status | Evidence |
| --- | --- | --- |
| Sothearith | Verified | Full laps, exact world asset and placement comparisons, three active personality profiles, feedback playback, collision and recovery probes. |
| Cheaching | Verified | Unity loaded 36 coins, collected 12 through real trigger overlaps during the full lap, and reset to zero on replay. |
| Rathanak | Verified | Unity booted to the menu and exercised Play, How to Play, Back, pause, resume, replay and return to menu. The coin HUD hid with the other gameplay panels. |
| Munyreach | Verified | Four live rows matched an independent ordering of the roster. Standings showed during play and pause and hid on finish. Checkpoints and finish progression passed with all four racers. |

## Phase 4A preservation

The final race scene preserves 8,041 serialized records in the original world subtrees from `62255e6`. This comparison includes all five sections and the manual prefab transforms. The Environment parent gained the coin root. The expansion and original river and terrain mesh assets match `feature/environment` byte-for-byte. The course still has 27 spline knots. No environment generator ran.

The 180 saved records under the original telemetry and key-hint roots match the environment branch byte-for-byte. The existing Canvas houses the new panels. The main race remains the sole enabled scene in Build Settings. Package versions were preserved. Cheaching's Time Manager change is Unity's serialized timestep format at approximately the same 20 ms fixed step.

Unity found 701 valid terrain meshes in the expansion group, five environmental sections, a single gameplay camera, and zero missing scripts or added expansion colliders. Nineteen frames from the live gameplay camera covered all five sections. No exposed world edge was visible in those captures.

## Final playtest and remaining items

Unity 6000.3.8f1 compiled the merged project and completed four obstacle-aware virtual-gamepad laps, one after each branch. The final lap finished in **135.71 simulated seconds**, with CP-1 through CP-4 crossed in order, 49 scored paddle strokes, 12 of 36 coins collected, and zero player recoveries during normal driving. Technical, Aggressive and Balanced AI racers all finished. The timer, progress, coin counter, and finish panel tracked the race. Replay restored Countdown, reset coins, and made the next attempt available.

The final run additionally checked main-menu boot, Play, tutorial navigation from menu and pause, pause and resume, and return to menu. A deliberate second-attempt probe contacted the saved river rock, floating log and mangrove with impact effects active. Holding input while the boat was pinned exercised recovery, which retained the authorized checkpoint and played the recovery cue. Unity also observed countdown and finish cues, the moving water loop, and emitted splash particles. The final run reported zero gameplay errors or exceptions.

- **Phase 4C.** The merged branch implements live standings. The finish panel still shows player result and time information. A final all-racer placing presentation and any additional Sprint 22 acceptance items remain pending.
- **Additional coverage.** Automated Play Mode tested gamepad driving and button callbacks. Manual keyboard/controller feel, actual speaker output, Quit in a standalone build, and target-hardware performance remain unverified.
- **Known validation limitation.** The previous Phase E4 centerline driver could stall at high speed in both Phase 4A variants. Phase 4B used obstacle-aware input for end-to-end runs.

## Final Git status

All four contribution tips are ancestors of `merge-test` through their individual merge commits. The backup still points to `6ace4d7`. The completed local branch includes the report commit and is 17 commits ahead of `origin/merge-test`, with a clean working tree. Integration stayed on `merge-test`.
