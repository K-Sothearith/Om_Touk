# Phase E3 — Environmental zones

SCRUM-7 · Unity 6000.3.8f1 · `feature/environment`

## Summary

The existing 4,144.44 m river now passes through five scenery zones with distinct silhouettes. The village starts with raised wooden homes and docks. Riverside forest closes in with tropical trees and bamboo, then opens into low rice paddies and sugar palms. Tall banana rows make the plantation feel enclosed again. Pavilions, spectator decks, Cambodian flags, and pennant crossings mark the festival approach and finish.

## Zone layout

Stations are measured along the existing spline. The boundaries are scenery handoff points, and the placements are staggered where adjacent banks meet.

| Station | Zone | Landmark and placement |
| --- | --- | --- |
| 0–700 m | Khmer Village | Six compact hamlets on alternating banks, with timber stilts, thatch and clay gables, front stairs, palms, wooden fences, paths, and docks. The first structures sit downstream of the clear starting area. |
| 700–1,550 m | Riverside Forest | Grouped broadleaf trees, 48 combined tropical canopy groups, bamboo, shrubs, and bank reeds on both banks. The existing mangrove groves stay visible along the shallow edge. |
| 1,550–2,450 m | Agricultural Plains | 38 flooded and mature rice plots with raised earthen rims and shallow-looking channels, plus fan-shaped sugar palms, open shelters, field paths, carts, and sacks. |
| 2,450–3,400 m | Tropical Plantation | 90 combined banana rows with broad, ribbed leaves and clear breaks between plots. Fences, access paths, shelters, and farm props reinforce the planted grid. |
| 3,400–4,144.44 m | Festival Finish | Tiered timber pavilions, stepped spectator decks, market shades, 32 Cambodian flags, and four overhead pennant crossings. The largest pavilions flank the existing finish. |

The village roofs, stilt framing, and front stairs draw from the traditional Khmer rural houses documented in Cambodia’s housing-resilience material. The final zone takes its riverside seating and banners from the Bon Om Touk boat-racing setting. [UN-Habitat housing resilience guide](https://unhabitat.net/projects/cambodia/pdf/3_5_Housing_Resilience_LFV4_compressed.pdf#page=8) · [Tourism Cambodia Water Festival overview](https://www.tourismcambodia.com/tripplanner/events-and-festivals/water-and-moon-festival.htm)

## Files and assets

| Path | Change |
| --- | --- |
| `Assets/Scenes/OmTouk.unity` | Added `Environment/Scenery` and the five zone hierarchies. |
| `Assets/OmTouk/Environment/Scenery/` | Added reusable prefabs, shared palette, scenery meshes, flag texture, and URP materials. Unity metadata accompanies each asset. |
| `Docs/Environment/PhaseE3_Report.md` and `Docs/Environment/PhaseE3_Images/` | Report and visual evidence. |
| `README.md` | Phase E3 asset attribution and the Cambodia flag source. |

| Asset source | Reused scenery |
| --- | --- |
| Low Poly Trees and Vegetation – Pack | Two palms, two acacias as broadleaf canopy variants, and bush geometry. |
| WoodlandVillageFree | River reeds, farm crate, and grain sacks. |
| Stylized Low Poly Village & Nature | Market dock and four-post wooden canopy geometry. |
| Aletheia Low-Poly Farm Pack | Farm cart and vegetable crate. |
| Custom E3 geometry | Five reusable modules for the stilt house, open farm shelter, rice paddy, banana row, and festival pavilion. Shared detail meshes include bamboo, sugar palms, fences, docks, paths, pennants, and spectator decks. |

Imported scenery uses local visual-only prefab variants. Original third-party files were preserved. The flag texture is a raster export of the Cambodian national flag credited on Wikimedia Commons. [Flag of Cambodia source and licensing](https://commons.wikimedia.org/wiki/File:Flag_of_Cambodia.svg)

## Placement and optimization

The authoring pass sampled the course by arc length, raycast sideways to the actual shoreline, then raycast downward to anchor installations to the existing terrain. A fixed seed controls rotation and scale variation. Hamlets, grove clusters, field pockets, and the finish composition use deliberate station groups. Paths follow the ground, while rice plot bases bridge minor terrain undulation and dock posts extend into the bank. The new scenery lives under five named zone groups, with subgroups for buildings, vegetation, crops, and props. The river, obstacle, and marker hierarchies retain their existing structure.

Each paddy and banana row renders as a combined mesh. Most custom geometry uses one shared palette material with GPU instancing enabled. Imported visual variants retain suitable URP surfaces or use local URP Lit copies with source textures. The variants omit vendor colliders and runtime scripts. Scenery renderers skip dynamic shadows and reuse meshes and materials across placements. Reeds, shrubs, crates, sacks, and carts use screen-size LOD culling. The scene loads the saved scenery through normal Unity asset references.

## Validation

| Check | Result | Evidence |
| --- | --- | --- |
| Unity compilation and scene loading | Pass | Unity 6000.3.8f1 compiled and opened the main scene and entered desktop Play Mode. |
| Zone identity and visual consistency | Pass | Reviewed actual Game view captures from all five zones. The larger forest masses, filled roof soffits, rice paddy rows, banana crop canopy, and flags are visible from the existing follow camera. |
| URP, assets, and ground placement | Pass | Checked 1,124 renderers using 135 distinct meshes and 16 active materials. The shader checks passed, no missing mesh, material, or script references were found under Scenery, and 957 placement anchors hit the terrain. Flags and overhead strings use raised placements. |
| Accepted E2.5 state | Pass | The generated water and terrain files were byte-identical to the pre-E3 files. All 252 original scene records were preserved, with only the Scenery child added to the Environment transform. This retains the 27 knots, obstacles and their 187 colliders, boat settings, camera, and gate placements. |
| Navigation corridor | Pass | The 10 m corridor cleared a boat-length overlap box at 2,065 stations. All added scenery is collider-free. |
| End-to-end gameplay and camera | Pass | The final simulated gamepad run crossed the finish at `(44.910, 0.000, 3805.161)` in 78.33 simulated seconds. Measured cruise and peak were 25.29 and 59.58 m/s. It recorded 61 timed strokes, a stamina low of 9.3, and zero contacts, clipped-hull observations, or blocked line-of-sight samples across 2,607 camera checks. Visual review covered the obstacle approaches shown in the captures. |
| Manual E3 keyboard test, off-center passing, and target-device performance | Not tested | The automated drive used one boat and the established corridor. |

## Performance observations

Two desktop Unity Play Mode runs used the same route, camera, gamepad script, 3× simulation time, and editor session. The baseline hid E3 scenery for the run while keeping the scene loaded. The final E3 run also captured screenshots.

| Metric | E2.5 view, scenery disabled | E3 scenery enabled |
| --- | ---: | ---: |
| Traversal time, simulated | 78.32 s | 78.33 s |
| Traversal time, wall clock | 26.29 s | 26.28 s |
| Median / p95 unscaled editor frame time | 1.97 / 2.41 ms | 2.62 / 3.43 ms |
| Median / p95 Unity render batches | 172 / 232 | 743 / 1,559 |

An earlier E3 check before the small-prop LOD pass measured 870 median and 1,772 p95 batches with fewer custom canopy groups. The final data show the remaining rendering cost on this host. The paired runs kept assets loaded, so they compare play-session rendering and do not measure standalone load time or asset-memory changes.

## Screenshots

| Frame | View |
| --- | --- |
| [Full-course overview](PhaseE3_Images/00-Course-Overview.png) | Unity orthographic render with the start at the bottom and finish at the top. |
| [Khmer Village](PhaseE3_Images/01-Khmer-Village.png) | Game view near station 141 m. |
| [Riverside Forest](PhaseE3_Images/02-Riverside-Forest.png) | Game view near station 1,295 m. |
| [Agricultural Plains](PhaseE3_Images/03-Agricultural-Plains.png) | Game view near station 2,050 m. |
| [Tropical Plantation](PhaseE3_Images/04-Tropical-Plantation.png) | Game view near station 2,954 m. |
| [Festival Finish](PhaseE3_Images/05-Festival-Finish.png) | Game view near station 4,063 m. |

## Integration notes

- The scenery is visual only. The existing 27-knot course, terrain boundary, E2 hazards, boat, and follow camera stay authoritative for gameplay. Both gate positions and the end cap are intact. The decorative pennants are suspended above the camera and boat.
- Race and UI developers can use the zone station ranges for presentation cues. These ranges are art grouping boundaries. There are no new race triggers or gameplay dependencies.
- New E4 placements belong in the corresponding zone subgroup. Keep new near-bank props off the water and check the sightline to hazards across at least the measured 33.3 m braking distance.

## Known limitations and handoff

- The irrigation channels are stylized surfaces within the rice modules. They do not alter river or terrain geometry. Festival structures and flags are static.
- The host editor provides the initial performance comparison. Standalone builds, lower-spec systems, multi-boat traffic, and manual E3 keyboard testing still need their own checks.
- For E4, run manual laps, verify sightlines during off-center approaches and overtaking, and profile a standalone build before placing more dense skyline scenery.
- For Sprint 2, refine architecture and vegetation variants, reduce high-cost draws on target hardware, and add spectator and banner animation where it supports the final festival presentation.
