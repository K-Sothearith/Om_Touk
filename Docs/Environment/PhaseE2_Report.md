# Phase E2 — Obstacles and environmental collision

Sprint 1 · SCRUM-6 and the environmental portion of SCRUM-12 · Unity 6000.3.8f1 · `feature/environment`

## Summary

Phase E2 adds playable river hazards to the approved E1 course. Staggered rocks and floating logs challenge alternate lines, and two mangrove groves place exposed roots in the shallows. The central passage, start and finish approaches, terrain collider, and 3× player boat carry forward from E1.

## Modified and created files

| Path | Change |
| --- | --- |
| `Assets/Scenes/OmTouk.unity` | Added the obstacle hierarchy and placed 27 prefab instances. |
| `Assets/OmTouk/Environment/Obstacles/` | Added `River Rock.prefab`, `Floating Log.prefab`, `Mangrove.prefab`, `Mangrove Mesh.asset`, `Floating Log Mesh.asset`, `River Stone.mat`, and `Wet Bark.mat`, with their Unity metadata and folder metadata. |
| `Docs/Environment/PhaseE2_Report.md` | Documented the layout, implementation, verification, and E3 handoff. |

## Obstacle placement

Stations measure distance along the centerline from the beginning of the 968.4 m river.

| Type | Count | Placement |
| --- | ---: | --- |
| River rocks | 15 | Isolated rocks and small staggered groups from stations 124–796 m. Most sit beside recovery lines, with a few at the shoulders of bends. |
| Floating logs | 5 | Oblique placements at stations 225, 346, 446, 595, and 752 m. The more central logs cut into alternate lines while bank-side logs leave room to pass inboard. |
| Mangroves | 7 in 2 groves | Three trees on one bank at 302–325 m and four on the opposite bank at 565–601 m. Curved trunks, shallow-water stilt roots, and asymmetric crowns take visual cues from the Peam Krasop mangroves in Koh Kong. [Fauna & Flora’s Cambodian mangrove biodiversity report](https://www.fauna-flora.org/publications/mangrove-biodiversity-report-cambodia-2023/) |

## Technical implementation

- Prefab instances live under `Environment/River/Obstacles/Rocks`, `Logs`, and `Mangroves`. The mangroves have separate parents for the two groves so each group can be moved or dressed independently.
- The rocks reuse a mesh from the imported vegetation pack and use sphere colliders. The logs use a faceted mesh with exposed bark and contrasting cut faces, sized around a lengthwise capsule. A follow-camera render showed that the original imported oak-log mesh was too submerged to read at gameplay distance. The mangrove prefab uses one low-poly mesh for the trunk, roots, and foliage, with a trunk capsule and six smaller capsules on the submerged root sections. The canopies are visual.
- The existing controller classifies collider names containing `Rock` as rock impacts and names containing `Log` as log impacts. The `Mangrove Trunk` and `Mangrove Root` collider names take the existing riverbank response. All obstacle colliders are solid and static. The terrain collider continues to handle the shoreline and end caps.

## Validation results

| Check | Result | Evidence |
| --- | --- | --- |
| Unity compilation and scene loading | Pass | Unity 6000.3.8f1 compiled and opened the scene. The saved E1 camera, spawn, markers, and terrain collider were verified before entering Play Mode. |
| Obstacles and clearance | Pass | Unity loaded 27 obstacle instances and 69 enabled, solid static colliders. A 10 m wide and 9.02 m long clearance box swept the centerline at 957 stations spaced 1 m apart without hitting the terrain or obstacles. |
| Straight and glancing rock | Pass | The actual contact collider was `River Rock 01`. The existing controller reported `Rock` and activated collision slowing at 0° and 36.8° from the contact normal. |
| Straight and glancing log | Pass | Both runs contacted `Floating Log 02`. The 0° and 59.3° contacts triggered the existing `Log` classification and slowdown. |
| Mangrove root | Pass | The boat struck `Mangrove Root 03` in the lower grove and received the existing `Riverbank` classification and slowdown. |
| Recovery | Pass | The boat used steering and normal propulsion to move 18.15 m from the glancing rock contact in 3.52 simulated seconds and recover to 7.09 m/s without a reset. |
| Full course traversal and camera | Pass | Simulated gamepad input drove the 3× boat from spawn through the finish at `(21.32, 0.00, 885.07)` in 88.4 simulated seconds. The run had zero contacts, a 13.42 m/s peak, and zero clipped-hull or blocked-camera observations in 3,446 samples. Follow-camera renders confirmed that the logs, rocks, and mangrove groves read from the corridor. |
| Manual E2 handling and multi-boat traffic | Not tested | The Play Mode runs used one player boat with simulated input. |

## Known limitations

- Logs are stationary. Rocks, logs, and roots use approximate collision shapes for smooth contacts. The mangrove canopies are visual.
- The measured central passage is available for future traffic. Passing maneuvers, AI paths, and recovery between boats need their own integration checks.
- Obstacle positions are saved scene placements. If the spline or shore changes later, recheck obstacle clearance and the depth of the log and root placements.

## Recommendations for Phase E3

1. Build forest and wetland scenery around the two existing groves. Use background vegetation and bank props to extend them while keeping the exposed roots readable.
2. Use the recovery stretches for distant scenery and keep the sightline from the follow camera to the next rock or log open. Preserve the clear start and finish approaches.
3. Repeat the central passage sweep and follow-camera drive after adding scenery. Review two-boat and multi-boat spacing with the race and AI owners during integration.
