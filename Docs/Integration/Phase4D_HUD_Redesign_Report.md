# Phase 4D — Gameplay HUD redesign

## Starting point and visual direction

Work started on `merge-test` at `8618d5f`. The baseline Play Mode capture showed a narrow rhythm track inside the top-left speed card, a dense standings and coin stack, two timer cards on the opposite edge, and keyboard-only hints in a bottom-center strip. The strongest cues in the menu and results overlays were gold headings, tinted glass, rounded card edges and existing coin artwork.

The redesign uses dark forest glass with muted gold edges, contrasting off-white type and selective mint/red feedback. The existing project font and rounded sprites connect the new HUD to the overlays. The HUD uses tinted uGUI images, without adding a blur or shader pass.

## Saved layout and implementation

The existing `OmTouk_RaceUI_Canvas` contains a dedicated `Gameplay HUD` root. The scene retains the main menu, pause and tutorial overlays, finish panel, environment, prefab placements and EventSystem.

| Location | Element | Visual and functional treatment |
| --- | --- | --- |
| Top left | Standings | Large player position, four fixed live rows with separate rank, racer and progress columns, and a highlighted player row. Display order comes from the existing race manager. |
| Top center | Race clock | One centered card for elapsed/best time, authorized distance, percentage and a thin course-progress track. |
| Top right | Coins and speed | Existing coin artwork and pickup pulse, collected/available count, current speed, maximum speed and a compact speed bar. |
| Center above the boat | Countdown and recovery | Compact count/GO badge with its existing timing. The existing recovery event now also drives a matching timed HUD notice. Collision sound and splash behavior were preserved. |
| Bottom center | Paddle rhythm | Large timing track, separate good/perfect bands, center line and a diamond-tipped white cursor. Grade text and combo augment mint, gold and red feedback. The drawn windows use the existing configured tolerances and beat interval. |
| Bottom right | Input indicators | Persistent chips for steering, paddle, pause and restart. Keyboard and gamepad hints reflect active input and configured actions, with a pressed-state accent. Pause uses a smaller control group. |

The Canvas, controller and original HUD bindings were reused. `RaceCountdownFinishUI.GameplayHud.cs` owns the layout and presentation while `RaceCountdownFinishUI.cs` continues to handle the shared overlays and events. `Player_controller` exposes read-only timing and input data for display. `RaceFeedback` forwards the existing recovery notice to the HUD. `OmToukRaceSetup` no longer checks obsolete hint-child names. Canvas sizing, player inputs, timing/scoring, AI, coins, checkpoint authority, recovery mechanics and Phase 4C ranking are preserved.

## Before and after

Both laps used the same virtual input route. The gameplay-camera comparisons were taken at 10% course progress, roughly station 654 m, through the game's Canvas. Offscreen captures disabled camera post-processing for both versions.

| Resolution | Original | Redesigned | Layout check |
| --- | --- | --- | --- |
| 1,280 × 720 | [Before](Phase4D_HUD_Images/before-race-1280x720.jpg) | [After](Phase4D_HUD_Images/after-race-1280x720.jpg) | Pass |
| 1,920 × 1,080 | [Before](Phase4D_HUD_Images/before-race-1920x1080.jpg) | [After](Phase4D_HUD_Images/after-race-1920x1080.jpg) | Pass |
| 1,920 × 1,200 | [Before](Phase4D_HUD_Images/before-race-1920x1200.jpg) | [After](Phase4D_HUD_Images/after-race-1920x1200.jpg) | Pass |
| 2,560 × 1,440 | [Before](Phase4D_HUD_Images/before-race-2560x1440.jpg) | [After](Phase4D_HUD_Images/after-race-2560x1440.jpg) | Pass |
| 2,560 × 1,080 | [Before](Phase4D_HUD_Images/before-race-2560x1080.jpg) | [After](Phase4D_HUD_Images/after-race-2560x1080.jpg) | Pass |

All five captures kept the HUD inside the viewport, the timing bar separate from the input chips, and the central water corridor clear. The countdown is shown [before](Phase4D_HUD_Images/before-countdown-1920x1080.jpg) and [after](Phase4D_HUD_Images/after-countdown-1920x1080.jpg). The finish is shown [before](Phase4D_HUD_Images/before-finish-1920x1080.jpg) and [after](Phase4D_HUD_Images/after-finish-1920x1080.jpg).

## Validation

Unity 6000.3.8f1 ran the integrated scene with obstacle-aware virtual gamepad input. The original lap finished in 134.50 simulated seconds and the final HUD lap finished in 134.53 seconds. The final run cleared CP-1 through CP-4, recorded 49 paddle inputs (48 scored and one deliberately mistimed), collected 12 of 36 coins, and produced no gameplay exceptions.

| Scenario | Observed result |
| --- | --- |
| Countdown and GO | The timer and timing track were visible, and the start prompt remained separate from the track. |
| Paddling, boost and accuracy | Steering, acceleration, boost and the beat cursor responded during the lap. Successful strokes and the intentional [miss](Phase4D_HUD_Images/after-miss-1920x1080.jpg) showed distinct text and colors. |
| Overtaking and coin collection | Live order changed during racing. The player's highlighted row followed the rank, and the counter showed 12 at the finish. |
| Collision and [recovery](Phase4D_HUD_Images/after-recovery-1920x1080.jpg) | A deliberate rock impact and subsequent pinned-boat probe exercised the existing collision and recovery systems. The recovery notice appeared above the course. |
| [Pause and resume](Phase4D_HUD_Images/after-pause-1920x1080.jpg) | Pausing held the timer and the HUD snapshot. Resume continued the lap. |
| Keyboard/gamepad switching | The focused Play Mode input test switched from the gamepad South button to [keyboard Space](Phase4D_HUD_Images/after-keyboard-1920x1080.jpg). Both bindings highlighted while pressed, and Escape paused the race. Only the isolated test session used a Game View focus override. |
| Finish, Replay and Main Menu | The [results panel](Phase4D_HUD_Images/after-finish-1920x1080.jpg) showed confirmed and unfinished racers correctly. The gameplay HUD cleared behind it. Replay restored Countdown and zero coins, and the pause menu returned to Main Menu for another start. |

The Phase 4C Play Mode regression passed again, including overtakes, differing AI route lengths, rejected skipped gates, tied timestamps, first/middle/last finishes, and Replay/menu resets.

The scene diff replaced 317 original HUD records with 394 Unity-authored HUD records. The only edited existing records were the Canvas child list and HUD controller references. All world, menu, tutorial, pause and Phase 4C finish-panel records matched the original scene.

## Performance and limits

The saved HUD uses the existing uGUI sprites and render pipeline. Input chips remain in the hierarchy when state or device changes. Display updates reuse existing graphics and limit text writes for standings, telemetry and course progress to values that changed. No new realtime blur, custom shader or external package was introduced. The saved HUD increased from 29 to 42 Text components and from 35 to 45 Images. That is a hierarchy count and does not measure draw calls or frame time. Target-device profiling remains for Phase 4E.

The scratch Editor logged a Unity Search indexing exception at startup, outside the game loop. Standalone frame timing and a human-operated lap remain unmeasured.

The Phase 4D commit is on local `merge-test`, 19 commits ahead of `origin/merge-test`, with a clean working tree.
