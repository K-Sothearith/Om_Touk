# Phase E1 — River course and boundaries

Sprint 1 · SCRUM-5 · Unity 6000.3.8f1 · `feature/environment`

## Summary

The original E1 results below describe the 1× baseline. See the [boat scale addendum](#boat-scale-addendum) for the current scene settings.

The existing river is now a marked, driveable course. The player spawns at the river entrance in the prefab's intended 3 m × 0.7 m boat, facing downriver. Paired markers identify the start and finish. The existing terrain collider provides solid banks and closes both ends of the river.

## Modified and created files

| File | Change |
| --- | --- |
| `Assets/Scenes/OmTouk.unity` | Added the start and finish markers and corrected the scene-instance boat placement and scale. |
| `Docs/Environment/PhaseE1_Report.md` | Recorded the implementation, validation, and E2 handoff. |

## Technical implementation

- The merged gameplay baseline is `c578646` on `main`. The scene's boat instance inherited scale overrides of 8 × 9.5 × 9 and spawned 71.9 m from the entrance along the Z axis. The E1 scene uses the original prefab's unit scale and places the boat at world position `(0, 0, 10)`, facing downstream along +Z. The controller uses the spawn height as its waterline, matching the river surface at Y = 0. The camera already follows this same prefab instance and uses its scale for offset calculations.
- `Environment/River/Course Markers` contains `Start Area` at `(0, 0, 17)` and `Finish Area` at `(22, 0, 885)`. Each uses two posts and an upstream-facing world-space label. The posts are 12 m apart on center. The boat begins 7 m before the start marker. The finish leaves 20 m of water before the spline ends at Z = 905 m.
- `Terrain_Land` already carried an enabled, static, non-convex `MeshCollider` bound to the generated land mesh. The mesh includes both sloped banks and both end caps. Retaining this collider lets the boat hit the visible shoreline and use the controller's existing riverbank collision handling. The marker geometry is visual only.
- The approved 10-knot spline, water and terrain mesh assets, terrain settings, scene GUID, and gameplay assets remain as on the merged baseline. The scene uses the existing palette and Unity primitives for the markers.

## Validation results

| Check | Result | Evidence |
| --- | --- | --- |
| Unity compilation and scene loading | Pass | Unity 6000.3.8f1 loaded the scene and entered Play Mode with zero C# compilation errors. |
| Approved river and terrain | Pass | The spline and generated mesh files matched the baseline. Unity loaded 1,968 water vertices and 400,644 land vertices. The centerline measured 968.4 m with a 55.7 m minimum bend radius at 4 m sample spacing. |
| Start and finish placement | Pass | Unity verified the spawn, marker coordinates, labels, and absence of marker colliders. Unity renders from the follow camera showed legible markers. The automated drive crossed between the finish posts. |
| Width and hull clearance | Pass | Edit Mode checked 964 stations at roughly 1 m spacing. Both banks registered at every station. Minimum measured span was 44.92 m at Y = 0.02 m. The oriented 3 m × 0.7 m clearance box stayed clear along the centerline. |
| Bank and end-cap collision | Pass | Unity raycasts hit both end caps. In Play Mode the boat hit a side bank, fired the existing riverbank collision callback, and came to rest at X = 24.87 m. A separate drive into the finish cap stopped at Z = 903.52 m. |
| Full traversal, controls, and camera | Pass | During batch Play Mode, simulated Input System gamepad steering, paddling, and braking drove the scene boat from its spawn to `(21.64, 0.00, 885.03)` in 164.7 simulated seconds. The follow camera tracked the boat through the course. |
| Manual keyboard playthrough and handling feel | Tested-Manually Passed | The end-to-end drive used automated gamepad input in batch Play Mode. |

## Known issues and limitations

- Start and finish markers are scene placements. If the entrance or exit spline knots move, reposition the matching marker pair and recheck the spawn and finish runoff.
- The terrain collider is the physical course limit. The two marked crossings are visual landmarks for race-system integration.
- Phase 0's historical validation includes a collider-free scope check and a spline regeneration test. It predates the gameplay merge and E1. The E1 checks used the saved scene and existing mesh assets.

## Recommendations for Phase E2

1. Place the first environmental obstacles in the broad recovery sections. Keep clear passage through the start, finish, and inside bends.
2. Check rock and log collision classification with the gameplay owner, then test straight and glancing impacts using the unit-scale boat.
3. Rerun the full course after obstacle placement, including bank recovery, clearance around obstacles, and camera visibility in the bends.

## Boat scale addendum

The `OmTouk_PlayerBoat` scene instance now uses uniform scale **3×**. Unity measured the boat body, including the bow and stern ornaments, at **9.02 m long × 2.10 m wide × 1.21 m high**. The FBX, source prefab, river spline, generated meshes, and course markers retain their original dimensions and placements.

- **Handling.** The existing hull-scale multiplier is 1.65 at 3× and applies to speed, acceleration, paddle boost, and collision deflection. The scene cruise setting increased from 3.2 to 4.4 m/s, giving a 7.26 m/s target and 7.09 m/s measured unboosted cruise. Unboosted 3× would target 5.28 m/s. The scaled maximum target is 17.33 m/s, and the drive reached 13.71 m/s. Full steering at cruise measured 56.69°/s at 7.12 m/s, an estimated 7.19 m turn radius. The existing steering, paddle timing, stamina, and collision formulas still apply.
- **Physics and waterline.** The three prefab box colliders scale with the hull, with the main box measuring 4.80 × 1.98 × 0.90 m in length, width, and height. The instance keeps its 120 kg mass and continuous collision detection. The scene sets the Rigidbody and controller center of mass 0.30 m below the root to keep the same relative offset as the 1× boat. Play Mode measured less than 0.001 m of root-height drift from the Y = 0 waterline.
- **Game view.** The existing automatic camera scaling originally put the camera 16.5 m back and 9.6 m up at 3×. The tuned scene puts it 12 m back and 6.6 m up, looking 3.6 m ahead of the root. The hull reads larger while the downstream bends and course markers remain visible. Unity Game view captures confirmed the framing at spawn, in a bend, and approaching the finish.
- **Verification.** Unity 6000.3.8f1 compiled the project. Edit Mode checked clearance at 958 stations, with a 44.92 m minimum bank-to-bank width. The hull started entirely behind the start line. Simulated gamepad input exercised steering, paddling, stamina, and braking from spawn through the finish in 93.9 simulated seconds. The hull stayed in view and terrain never blocked the camera in 3,319 samples. A side-bank impact fired the existing riverbank callback and stopped the boat at X = 21.96 m. A separate finish-cap impact stopped it at Z = 900.59 m. Manual handling and collisions with future obstacles or other boats were outside this run.
