# Phase 4A — Environment expansion and world boundaries

Unity 6000.3.8f1 · `feature/environment` · Baseline `11e91e6`

## Original issue

The 6.63 km river used a narrow land strip with a variable 33–61 m of land beyond each shoreline and 30 m of land beyond each end cap. From the follow camera on runs and bends, its outer edges formed a hard line against the sky. In the agricultural section near station 3,500 m, both banks displayed the cutoff in the same frame. The existing `Environment/Scenery` hierarchy contained five distinct, already populated riverside sections.

## Terrain

The saved scene contains a visual mesh extension under `Environment/Phase 4A Land and Scenery/Terrain Tiles`. It uses the same contour samples, clipped triangles, and edge interpolation as the original land generator. At the seam the new mesh shares the original outer skirt's top positions. The extension uses the two existing grass materials and continues the original 4 m nominal grade and local height variation. Gentle rolling terrain begins 200 m from the centerline, rising gradually into the distant skyline.

The coverage envelope is calculated from the actual follow camera's 1,400 m far clip, 65° vertical FOV, 6° boost allowance, scaled follow offset and a steering allowance. The 21:9 far-plane corner produces a conservative 2,940 m maximum reach from the centerline. Only tiles intersecting this envelope are eligible, including past both ends. This is a bound for mesh generation. Visible skyline relief and scenery typically sit much closer to the river.

## Scenery

Each section has its own Foreground, Midground, and Background groups. Foreground here starts at the original land seam. Zone limits use the saved section checkpoint stations. Placement uses a fixed seed, staggered clusters on both banks, jittered spacing and rotations, and ±15% scale variation. Crop modules share a heading within a cluster. A terrain raycast anchors each prefab, and the footprint must stay on the extension, remain within the ground-height tolerance, and clear the bounds of existing and generated scenery. Sparse groups wrap around the start and downstream end caps.

| Section | Extension |
| --- | --- |
| Khmer Village | 192 placements. Khmer stilt houses, coconut palms, broadleaf trees, shrubs and occasional sandstone rocks extend the hamlets, with trees around the upstream cap. |
| Riverside Forest | 305 placements. Broadleaf variants form denser, irregular clusters with shrubs and occasional sandstone rocks. Larger trees carry the forest into the background. |
| Agricultural Plains | 171 placements. Rice paddies, tall palms, shelters and farm carts continue the open field pockets. |
| Tropical Plantation | 190 placements. Aligned banana modules, coconut palms, shelters and produce crates continue the planted rows and access gaps. |
| Festival Finish | 241 placements. Pavilions, market shades and palms continue the inland festival setting. Palm and market clusters extend past the downstream cap. |

All 1,099 placements reuse project prefabs and materials. Decorative sandstone rocks use the existing River Rock prefab with its collider removed on the new instances. The terrain placement colliders exist only during generation.

Run **Om Touk → Phase 4A → Generate Land and Scenery** in the OmTouk race scene to rebuild the expansion at edit time. The command saves the scene and generated mesh asset. It replaces the named Phase 4A hierarchy on reruns, so manual adjustments under that root should be incorporated into the tool before regeneration.

## Performance

The extension adds 695 frustum-cullable terrain tiles with 285,344 triangles and 188,758 vertices across the full coverage area. The terrain uses the original 10 m grid at the seam and 40 m cells across distant tile interiors. Every tile border follows the finer grid to join its neighbors. Terrain tiles and added scenery renderers are batching-static, skip shadow casting and light probes, and use existing materials and prefab LODs where available. Background placement favors trees and simple silhouettes, with sparse coverage on the distant slopes. There are no saved physics components or runtime placement scripts in the expansion.

### Matched camera benchmark

On the Apple M5 Pro editor host, the actual race camera rendered 34 matched positions at 1,280 × 720. Each position used three measured renders after a warm-up, with baseline-first and expansion-first order alternating by position. One pixel was synchronously read back to measure render completion. The baseline used the same loaded scene with the Phase 4A root disabled.

| Render time | Baseline | Expanded |
| --- | ---: | ---: |
| Median | 3.44 ms | 5.11 ms |
| 95th percentile | 4.35 ms | 6.33 ms |

The expansion added 1.67 ms at the median and 1.98 ms at the 95th percentile under this method. The numbers describe offscreen camera rendering and readback in the editor. Standalone frame time, build-time static batching, load time and memory were outside this comparison.

### Live Play Mode comparison

Both laps used the same obstacle-aware virtual input, 4× simulation speed, and 19 camera captures. Unity's Editor frame time and batch count were sampled during active racing after the first 2% of the course.

| Metric | Baseline | Expanded |
| --- | ---: | ---: |
| Lap time, simulated | 135.47 s | 135.76 s |
| Editor frame time, median / p95 | 2.01 / 7.82 ms | 2.05 / 7.88 ms |
| Unity render batches, median / p95 | 542 / 1,192 | 753 / 1,432 |

The additional scenery increased the live median batch count by 211 on this host. Editor frame times include the simulation, host scheduling, and periodic capture overhead.

## Validation

- **Camera and skyline.** Rendered paired views from the actual race camera at 17 stations, from the start to the end cap. The expanded views showed a continuous, gently rolling skyline across all five sections. Also rendered 201 full-course coverage poses at 21:9 and the maximum configured FOV, testing the centerline and both 15 m lateral offsets with up to 25° heading changes. A solid-color diagnostic found the same single lower-half background pixel at station 1,910 m in both variants. The terrain extension produced no new background gaps in that check.
- **Seams and references.** Unity matched all 2,694 original skirt-top vertices exactly to extension mesh vertices. Inspection found zero added colliders, missing scripts, missing terrain mesh references or unsupported renderer materials. All 3,464 original scene records are present. A field-level comparison found one intended change among them, linking the new hierarchy from `Environment`. The original water and bank mesh assets are byte-identical to the baseline.
- **Integration smoke test.** Both runs of the existing Phase E4 validator confirmed four racers at countdown, controls unlocking at GO, timed paddle input, rock/log/mangrove and riverbank contacts, restart, and zero runtime exceptions. Its high-speed virtual driver reached 78.42 m/s in both configurations and stalled on the early course before the first downstream checkpoint in both. That driver could not verify the finish or late-race HUD.
- **Full Play Mode lap.** An obstacle-aware virtual gamepad completed the expanded race in 135.76 simulated seconds, with 49 scored paddle strokes and no player recovery. The player crossed CP-1 through CP-4 in order and triggered the finish. Countdown, pause/resume, live timer and progress HUD, and the 100% finish panel passed. All three AI racers reached CP-4, and two had finished by the player's finish. The baseline lap also crossed the same gates, scored 49 strokes, finished without recovery, and passed countdown, pause/resume and HUD checks. Unity recorded zero runtime exceptions in both laps. Review of nineteen live follow-camera views from the expanded lap found no exposed terrain edge or scenery obstruction.

## Remaining checks

Profile an equivalent standalone build on the target hardware in Phase 4E, with attention to background renderer cost and asset memory. The 21:9 pose sweep covers normal downstream steering. Views from an unrestricted scene camera or a wider display were outside the sweep.
