# Phase E4 — Integration recovery

SCRUM-17 · `merge-test` · Unity 6000.3.8f1

## Root cause and recovery

The merge commits for `feature/race-systems` and `feature/race-screen` retained the E3 version of `Assets/Scenes/OmTouk.unity`. At the start of recovery, the saved scene was byte-identical to `dee73c2` (E3). The follow-up integration commit `745f551` consolidated the scripts and enabled the scene in Build Settings, but did not save the race objects into it. The editor’s UI refresh callback only updates an existing race UI component. The baseline validator compiled successfully and opened the scene, then confirmed the race manager, finish trigger, UI, and EventSystem were all absent.

Running `OmToukRaceSetup.SetupInSceneBatch` saved one `RaceManager`, one `OmTouk_RaceUI` and its canvas, one EventSystem with the Input System module and actions, and one finish trigger at **(43, 0, 3803)** under Course Markers. The saved manager references the boat, follow camera, river, finish trigger, and HUD. The HUD and finish trigger reference that same manager and boat. The setup also connected the pause, resume, and replay controls and disabled the boat’s debug HUD on the scene instance.

The pre-existing scene records for the spline, E3 scenery, terrain, obstacles, camera, and E2.5 tuning were preserved. The original scene records that changed were the scene root list, Course Markers’ child list, and the boat’s debug HUD override. No generated terrain or water assets changed.

## Existing branch contributions

| Contribution | How it runs in the integrated scene |
| --- | --- |
| Munyreach’s race systems, `b9adbc1`, merged in `93233b4` | The unified manager exercises the race lifecycle, running timer, pause and resume, reset, and state and timer events through a single authority. Spline progress projects the boat onto the expanded river using the start marker and finish trigger as the course bounds. The earlier separate manager and timer UI were consolidated in `745f551`. |
| Rathanak’s race screen, `6c325f6`, merged in `0a87122` | The integrated countdown and finish presentation, results and replay button, finish trigger, and setup utility run through the unified HUD and manager. The existing telemetry and pause panels are saved into the same canvas. |
| Cheaching’s core gameplay, `a3c7b33`, merged in `7034fff` | The scene keeps the merged boat and camera components. The race manager locks and releases the existing controls through the lifecycle and consumes the boat’s pause input. |
| Sothearith’s environment, `dee73c2`, merged in `a76adbc` | The expanded spline, five scenery groups, obstacle placements, spawn, accepted finish marker and 3× scene boat form the active race course. |

## Files and verification method

- `Assets/Scenes/OmTouk.unity` saves all race objects, GUI hierarchy, and serialized references.
- `Assets/OmTouk/Scripts/Editor/PhaseE4Validator.cs` checks the saved references before entering Play Mode. It exercises gamepad pause input, the saved resume and restart buttons, the live timer, progress and speed HUD, and a single finish event. Its focused obstacle checks record physical contacts and steer out of them using gamepad inputs. The first restored run finished the race but exposed a weak rock probe, which drove into the obstacle without attempting to steer away.
- The baseline and final runs used the existing Unity 6000.3.8f1 validator entry point `OmTouk.GameplayEditor.PhaseE4Validator.RunBatch`. Batch mode exercised the scene and UI component states with simulated inputs.

## Scope and remaining checks

This recovery verifies the integrated HUD and race lifecycle with the merged gameplay controller. Core gameplay commit `a3c7b33` had already removed stamina and typed obstacle penalty handling, so those older E2.5 mechanics were outside the available runtime path. The tests exercise physical obstacle impacts with the current controller. Manual keyboard and pointer testing, on-screen visual review, and a standalone build were not performed in this recovery.

## Validation results

| Check | Result | Evidence |
| --- | --- | --- |
| Baseline reproduction | Fail as expected | Compilation passed, but the saved scene had no race manager, finish trigger, race UI, or EventSystem. |
| Saved scene and E3 state | Pass | The final run reopened the scene, found one manager, HUD canvas, EventSystem, and camera, and verified the saved links. It measured 27 spline knots and 4,144.39 m through Unity Splines. All five scenery groups and 187 obstacle colliders were present. The boat spawned at (0, 0, 10) at 3× scale. |
| Countdown and control lock | Pass | The display started at 3 with controls locked and zero race time. Steering and paddle input produced 0.0000 m of drift. GO unlocked controls. |
| Active race, progress, and HUD | Pass | The HUD matched the manager’s timer and spline progress and the boat’s speed at the mid-race check. The boat passed Z = 890 at 22.9% progress and continued racing. The drive recorded 113 perfect paddles, a peak of 60.02 m/s, and a maximum camera separation of 25.35 m. |
| Pause and resume | Pass | Simulated gamepad Start opened the pause panel, locked controls, and froze the timer. The saved Resume button returned to racing with controls enabled. |
| Finish and results | Pass | Crossing the trigger centered at (43, 0, 3803) recorded one finish event. The race completed in 72.84 simulated seconds. The results displayed `01:12.83` and `100%`. |
| Restart | Pass | Replay after the finish and Restart from the pause menu returned the boat to spawn and started a new countdown. Replay also cleared timer and progress, hid results, and rearmed the finish trigger. |
| Obstacle contact and recovery | Pass | The probe recorded contact with River Rock 16, Floating Log 06, and Mangrove Root 03. Steering moved the boat at least 8.38 m from each contact, with each recovery reaching at least 23.02 m/s. The bank probe kept the boat inside the course and on the waterline. |
| Runtime exceptions | Pass | Zero errors captured during the final Play Mode run. Validator exit code 0. |
| Manual and standalone checks | Not tested | Desktop visual review, human input, and standalone builds were outside this batch run. |

The recovery is recorded locally on `merge-test`. The pre-existing `.DS_Store` changes are outside the integration commit.
