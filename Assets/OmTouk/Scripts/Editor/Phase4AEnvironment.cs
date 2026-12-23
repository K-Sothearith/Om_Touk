using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using OmTouk.Gameplay;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    internal static class Phase4AEnvironment
    {
        internal const string ScenePath = "Assets/Scenes/OmTouk.unity";
        internal const string RootName = "Phase 4A Land and Scenery";
        const string MeshPath = RiverEnvironmentGenerator.MeshFolder + "/OmTouk_LandExpansion.asset";
        const string PrefabFolder = "Assets/OmTouk/Environment/Scenery/Prefabs";
        const float WideAspect = 21f / 9f;
        const float SteeringClearance = 30f;

        static readonly string[] ZoneNames =
        {
            "Khmer Village", "Riverside Forest", "Agricultural Plains", "Tropical Plantation", "Festival Finish"
        };

        static readonly string[][] Foreground =
        {
            new[] { "Khmer Stilt House", "Coconut", "Broadleaf A", "Khmer Stilt House", "Forest Bush", "River Rock" },
            new[] { "Broadleaf A", "Broadleaf B", "Broadleaf B", "Forest Bush", "River Rock" },
            new[] { "Rice Paddy", "Rice Paddy", "Tall Palm", "Farm Shelter", "Farm Cart" },
            new[] { "Banana Row", "Banana Row", "Coconut", "Farm Shelter", "Produce Crate" },
            new[] { "Festival Pavilion", "Market Shade", "Coconut", "Market Shade", "Tall Palm" }
        };

        static readonly string[][] Midground =
        {
            new[] { "Coconut", "Khmer Stilt House", "Broadleaf B" },
            new[] { "Broadleaf B", "Broadleaf A", "Broadleaf A" },
            new[] { "Rice Paddy", "Rice Paddy", "Tall Palm" },
            new[] { "Banana Row", "Banana Row", "Coconut" },
            new[] { "Market Shade", "Tall Palm", "Broadleaf A" }
        };

        static readonly string[][] Background =
        {
            new[] { "Tall Palm", "Broadleaf B" },
            new[] { "Broadleaf A", "Broadleaf B" },
            new[] { "Tall Palm" },
            new[] { "Coconut", "Banana Row" },
            new[] { "Tall Palm", "Coconut" }
        };

        [MenuItem("Om Touk/Phase 4A/Generate Land and Scenery")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Generate the expansion in Edit Mode.");
            if (EditorSceneManager.GetActiveScene().path != ScenePath && !Application.isBatchMode)
                throw new InvalidOperationException("Open the OmTouk race scene before generating its expansion.");
            if (EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene before generating the expansion.");
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);

            var river = UnityEngine.Object.FindFirstObjectByType<RiverEnvironment>();
            var follow = UnityEngine.Object.FindFirstObjectByType<BoatFollowCamera>();
            var course = RiverEnvironmentGenerator.BuildCenterline(river, 4f);
            var scenery = river.transform.parent.Find("Scenery");
            var zones = ZoneNames.Select((_, index) => scenery.GetChild(index))
                .OrderBy(zone => zone.name, StringComparer.Ordinal).ToArray();
            if (zones.Length != 5 || !zones.Select((zone, i) => zone.name.StartsWith($"Zone{i + 1:D2}_")).All(x => x))
                throw new InvalidOperationException("Expected the original five numbered scenery groups.");

            var stationLimits = FindZoneLimits(river, course);
            var prefabs = Foreground.Concat(Midground).Concat(Background).SelectMany(x => x)
                .Distinct().ToDictionary(name => name, LoadPrefab);
            float reach = CameraReach(follow);
            var meshes = RiverEnvironmentGenerator.BuildExpansion(river, course, reach).ToArray();

            Transform parent = river.transform.parent;
            var previous = parent.Find(RootName);
            var root = Group(parent, RootName + " (building)");
            var colliders = new List<MeshCollider>(meshes.Length);
            var land = Group(root, "Terrain Tiles");
            try
            {
                foreach (Mesh mesh in meshes)
                {
                    var tile = Group(land, mesh.name).gameObject;
                    tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = tile.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = new[] { river.grassLightMaterial, river.grassDarkMaterial };
                    SetVisualOnly(renderer);
                    // Temporary authoring surfaces, used only by direct collider raycasts.
                    var collider = tile.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
                    colliders.Add(collider);
                }

                Physics.SyncTransforms();
                int[] placed = Populate(course, root, zones, stationLimits, prefabs, colliders);
                foreach (var collider in colliders) UnityEngine.Object.DestroyImmediate(collider);
                SaveMeshes(land, meshes);
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                root.name = RootName;
                EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
                if (!EditorSceneManager.SaveScene(root.gameObject.scene))
                    throw new InvalidOperationException("Failed to save the OmTouk scene.");

                long triangles = meshes.Sum(m => (long)m.GetIndexCount(0) + m.GetIndexCount(1)) / 3;
                Debug.Log($"[Phase 4A] Camera coverage radius {reach:F0} m, {meshes.Length} terrain tiles, " +
                    $"{triangles:N0} triangles, scenery by section {string.Join(", ", placed)}.");
            }
            catch
            {
                if (root != null && root.name != RootName) UnityEngine.Object.DestroyImmediate(root.gameObject);
                foreach (Mesh mesh in meshes)
                    if (!EditorUtility.IsPersistent(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
                throw;
            }
        }

        internal static float CameraReach(BoatFollowCamera follow)
        {
            var serialized = new SerializedObject(follow);
            var camera = follow.GetComponent<Camera>();
            Vector3 offset = serialized.FindProperty("followOffset").vector3Value;
            if (serialized.FindProperty("scaleOffsetsWithTarget").boolValue && follow.Target != null)
            {
                Vector3 scale = follow.Target.lossyScale;
                offset = Vector3.Scale(offset, new Vector3(
                    Mathf.Max(1f, Mathf.Abs(scale.x)), Mathf.Max(1f, Mathf.Abs(scale.y)),
                    Mathf.Max(1f, Mathf.Abs(scale.z))));
            }
            float fov = serialized.FindProperty("verticalFov").floatValue +
                serialized.FindProperty("speedFovBoost").floatValue;
            float tangent = Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f);
            // Far-plane corner distance bounds horizontal reach at any camera pitch or heading.
            return camera.farClipPlane * Mathf.Sqrt(1f + tangent * tangent * (1f + WideAspect * WideAspect)) +
                new Vector2(offset.x, offset.z).magnitude + SteeringClearance;
        }

        static float[] FindZoneLimits(RiverEnvironment river, Centerline course)
        {
            var checkpoints = river.transform.Find("Course Markers/Race Checkpoints");
            var limits = new float[ZoneNames.Length + 1];
            limits[0] = 0f;
            limits[limits.Length - 1] = course.Length;
            for (int i = 1; i < ZoneNames.Length; i++)
            {
                string prefix = $"CP-{i} ";
                var mark = checkpoints.Cast<Transform>().Single(child => child.name.StartsWith(prefix));
                course.Query(mark.position.x, mark.position.z, out _, out limits[i], out _);
                if (limits[i] <= limits[i - 1] || limits[i] >= course.Length)
                    throw new InvalidOperationException("Expected the scenery transition checkpoints in course order.");
            }
            return limits;
        }

        static int[] Populate(Centerline course, Transform root, Transform[] zones, float[] limits,
            Dictionary<string, GameObject> prefabs, List<MeshCollider> land)
        {
            var occupied = zones.SelectMany(zone => zone.GetComponentsInChildren<Renderer>())
                .Select(renderer => renderer.bounds).ToList();
            var counts = new int[zones.Length];
            var random = new System.Random(40401);
            for (int zone = 0; zone < zones.Length; zone++)
            {
                Transform section = Group(root, ZoneNames[zone]);
                PopulateBand(Group(section, "Foreground"), Foreground[zone], 67f, 108f, 100f, 6, 18f);
                PopulateBand(Group(section, "Midground"), Midground[zone], 115f, 215f, 143f, 5, 27f);
                Transform background = Group(section, "Background");
                PopulateBand(background, Background[zone], 215f, 375f, zone == 1 ? 166f : 250f,
                    zone == 1 ? 5 : 3, 36f);
                if (zone == 0 || zone == zones.Length - 1)
                    counts[zone] += PopulateEndCap(course, background, prefabs, occupied, land, zone != 0, random);

                void PopulateBand(Transform band, string[] palette, float near, float far,
                    float interval, int clusterSize, float spread)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float start = limits[zone], end = limits[zone + 1];
                        float stagger = side < 0 ? 0.18f : 0.54f;
                        for (float station = start + interval * stagger; station < end;
                             station += interval * Range(random, 0.81f, 1.24f))
                        {
                            Vector3 center = PositionAt(course, station, out Vector3 forward);
                            Vector3 across = Vector3.Cross(Vector3.up, forward) * side;
                            Vector3 anchor = center + across * Range(random, near, far);
                            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg + Range(random, -19f, 19f);
                            for (int i = 0; i < clusterSize; i++)
                            {
                                string name = palette[random.Next(palette.Length)];
                                bool crop = name == "Rice Paddy" || name == "Banana Row";
                                float along = crop ? (i - (clusterSize - 1f) * 0.5f) * spread * 0.76f
                                    : Range(random, -spread, spread);
                                float lateral = Range(random, -spread * 0.6f, spread * 0.6f);
                                Vector3 point = anchor + forward * along + across * lateral;
                                course.Query(point.x, point.z, out float distance, out float localStation, out float localSide);
                                if (distance < 57f || localStation < start - 35f || localStation > end + 35f ||
                                    localSide != side) continue;

                                if (Place(prefabs[name], band, point, crop ? yaw : yaw + Range(random, -180f, 180f),
                                        Range(random, 0.86f, 1.15f), occupied, land))
                                    counts[zone]++;
                            }
                        }
                    }
                }
            }

            return counts;
        }

        static int PopulateEndCap(Centerline course, Transform band, Dictionary<string, GameObject> prefabs,
            List<Bounds> occupied, List<MeshCollider> land, bool downstream, System.Random random)
        {
            Vector3 end = PositionAt(course, downstream ? course.Length : 0f, out Vector3 forward);
            Vector3 across = Vector3.Cross(Vector3.up, forward);
            Vector3 outward = downstream ? forward : -forward;
            string[] palette = downstream
                ? new[] { "Tall Palm", "Market Shade", "Broadleaf A", "Coconut" }
                : new[] { "Broadleaf A", "Coconut", "Broadleaf B", "Tall Palm" };
            int placed = 0;
            for (int cluster = 0; cluster < 4; cluster++)
            {
                Vector3 anchor = end + outward * Range(random, 65f, 190f) + across * (cluster - 1.5f) * 46f;
                for (int i = 0; i < 7; i++)
                {
                    Vector3 point = anchor + across * Range(random, -24f, 24f) + outward * Range(random, -18f, 18f);
                    if (Place(prefabs[palette[random.Next(palette.Length)]], band, point, Range(random, -180f, 180f),
                            Range(random, 0.87f, 1.12f), occupied, land))
                        placed++;
                }
            }
            return placed;
        }

        internal static Vector3 PositionAt(Centerline course, float station, out Vector3 forward)
        {
            int next = Array.BinarySearch(course.Cumulative, station);
            if (next < 0) next = ~next;
            next = Mathf.Clamp(next, 1, course.Points.Length - 1);
            Vector2 a = course.Points[next - 1], b = course.Points[next];
            Vector2 direction = (b - a).normalized;
            forward = new Vector3(direction.x, 0f, direction.y);
            Vector2 p = Vector2.Lerp(a, b, Mathf.InverseLerp(course.Cumulative[next - 1], course.Cumulative[next], station));
            return new Vector3(p.x, 0f, p.y);
        }

        static bool Place(GameObject prefab, Transform group, Vector3 point, float yaw, float scale,
            List<Bounds> occupied, List<MeshCollider> land)
        {
            if (!GroundAt(land, point, out float y)) return false;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            instance.transform.SetPositionAndRotation(new Vector3(point.x, y, point.z), Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale *= scale;
            var renderers = instance.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);

            bool clear = !occupied.Any(other =>
                Mathf.Abs(bounds.center.x - other.center.x) < bounds.extents.x + other.extents.x + 1f &&
                Mathf.Abs(bounds.center.z - other.center.z) < bounds.extents.z + other.extents.z + 1f);
            // The full rendered footprint stays on the extension, outside the original shore
            // and its set dressing. Foundations use the measured ground level at the pivot.
            for (int i = 0; clear && i < 4; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x, 0f,
                    (i & 2) == 0 ? bounds.min.z : bounds.max.z);
                clear = GroundAt(land, corner, out float cornerY) && Mathf.Abs(cornerY - y) < 0.55f;
            }
            if (!clear)
            {
                UnityEngine.Object.DestroyImmediate(instance);
                return false;
            }

            // The rock source is a race hazard. Keep its mesh and material and remove
            // the source collider on this particular decorative prefab instance.
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);
            occupied.Add(bounds);
            foreach (var renderer in renderers) SetVisualOnly(renderer);
            return true;
        }

        static bool GroundAt(List<MeshCollider> land, Vector3 point, out float elevation)
        {
            var origin = new Vector3(point.x, 100f, point.z);
            foreach (var tile in land)
            {
                Bounds bounds = tile.bounds;
                if (point.x >= bounds.min.x && point.x <= bounds.max.x &&
                    point.z >= bounds.min.z && point.z <= bounds.max.z &&
                    tile.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 110f))
                {
                    elevation = hit.point.y;
                    return true;
                }
            }
            elevation = 0f;
            return false;
        }

        static GameObject LoadPrefab(string name)
        {
            string path = name == "River Rock"
                ? "Assets/OmTouk/Environment/Obstacles/River Rock.prefab"
                : $"{PrefabFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || prefab.GetComponentInChildren<Renderer>() == null ||
                (name != "River Rock" && prefab.GetComponentsInChildren<Collider>(true).Length != 0) ||
                prefab.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                prefab.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                throw new InvalidOperationException($"Expected a visual-only scenery prefab: {name}.");
            return prefab;
        }

        static void SaveMeshes(Transform land, Mesh[] meshes)
        {
            // Keep the mesh GUID and existing local file IDs across reruns. Obsolete tiles
            // are removed only after the new hierarchy has a reference to each current mesh.
            if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null)
                AssetDatabase.CreateAsset(new Mesh { name = "Land Expansion Meshes" }, MeshPath);

            var existing = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>()
                .Where(mesh => !AssetDatabase.IsMainAsset(mesh)).ToDictionary(mesh => mesh.name);
            for (int i = 0; i < meshes.Length; i++)
            {
                Mesh generated = meshes[i];
                if (!existing.Remove(generated.name, out Mesh saved))
                {
                    AssetDatabase.AddObjectToAsset(generated, MeshPath);
                    continue;
                }

                EditorUtility.CopySerialized(generated, saved);
                land.GetChild(i).GetComponent<MeshFilter>().sharedMesh = saved;
                meshes[i] = saved;
                UnityEngine.Object.DestroyImmediate(generated);
            }

            foreach (Mesh obsolete in existing.Values)
                UnityEngine.Object.DestroyImmediate(obsolete, true);
            AssetDatabase.SaveAssets();
        }

        static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        static void SetVisualOnly(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
        }

        static float Range(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
