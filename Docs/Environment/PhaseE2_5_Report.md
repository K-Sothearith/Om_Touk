# Phase E2.5 — River expansion and high-speed gameplay

Unity 6000.3.8f1 · `feature/environment`

## Summary

The course extends downstream from the approved E1 and E2 section. It retains the original spawn, 3× boat, first ten spline knots, water shader, terrain materials, bank collider, and E2 hazards. The finish moved to the new straight. The rock prefab now has larger, warm sandstone boulder clusters with a lightly mottled texture. Mangrove trunks, exposed roots, and canopies are larger and use bark and foliage textures.

## Course and gameplay settings

| Measurement | E2 baseline | E2.5 |
| --- | ---: | ---: |
| Centerline length | 968.4 m | 4,144.44 m |
| Spline knots | 10 | 27 |
| Narrowest measured span at hull height | 44.92 m | 43.78 m |
| Minimum bend radius | 55.7 m at 4 m sampling | About 56 m at 4 m sampling, 54.08 m at 2 m sampling |
| World cruise target | 7.26 m/s | 25.41 m/s |
| World maximum target | 17.33 m/s | 60.65 m/s |

The 17 added Bézier knots extend the original terminal tangent straight before introducing alternating bends and recovery straights. The width and terrain pocket profiles retain the original physical station scale, then continue along the extension. The original land-height and bank-slope settings still apply. Regeneration removes the old end cap and creates the new continuous land and water surfaces under the existing mesh GUIDs.

The selected multiplier is **3.5×**. The 1.65 hull multiplier applies once to scene-instance values of 15.40 m/s for cruise and 36.76 m/s for the maximum. Scene overrides also set acceleration to 24, linear damping to 0.28, braking deceleration to 27, minimum brake speed to 3.4, perfect/good boost impulses to 9.4/5.8, boost decay to 3.2, turn rate to 70°/s, steering responsiveness to 12, and yaw acceleration to 14. The first tuning run peaked at 26.8 m/s with the original 1.2 linear damping. Lowering that scene override let the boat reach the intended boost range. The controller and prefab retain their beat timing and stamina mechanics, collision behavior, Rigidbody constraints, and continuous collision detection.

## Obstacles and race handoff

- **40 rocks, 14 logs, and 19 mangroves across six groves.** The E2 instances retain their original positions. New hazards alternate between route shoulders and shoreline groups, with room between sequences for high-speed recovery. The central passage and both gate approaches are clear. Rock instances share a larger sphere collider, and the mangrove root capsules scale with the tree. The existing collider-name classifications continue to apply.
- **Spawn** is world `(0, 0, 10)`, facing +Z. **Start** is `(0, 0, 17)`, at about station 17 m. **Finish** is `(43, 0, 3803)`, at about station 4,102.44 m and facing +Z. The physical end cap is near `(43, 0, 3845)`, leaving about 42 m of runoff. Course gates remain visual.
- For race progression, measure distance along the spline between the start and finish marker planes. That interval is about **4,085 m**. UI can read the controller’s existing world-space speed data. The configured 60.65 m/s cap is a boost limit, while sustained cruising is near 25 m/s.

## Files

| Path | Change |
| --- | --- |
| `Assets/Scenes/OmTouk.unity` | Extended spline, relocated finish, new obstacle instances, and scene-only boat and camera overrides. |
| `Assets/OmTouk/Generated/Meshes/` | Regenerated river water and terrain mesh assets using the existing GUIDs. |
| `Assets/OmTouk/Scripts/RiverEnvironment.cs` and `Assets/OmTouk/Scripts/Editor/RiverEnvironment{Editor,Generator}.cs` | Retained the original station profile, extended layout reset, refreshed collider cooking, and optimized terrain generation for the longer course. |
| `Assets/OmTouk/Environment/Obstacles/` | Updated the rock and mangrove prefabs, mangrove mesh and stone material. Added the sandstone mesh, three albedo textures, and the mangrove bark and two leaf materials. |
| `Docs/Environment/PhaseE2_5_Report.md` | Captures E2.5 settings, validation, and handoff. |

## Performance

The generator uses a bounding hierarchy for nearest-segment queries and leaves fully submerged flat cells at coarse resolution. The expanded terrain contains 410,851 triangles and 1,232,553 vertices, compared with 133,548 triangles and 400,644 vertices previously. Water contains 14,546 triangles and 8,320 vertices. The single terrain collider is cooked from the same mesh. Unity logged 1.87 s for mesh generation and 2.50 s for the authoring operation on this workstation. The terrain asset is about 66 MiB on disk. The follow camera sits 14.4 m back and 8.4 m up, looking 7.5 m ahead, with a 1,400 m far clip.

## Validation results

| Check | Result | Evidence |
| --- | --- | --- |
| Compilation, scene loading, and Play Mode | Pass | Unity 6000.3.8f1 loaded the expanded scene and ran it in desktop Play Mode. |
| Geometry and physical boundaries | Pass | Checked 2,065 stations at 2 m spacing. Both terrain banks registered at every station and a 10 m central corridor cleared the boat envelope. The water triangles all faced up and the sampled centerline advanced monotonically downstream. Max sampled heading change was 2.12° per 2 m. Both end caps registered, with 41.99 m of finish runoff in the raycast. |
| Cruise, boost, braking, and steering | Pass | Measured 25.29 m/s unboosted and 59.58 m/s peak. Braking took the boat from 58.90 to 5.58 m/s in 1.49 simulated seconds over about 33.3 m. Peak sampled yaw was 43.52°/s. The drive recorded 61 timed strokes and reached 9.3 stamina at its lowest. |
| Full traversal and camera | Pass | The simulated gamepad drive crossed the finish at `(44.920, 0.000, 3805.232)` in 78.36 simulated seconds. It stayed within 4.39 m of the centerline, with zero contacts and no off-screen or blocked-camera observations in 2,649 samples. Game view and close Unity renders were inspected for obstacle readability. |
| High-speed obstacle and end-cap contacts | Pass | With approaches seeded at 47 m/s, actual contacts registered at 42.32 m/s against a rock, 41.26 m/s against a log, 40.73 m/s against a mangrove root, and 41.26 m/s against the finish cap. The existing collision classifications and slowdown triggered, with no tunneling observed in these approaches. |
| Collision recovery | Pass | Normal steering and propulsion moved the boat 36.84 m from the rock contact and back up to 19.76 m/s without resetting. |
| Runtime performance observation | Pass | The accelerated editor traversal completed in 26.28 s wall time. The probe reported median/p95 Unity unscaled frame times of 1.9/2.5 ms on this host. These readings are from the editor test, and standalone or target-device benchmarking was not performed. |
| Manual high-speed handling and multi-boat traffic | Not tested | The expanded course was driven with simulated gamepad input and one boat. |

## Known limitations and Phase E3 recommendations

- The generator produces a single terrain and collider mesh. Measure loading and runtime memory on target hardware as zone scenery is added.
- The logs are static obstacles. The collision test covers one representative high-speed approach per type and the finish cap. Future traffic, grazing impacts at the highest boosted speeds, and camera interactions during off-center driving still need broader integration coverage.
- Group forest and wetland scenery around the six groves. Keep the silhouette of the sandstone and exposed roots clear, especially on the approach to bends.
- Treat the measured braking distance as a reference when adding props near the channel. Preserve the clear recovery stretches and marker sightlines. Re-run the center passage and test multiple boats once race and AI systems are ready.
- Start and finish markers and obstacles are saved placements. Recheck their positions after future edits to the spline. The historical Phase 0 validation and scene builder are for the short prototype.
