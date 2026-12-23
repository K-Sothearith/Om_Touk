# Phase 4C — Sprint 22 validation and completion

## Scope and source

Work started on a clean `merge-test` at `cba4eaf`. The review used Munyreach's original standings commit `ac6ae10`, its Phase 4B merge `615b975`, and the Phase 4B integration report.

[SCRUM-22](https://omtouk.atlassian.net/browse/SCRUM-22) requires a shared course reference and checkpoint progression, correct position changes on overtakes, comparable progress across routes of different lengths, and stable finishing positions and times. The issue was already marked Done in Jira. Phase 4C reviewed and validated the integrated behavior against the ticket and the requested four-racer results presentation.

| Requirement | Starting state | Phase 4C |
| --- | --- | --- |
| Shared standings and live overtakes | Munyreach's four-row panel, roster and distance sorting were already integrated. | Preserved the roster, shared reference spline, live rows and ordering by distance. |
| Different routes and ordered checkpoint credit | All racers already projected onto the same spline and checkpoint crossings were validated in order. The progress values could still credit distance past a missed gate. | Capped credited distance at the next authorized gate for standings and the player's progress HUD. Authorized checkpoint count breaks exact distance ties ahead of the existing racer-ID tiebreak. |
| Stable finish positions and times | The manager stored each finish time. Identical timestamps were ordered by racer ID. | The manager assigns a finish position when it first accepts each crossing. Recorded position remains stable when timestamps are equal. |
| Final results for four racers | The finish panel showed the player's time, best time and attempt. | Added four result rows, confirmed places and times, gold player styling, and the coin total. The existing player time card, buttons and artwork remain in use. |

## Race and interface behavior

The finish panel reads the same standings list used during the race. The existing lifecycle ends race simulation when the player finishes. Boats with an accepted finish show their recorded position and time. A boat still on course shows **Unfinished** and a dash in the place column. Replay and Main Menu are available immediately. A new attempt builds a fresh roster and resets its finish-position counter, times, and coins.

The saved UI adds a results card using the existing glass-panel colors, type and borders. The two finish buttons move lower within the finish overlay to fit the card and retain their existing appearance and bindings.

## Validation

| Play Mode scenario | Result |
| --- | --- |
| Overtaking and four unique entries | The player moved from behind an AI racer to ahead within one section. The displayed rank changed and each racer appeared once. |
| Different route lengths | At the same world position, three AI routes of approximately 6,557.59–6,558.99 m received equal shared-course progress. |
| Skipped gate | CP-2 was rejected before CP-1. The player's progress stopped at CP-1 and the finish trigger rejected the attempt. A racer past the authorized gate ranked higher. |
| Checkpoint recovery | The recovery probe retained the last authorized gate and race clock and reduced credited distance to the recovered position. |
| First place and unfinished opponents | The player result appeared immediately. All unfinished opponents showed a dash and no time, including an opponent whose finish callback arrived after the race ended. |
| Third place with same-tick finishes | Two AI boats finished at the same clock time and retained the order their crossings were accepted. A duplicate callback did not add a result. |
| Fourth place | All four places and recorded times appeared. Advancing the race step after finishing did not change the result. |
| Pause, resume, Replay, Main Menu | Pause held the timer and standings. Replay reset results, coins and progress and entered Countdown. Main Menu cleared the finished state and Play started a clean attempt. |

The saved scene completed an obstacle-aware virtual-gamepad lap in **134.91 simulated seconds**. The player crossed CP-1 through CP-4, scored 48 paddle strokes, collected 12 coins and finished fourth. All three AI racers finished with recorded times, and all four finish rows matched the manager's records. A second-attempt probe hit an authored river rock and recovered under held input after pinning the boat. No gameplay exceptions occurred in either validation run.

Unity loaded the saved results, all 701 expansion meshes, five environment sections and the existing camera. The 1,280 × 720 and 1,680 × 720 renders showed separation between the results card, time card and actions. The closest measured gap was 13.9 px at 21:9. Comparing scene records with `cba4eaf` showed 86 added results UI records and four changed finish UI records. The world and the rhythm and key-indicator hierarchies matched the baseline.

## Remaining limits and Git status

The gameplay checks used the Unity Editor. A scratch project logged a Unity Search indexing exception before gameplay, outside the race code. Manual input feel and standalone behavior were outside the validation scope.

Phase 4C is committed on local `merge-test`, 18 commits ahead of `origin/merge-test`, with a clean working tree.
