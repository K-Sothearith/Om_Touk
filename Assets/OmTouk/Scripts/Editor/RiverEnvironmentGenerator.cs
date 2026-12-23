using System.Collections.Generic;
using System.IO;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    /// <summary>Evenly sampled river centreline (world-space XZ) plus a closest-point query.</summary>
    public sealed class Centerline
    {
        public Vector2[] Points;
        public float[] Cumulative;
        public float Length;
        public Vector2 StartDir;
        public Vector2 EndDir;
        public float MinRadius;

        Vector2[] _a;
        Vector2[] _ab;
        float[] _abLenSq;
        Vector2[] _segDir;
        SegmentRange _range;

        sealed class SegmentRange
        {
            public Vector2 Min, Max;
            public int Start, End;
            public SegmentRange Left, Right;
        }

        public void BuildDistanceField()
        {
            int n = Points.Length - 1;
            _a = new Vector2[n];
            _ab = new Vector2[n];
            _abLenSq = new float[n];
            _segDir = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                _a[i] = Points[i];
                _ab[i] = Points[i + 1] - Points[i];
                float lsq = Mathf.Max(1e-6f, _ab[i].sqrMagnitude);
                _abLenSq[i] = lsq;
                _segDir[i] = _ab[i] / Mathf.Sqrt(lsq);
            }
            _range = BuildRange(0, n);
        }

        SegmentRange BuildRange(int start, int end)
        {
            var range = new SegmentRange { Start = start, End = end, Min = Points[start], Max = Points[start] };
            if (end - start <= 8)
            {
                for (int i = start + 1; i <= end; i++)
                {
                    range.Min = Vector2.Min(range.Min, Points[i]);
                    range.Max = Vector2.Max(range.Max, Points[i]);
                }
                return range;
            }

            int middle = (start + end) / 2;
            range.Left = BuildRange(start, middle);
            range.Right = BuildRange(middle, end);
            range.Min = Vector2.Min(range.Left.Min, range.Right.Min);
            range.Max = Vector2.Max(range.Left.Max, range.Right.Max);
            return range;
        }

        static float BoxDistanceSquared(SegmentRange range, float x, float z)
        {
            float dx = Mathf.Max(0f, Mathf.Max(range.Min.x - x, x - range.Max.x));
            float dz = Mathf.Max(0f, Mathf.Max(range.Min.y - z, z - range.Max.y));
            return dx * dx + dz * dz;
        }

        void Search(SegmentRange range, float x, float z, ref float bestD2, ref int bestI, ref float bestT)
        {
            if (BoxDistanceSquared(range, x, z) > bestD2 + 0.001f) return;
            if (range.Left != null)
            {
                SegmentRange first = range.Left, second = range.Right;
                if (BoxDistanceSquared(second, x, z) < BoxDistanceSquared(first, x, z))
                    (first, second) = (second, first);
                Search(first, x, z, ref bestD2, ref bestI, ref bestT);
                Search(second, x, z, ref bestD2, ref bestI, ref bestT);
                return;
            }

            for (int i = range.Start; i < range.End; i++)
            {
                float px = x - _a[i].x, pz = z - _a[i].y;
                float t = Mathf.Clamp01((px * _ab[i].x + pz * _ab[i].y) / _abLenSq[i]);
                float dx = px - _ab[i].x * t, dz = pz - _ab[i].y * t;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2 || (d2 == bestD2 && i < bestI))
                {
                    bestD2 = d2;
                    bestI = i;
                    bestT = t;
                }
            }
        }

        /// <summary>
        /// Returns distance to the spline centerline, arc-length station s (can be &lt; 0 before start or &gt; Length after end),
        /// and signed side (+1 right, -1 left).
        /// </summary>
        public void Query(float x, float z, out float dist, out float s, out float side)
        {
            float bestD2 = float.MaxValue;
            int bestI = 0;
            float bestT = 0f;
            Search(_range, x, z, ref bestD2, ref bestI, ref bestT);

            dist = Mathf.Sqrt(bestD2);
            s = Cumulative[bestI] + bestT * (Cumulative[bestI + 1] - Cumulative[bestI]);

            // Extend longitudinal station s smoothly past the start and end caps.
            if (bestI == 0 && bestT <= 0f)
            {
                float longS = (x - Points[0].x) * StartDir.x + (z - Points[0].y) * StartDir.y;
                if (longS < 0f) s = longS;
            }
            else if (bestI == _a.Length - 1 && bestT >= 1f)
            {
                int last = Points.Length - 1;
                float longS = (x - Points[last].x) * EndDir.x + (z - Points[last].y) * EndDir.y;
                if (longS > 0f) s = Length + longS;
            }

            Vector2 proj = _a[bestI] + _ab[bestI] * bestT;
            Vector2 dir = _segDir[bestI];
            float cross = dir.x * (z - proj.y) - dir.y * (x - proj.x);
            side = cross >= 0f ? -1f : 1f; // +1 right, -1 left in XZ
        }
    }

    /// <summary>
    /// Editor-only generator. Reads the river spline and writes two persistent mesh assets
    /// (water ribbon and compact river-following terrain with riverbanks) into Assets/OmTouk/Generated/Meshes.
    /// </summary>
    public static partial class RiverEnvironmentGenerator
    {
        public const string MeshFolder = "Assets/OmTouk/Generated/Meshes";
        const string WaterMeshName = "OmTouk_RiverWater";
        const string LandMeshName = "OmTouk_TerrainLand";
        const string ObsoleteHorizonAssetPath = MeshFolder + "/OmTouk_TerrainHorizon.asset";

        // Submesh order of the land mesh (matches the material array on the renderer).
        public const int SubGrassLight = 0, SubGrassDark = 1, SubSand = 2, SubSoil = 3;

        // ------------------------------------------------------------------ default spline

        /// <summary>
        /// Writes the default winding centreline (~930 m, straight start/end, four broad asymmetrical bends
        /// separated by recovery sections) into the given container.
        /// </summary>
        public static void CreateDefaultSpline(SplineContainer container)
        {
            Spline spline = container.Splines[0];
            spline.Clear();
            spline.Closed = false;

            // Intentionally positioned waypoints: straight start (0->95 m), 4 asymmetrical bends
            // distributed across the course with recovery stretches, and a straight finish.
            Vector3[] pts =
            {
                new Vector3(  0f, 0f,   0f), // 0: Start
                new Vector3(  0f, 0f,  95f), // 1: End of straight start
                new Vector3( 42f, 0f, 195f), // 2: Bend 1 (right, gentle)
                new Vector3( 52f, 0f, 305f), // 3: Recovery 1
                new Vector3(  8f, 0f, 415f), // 4: Inflection toward left bend
                new Vector3(-56f, 0f, 515f), // 5: Bend 2 (left, broad)
                new Vector3(-52f, 0f, 625f), // 6: Recovery 2
                new Vector3( 16f, 0f, 725f), // 7: Bend 3 (right)
                new Vector3( 22f, 0f, 815f), // 8: Straightening into finish
                new Vector3( 22f, 0f, 905f), // 9: Finish
            };

            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 dir;
                if (i <= 1) dir = Vector3.forward;
                else if (i >= pts.Length - 2) dir = Vector3.forward;
                else dir = (pts[i + 1] - pts[i - 1]).normalized;

                float before = i > 0 ? Vector3.Distance(pts[i - 1], pts[i]) : -1f;
                float after = i < pts.Length - 1 ? Vector3.Distance(pts[i], pts[i + 1]) : -1f;
                float len = (before < 0f ? after : after < 0f ? before : (before + after) * 0.5f) / 3f;

                var knot = new BezierKnot(
                    (float3)pts[i],
                    new float3(0f, 0f, -len),
                    new float3(0f, 0f, len),
                    Quaternion.LookRotation(dir, Vector3.up));
                spline.Add(knot, TangentMode.Mirrored);
            }
        }

        public static void AppendCourseExtension(SplineContainer container)
        {
            Spline spline = container.Spline;
            Vector3[] extension =
            {
                new Vector3(  22f, 0f, 1050f),
                new Vector3(  90f, 0f, 1235f),
                new Vector3( 132f, 0f, 1420f),
                new Vector3(  85f, 0f, 1580f),
                new Vector3( -40f, 0f, 1760f),
                new Vector3(-112f, 0f, 1920f),
                new Vector3( -94f, 0f, 2130f),
                new Vector3( -12f, 0f, 2305f),
                new Vector3( 100f, 0f, 2495f),
                new Vector3( 134f, 0f, 2690f),
                new Vector3(  69f, 0f, 2880f),
                new Vector3( -51f, 0f, 3050f),
                new Vector3(-121f, 0f, 3230f),
                new Vector3( -75f, 0f, 3420f),
                new Vector3(   8f, 0f, 3590f),
                new Vector3(  43f, 0f, 3750f),
                new Vector3(  43f, 0f, 3845f)
            };

            // Keep the original terminal knot and its tangents. The first new segment
            // follows its downstream heading before the course opens into the new bends.
            Vector3 previous = (Vector3)spline[spline.Count - 1].Position;
            for (int i = 0; i < extension.Length; i++)
            {
                Vector3 point = extension[i];
                Vector3 next = extension[Mathf.Min(i + 1, extension.Length - 1)];
                Vector3 direction = i == 0 || i >= extension.Length - 2 ? Vector3.forward : (next - previous).normalized;
                float incoming = Vector3.Distance(previous, point);
                float outgoing = i == extension.Length - 1 ? incoming : Vector3.Distance(point, next);
                float handle = (incoming + outgoing) / 6f;
                spline.Add(new BezierKnot((float3)point, new float3(0f, 0f, -handle),
                    new float3(0f, 0f, handle), Quaternion.LookRotation(direction)), TangentMode.Mirrored);
                previous = point;
            }
        }

        // ------------------------------------------------------------------ centreline & river profile helpers

        public static Centerline BuildCenterline(RiverEnvironment env, float step)
        {
            SplineContainer sc = env.riverSpline;
            Spline sp = sc.Splines[0];
            float len = Mathf.Max(1f, sp.GetLength());
            int n = Mathf.Max(64, Mathf.CeilToInt(len / 0.5f));

            var dense = new Vector2[n + 1];
            var cum = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float3 lp = SplineUtility.EvaluatePosition(sp, i / (float)n);
                Vector3 wp = sc.transform.TransformPoint((Vector3)lp);
                dense[i] = new Vector2(wp.x, wp.z);
                if (i > 0) cum[i] = cum[i - 1] + Vector2.Distance(dense[i - 1], dense[i]);
            }

            float total = cum[n];
            int m = Mathf.Max(2, Mathf.CeilToInt(total / step));
            var pts = new Vector2[m + 1];
            var pc = new float[m + 1];
            int idx = 0;
            for (int k = 0; k <= m; k++)
            {
                float target = total * k / m;
                while (idx < n - 1 && cum[idx + 1] < target) idx++;
                float seg = cum[idx + 1] - cum[idx];
                float t = seg > 1e-6f ? Mathf.Clamp01((target - cum[idx]) / seg) : 0f;
                pts[k] = Vector2.Lerp(dense[idx], dense[idx + 1], t);
                pc[k] = target;
            }

            var cl = new Centerline { Points = pts, Cumulative = pc, Length = total };
            cl.StartDir = (pts[1] - pts[0]).normalized;
            cl.EndDir = (pts[m] - pts[m - 1]).normalized;

            float minR = float.MaxValue;
            for (int i = 1; i < m; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i], c = pts[i + 1];
                float cross = Mathf.Abs((b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x));
                if (cross < 1e-6f) continue;
                float r = (b - a).magnitude * (c - b).magnitude * (c - a).magnitude / (2f * cross);
                if (r < minR) minR = r;
            }
            cl.MinRadius = minR == float.MaxValue ? float.PositiveInfinity : minR;
            cl.BuildDistanceField();
            return cl;
        }

        public static float HalfWidthAt(RiverEnvironment env, float s, float totalLength)
        {
            float u = ProfileStation(env, s, totalLength);
            float wave = 0.65f * Mathf.Sin(2f * Mathf.PI * 1.25f * u + 0.3f)
                       + 0.35f * Mathf.Cos(2f * Mathf.PI * 2.15f * u - 0.5f);
            float hw = env.riverWidth * 0.5f + env.riverWidthVariation * 0.5f * wave;
            return Mathf.Clamp(hw, 22.5f, 30f); // keeps total width within ~45-60 m
        }

        static float ProfileStation(RiverEnvironment env, float s, float totalLength)
        {
            float length = env.originalProfileLength > 0f ? env.originalProfileLength : totalLength;
            return Mathf.Clamp(s, 0f, totalLength) / Mathf.Max(1f, length);
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float ShorelineOffsetAt(RiverEnvironment env, float s, float side, float totalLength)
        {
            if (env.shorelineVariation <= 0f) return 0f;
            float fade = Smooth01(s / 60f) * Smooth01((totalLength - s) / 60f);
            float w = 0.6f * Mathf.Sin(s * 0.047f + side * 1.9f) + 0.4f * Mathf.Cos(s * 0.083f - side * 1.1f);
            return env.shorelineVariation * fade * w;
        }

        public static float BankWidthAt(RiverEnvironment env, float s, float side)
        {
            float wave = 0.65f * Mathf.Sin(s * 0.025f + side * 1.3f) + 0.35f * Mathf.Cos(s * 0.055f - side * 0.7f);
            float angle = Mathf.Clamp(env.bankSlopeAngle + env.bankSlopeVariation * wave, 20f, 65f);
            return env.landHeight / Mathf.Tan(angle * Mathf.Deg2Rad);
        }

        // ------------------------------------------------------------------ entry point

        public static void Generate(RiverEnvironment env)
        {
            if (env == null || env.riverSpline == null)
            {
                Debug.LogError("[OmTouk] RiverEnvironment needs a Spline Container reference.");
                return;
            }
            if (env.transform.position != Vector3.zero || env.transform.rotation != Quaternion.identity || env.transform.lossyScale != Vector3.one)
                Debug.LogWarning("[OmTouk] Keep the 'River' root at position 0, rotation 0, scale 1 so generated meshes match the spline.");

            var sw = System.Diagnostics.Stopwatch.StartNew();
            EnsureChildren(env);
            RemoveObsoleteHorizon(env);

            Centerline cl = BuildCenterline(env, 4f);
            if (cl.MinRadius < 45f)
                Debug.LogWarning($"[OmTouk] Tightest bend radius is {cl.MinRadius:F0} m; keep it above ~45 m to avoid bank folding.");

            Mesh water = GetOrCreateMeshAsset(WaterMeshName);
            Mesh land = GetOrCreateMeshAsset(LandMeshName);

            BuildWater(env, cl, water, out float minW, out float maxW);
            BuildLand(env, cl, land);

            env.waterFilter.sharedMesh = water;
            env.landFilter.sharedMesh = land;
            if (env.landFilter.TryGetComponent(out MeshCollider terrainCollider))
            {
                terrainCollider.sharedMesh = null;
                terrainCollider.sharedMesh = land;
            }
            ApplyMaterials(env);

            env.lastCenterlineLength = cl.Length;
            env.lastMinWidth = minW;
            env.lastMaxWidth = maxW;
            env.lastMinBendRadius = cl.MinRadius;
            env.lastWaterTriangles = TriangleCount(water);
            env.lastLandTriangles = TriangleCount(land);

            EditorUtility.SetDirty(water);
            EditorUtility.SetDirty(land);
            EditorUtility.SetDirty(env);
            AssetDatabase.SaveAssets();
            if (!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(env.gameObject.scene);

            Debug.Log($"[OmTouk] River regenerated in {sw.ElapsedMilliseconds} ms: centreline {cl.Length:F0} m, width {minW:F1}-{maxW:F1} m, min bend radius {cl.MinRadius:F0} m, water tris {env.lastWaterTriangles}, land tris {env.lastLandTriangles}.");
        }

        static int TriangleCount(Mesh m)
        {
            int c = 0;
            for (int i = 0; i < m.subMeshCount; i++) c += (int)(m.GetIndexCount(i) / 3);
            return c;
        }

        // ------------------------------------------------------------------ scene objects & assets

        static void EnsureChildren(RiverEnvironment env)
        {
            if (env.waterFilter == null) env.waterFilter = CreateMeshChild(env, "River_Water");
            if (env.landFilter == null) env.landFilter = CreateMeshChild(env, "Terrain_Land");
        }

        static void RemoveObsoleteHorizon(RiverEnvironment env)
        {
            Transform old = env.transform.Find("Terrain_Horizon");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(ObsoleteHorizonAssetPath) != null)
                AssetDatabase.DeleteAsset(ObsoleteHorizonAssetPath);
        }

        static MeshFilter CreateMeshChild(RiverEnvironment env, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(env.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
            return mf;
        }

        static void ApplyMaterials(RiverEnvironment env)
        {
            var wr = env.waterFilter.GetComponent<MeshRenderer>();
            wr.sharedMaterial = env.waterMaterial;
            wr.shadowCastingMode = ShadowCastingMode.Off;
            wr.receiveShadows = false;
            wr.lightProbeUsage = LightProbeUsage.Off;
            wr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var lr = env.landFilter.GetComponent<MeshRenderer>();
            lr.sharedMaterials = new[] { env.grassLightMaterial, env.grassDarkMaterial, env.sandMaterial, env.soilMaterial };
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = true;
            lr.lightProbeUsage = LightProbeUsage.Off;
            lr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            if (env.waterMaterial != null)
            {
                env.waterMaterial.SetFloat("_HalfWidth", env.riverWidth * 0.5f);
                EditorUtility.SetDirty(env.waterMaterial);
            }
        }

        static Mesh GetOrCreateMeshAsset(string name)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder))
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.Refresh();
            }
            string path = MeshFolder + "/" + name + ".asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                m = new Mesh { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.Clear();
            }
            return m;
        }

        // ------------------------------------------------------------------ water ribbon

        static void BuildWater(RiverEnvironment env, Centerline cl, Mesh mesh, out float minW, out float maxW)
        {
            // Tuck water slightly under the sloped end-caps and banks; no multi-kilometre extensions.
            float endOverlap = env.waterEdgeOverlap;
            float sideOverlap = env.waterEdgeOverlap + env.shorelineVariation + 0.5f;
            int cols = Mathf.Max(2, env.waterColumns);
            Vector2[] pts = cl.Points;
            int pc = pts.Length;
            int extra = endOverlap > 0f ? 1 : 0;
            int rows = pc + extra * 2;

            var rc = new Vector2[rows];
            var rs = new float[rows];
            int o = 0;
            if (extra == 1) { rc[o] = pts[0] - cl.StartDir * endOverlap; rs[o] = -endOverlap; o++; }
            for (int i = 0; i < pc; i++) { rc[o] = pts[i]; rs[o] = cl.Cumulative[i]; o++; }
            if (extra == 1) { rc[o] = pts[pc - 1] + cl.EndDir * endOverlap; rs[o] = cl.Length + endOverlap; }

            minW = float.MaxValue;
            maxW = float.MinValue;

            var verts = new List<Vector3>(rows * cols);
            var norms = new List<Vector3>(rows * cols);
            var uvs = new List<Vector2>(rows * cols);
            for (int r = 0; r < rows; r++)
            {
                int prev = Mathf.Max(r - 1, 0), next = Mathf.Min(r + 1, rows - 1);
                Vector2 t = (rc[next] - rc[prev]).normalized;
                Vector2 right = new Vector2(t.y, -t.x);

                float hwVisible = HalfWidthAt(env, rs[r], cl.Length);
                minW = Mathf.Min(minW, hwVisible * 2f);
                maxW = Mathf.Max(maxW, hwVisible * 2f);
                float hwMesh = hwVisible + sideOverlap;

                for (int c = 0; c < cols; c++)
                {
                    float off = Mathf.Lerp(-hwMesh, hwMesh, c / (float)(cols - 1));
                    Vector2 p = rc[r] + right * off;
                    verts.Add(new Vector3(p.x, env.waterLevel, p.y));
                    norms.Add(Vector3.up);
                    // uv.x = signed lateral offset (m), uv.y = local visible half-width (m)
                    uvs.Add(new Vector2(off, hwVisible));
                }
            }

            var tris = new List<int>((rows - 1) * (cols - 1) * 6);
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c, b = (r + 1) * cols + c, cc = (r + 1) * cols + c + 1, d = r * cols + c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(cc);
                    tris.Add(a); tris.Add(cc); tris.Add(d);
                }
            }

            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 1;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        // ------------------------------------------------------------------ compact river-following land + riverbanks

        struct Sample
        {
            public Vector3 pos;
            public float e;       // signed distance outward from shoreline (m)
            public float outerF;  // <= 0 inside compact terrain footprint, > 0 outside
        }

        sealed partial class LandBuilder
        {
            readonly RiverEnvironment env;
            readonly Centerline cl;
            readonly float x0, z0, coarse, fine;
            readonly int sub, nx, nz;
            readonly float seedOff;

            readonly Dictionary<long, Sample> cache = new Dictionary<long, Sample>();
            readonly Dictionary<long, float> heightOverrides = new Dictionary<long, float>();

            public LandBuilder(RiverEnvironment env, Centerline cl)
            {
                this.env = env;
                this.cl = cl;
                sub = Mathf.Max(1, env.fineSubdivisions);
                coarse = env.coarseCellSize;
                fine = coarse / sub;
                seedOff = 1000f + env.noiseSeed * 13.37f;

                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var p in cl.Points)
                {
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minZ = Mathf.Min(minZ, p.y); maxZ = Mathf.Max(maxZ, p.y);
                }
                float maxLat = 30f + env.terrainBaseWidth + env.terrainExtraWidth + 16f;
                float maxEnd = env.terrainEndExtension + 16f;
                x0 = Mathf.Floor((minX - maxLat) / coarse) * coarse;
                z0 = Mathf.Floor((minZ - maxEnd) / coarse) * coarse;
                nx = Mathf.CeilToInt((maxX + maxLat - x0) / coarse);
                nz = Mathf.CeilToInt((maxZ + maxEnd - z0) / coarse);
            }

            float BankProfile(float e, float bw)
            {
                float h = env.landHeight, depth = env.riverbedDepth;
                float slope0 = 2f * h / Mathf.Max(0.5f, bw);
                float toe = depth / slope0;
                if (e <= -toe) return -depth;
                if (e < 0f) return slope0 * e;
                if (e >= bw) return h;
                float t = e / bw;
                return h * t * (2f - t);
            }

            float Noise(float x, float z)
            {
                float s = env.noiseScale;
                float a = Mathf.PerlinNoise(x / s + seedOff, z / s + seedOff * 1.7f) * 2f - 1f;
                float b = Mathf.PerlinNoise(x / (s * 0.4f) + seedOff * 3.1f, z / (s * 0.4f) + 777f) * 2f - 1f;
                return a * 0.75f + b * 0.25f;
            }

            static float Pocket(float u, float center, float radius)
            {
                float d = (u - center) / radius;
                if (Mathf.Abs(d) >= 1f) return 0f;
                float c = Mathf.Cos(d * Mathf.PI * 0.5f);
                return c * c;
            }

            float OuterWidth(float s, float side)
            {
                float u = ProfileStation(env, s, cl.Length);
                // Gradual base undulation plus wider pockets for future village, farm and finish zones.
                float baseW = env.terrainBaseWidth + 3f * Mathf.Sin(u * Mathf.PI * 3f + side * 0.8f);
                float extra = 0f;
                if (side > 0f) extra = Mathf.Max(extra, Pocket(u, 0.24f, 0.16f)); // Village pocket (right)
                else           extra = Mathf.Max(extra, Pocket(u, 0.56f, 0.18f)); // Agricultural pocket (left)
                extra = Mathf.Max(extra, 0.75f * Pocket(u, 0.88f, 0.14f));      // Finish area (both sides)
                if (u > 1f)
                {
                    float extension = Mathf.Max(1f, cl.Length - env.originalProfileLength);
                    float v = (s - env.originalProfileLength) / extension;
                    extra = Mathf.Max(extra, side > 0f ? Pocket(v, 0.40f, 0.18f) : Pocket(v, 0.66f, 0.15f));
                    extra = Mathf.Max(extra, 0.75f * Pocket(v, 0.93f, 0.13f));
                }
                return baseW + env.terrainExtraWidth * extra;
            }

            static long Key(int i, int j) { return ((long)i << 32) | (uint)j; }

            Sample Raw(int i, int j)
            {
                long k = Key(i, j);
                if (cache.TryGetValue(k, out var smp)) return smp;

                float x = x0 + i * fine, z = z0 + j * fine;
                cl.Query(x, z, out float d, out float s, out float side);

                float hw = HalfWidthAt(env, s, cl.Length);
                float shoreOff = ShorelineOffsetAt(env, s, side, cl.Length);
                float eLat = d - (hw + shoreOff);

                // Close off the start and end of the river smoothly against the 30 m end-caps.
                float eEnd = Mathf.Max(-s, s - cl.Length);
                float e = Mathf.Max(eLat, eEnd);

                float bw = BankWidthAt(env, s, side);
                float h = BankProfile(e, bw);
                if (env.noiseAmplitude > 0f)
                {
                    float nf = Smooth01((e - (bw + 8f)) / 18f);
                    if (nf > 0f) h += Noise(x, z) * env.noiseAmplitude * nf;
                }

                float latOut = eLat - OuterWidth(s, side);
                float endOut = eEnd - env.terrainEndExtension;
                float outerF = (latOut > 0f && endOut > 0f)
                    ? Mathf.Sqrt(latOut * latOut + endOut * endOut)
                    : Mathf.Max(latOut, endOut);

                smp = new Sample
                {
                    pos = new Vector3(x, env.waterLevel + h, z),
                    e = e,
                    outerF = outerF
                };
                cache[k] = smp;
                return smp;
            }

            Sample Vertex(int i, int j)
            {
                Sample s = Raw(i, j);
                if (heightOverrides.TryGetValue(Key(i, j), out float h)) s.pos.y = h;
                return s;
            }

            bool[,] PrepareGrid()
            {
                // 1) Subdivide coarse cells near the river and banks; keep flat outer cells coarse.
                var split = new bool[nx, nz];
                float halfDiag = coarse * 0.7071f;
                float widestBank = env.landHeight / Mathf.Tan(
                    Mathf.Max(20f, env.bankSlopeAngle - env.bankSlopeVariation) * Mathf.Deg2Rad);
                float toe = env.riverbedDepth * widestBank / (2f * env.landHeight);
                for (int cj = 0; cj < nz; cj++)
                {
                    for (int ci = 0; ci < nx; ci++)
                    {
                        float cx = x0 + (ci + 0.5f) * coarse, cz = z0 + (cj + 0.5f) * coarse;
                        cl.Query(cx, cz, out float dc, out float s, out float side);
                        float hw = HalfWidthAt(env, s, cl.Length);
                        float bw = BankWidthAt(env, s, side);
                        float eEst = Mathf.Max(dc - hw, Mathf.Max(-s, s - cl.Length));
                        // Entirely flat submerged cells can keep the coarse grid.
                        bool flatBed = eEst + halfDiag + env.shorelineVariation < -toe - 2f;
                        split[ci, cj] = !flatBed && eEst - halfDiag < bw + env.fineBandWidth;
                    }
                }

                // 2) Snap fine edge vertices along coarse-to-fine borders so there are no T-junction cracks.
                for (int cj = 0; cj < nz; cj++)
                {
                    for (int ci = 0; ci < nx; ci++)
                    {
                        if (split[ci, cj]) continue;
                        int i0 = ci * sub, j0 = cj * sub, i1 = i0 + sub, j1 = j0 + sub;
                        for (int k = 1; k < sub; k++)
                        {
                            float t = k / (float)sub;
                            heightOverrides[Key(i0 + k, j0)] = Mathf.Lerp(Raw(i0, j0).pos.y, Raw(i1, j0).pos.y, t);
                            heightOverrides[Key(i0 + k, j1)] = Mathf.Lerp(Raw(i0, j1).pos.y, Raw(i1, j1).pos.y, t);
                            heightOverrides[Key(i0, j0 + k)] = Mathf.Lerp(Raw(i0, j0).pos.y, Raw(i0, j1).pos.y, t);
                            heightOverrides[Key(i1, j0 + k)] = Mathf.Lerp(Raw(i1, j0).pos.y, Raw(i1, j1).pos.y, t);
                        }
                    }
                }

                return split;
            }

            public void Build(Mesh mesh)
            {
                var split = PrepareGrid();
                // 3) Emit clipped flat-shaded triangles and a clean boundary skirt.
                var verts = new List<Vector3>(150000);
                var subTris = new List<int>[4];
                for (int s = 0; s < 4; s++) subTris[s] = new List<int>(40000);

                for (int cj = 0; cj < nz; cj++)
                {
                    for (int ci = 0; ci < nx; ci++)
                    {
                        if (split[ci, cj])
                        {
                            for (int fj = 0; fj < sub; fj++)
                                for (int fi = 0; fi < sub; fi++)
                                    EmitCell(verts, subTris, ci * sub + fi, cj * sub + fj, 1);
                        }
                        else
                        {
                            EmitCell(verts, subTris, ci * sub, cj * sub, sub);
                        }
                    }
                }

                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(verts);
                mesh.subMeshCount = 4;
                for (int s = 0; s < 4; s++) mesh.SetTriangles(subTris[s], s);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }

            void EmitCell(List<Vector3> verts, List<int>[] subTris, int i0, int j0, int step)
            {
                int i1 = i0 + step, j1 = j0 + step;
                Sample s00 = Vertex(i0, j0), s10 = Vertex(i1, j0), s11 = Vertex(i1, j1), s01 = Vertex(i0, j1);
                if (s00.outerF > 0f && s10.outerF > 0f && s11.outerF > 0f && s01.outerF > 0f) return;

                // Contour-aligned diagonal: split along the diagonal with smaller distance change to avoid sawtooth banks.
                bool diag = Mathf.Abs(s00.e - s11.e) <= Mathf.Abs(s10.e - s01.e);
                if (diag)
                {
                    ClipAndEmitTri(verts, subTris, s00, s01, s11);
                    ClipAndEmitTri(verts, subTris, s00, s11, s10);
                }
                else
                {
                    ClipAndEmitTri(verts, subTris, s00, s01, s10);
                    ClipAndEmitTri(verts, subTris, s01, s11, s10);
                }
            }

            void ClipAndEmitTri(List<Vector3> verts, List<int>[] subTris, Sample a, Sample b, Sample c)
            {
                bool ia = a.outerF <= 0f, ib = b.outerF <= 0f, ic = c.outerF <= 0f;
                int inside = (ia ? 1 : 0) + (ib ? 1 : 0) + (ic ? 1 : 0);
                if (inside == 0) return;
                if (inside == 3)
                {
                    SplitByContourAndEmit(verts, subTris, a, b, c);
                    return;
                }

                // Rotate so v0 is the lone inside (inside==1) or lone outside (inside==2) vertex, preserving winding.
                Sample v0, v1, v2;
                if ((inside == 1 && ia) || (inside == 2 && !ia)) { v0 = a; v1 = b; v2 = c; }
                else if ((inside == 1 && ib) || (inside == 2 && !ib)) { v0 = b; v1 = c; v2 = a; }
                else { v0 = c; v1 = a; v2 = b; }

                Sample m01 = LerpBoundary(v0, v1);
                Sample m02 = LerpBoundary(v0, v2);

                if (inside == 1)
                {
                    SplitByContourAndEmit(verts, subTris, v0, m01, m02);
                    EmitSkirt(verts, subTris, m01.pos, m02.pos);
                }
                else
                {
                    SplitByContourAndEmit(verts, subTris, m01, v1, v2);
                    SplitByContourAndEmit(verts, subTris, m01, v2, m02);
                    EmitSkirt(verts, subTris, m02.pos, m01.pos);
                }
            }

            void SplitByContourAndEmit(List<Vector3> verts, List<int>[] subTris, Sample a, Sample b, Sample c)
            {
                // Split along the sand->soil and soil->grass contour thresholds so bank material transitions are smooth.
                float t1 = env.sandWidth;
                float t2 = env.sandWidth + env.soilWidth;
                SplitOnce(verts, subTris, a, b, c, t1, t2, 0);
            }

            void SplitOnce(List<Vector3> verts, List<int>[] subTris, Sample a, Sample b, Sample c, float t1, float t2, int stage)
            {
                if (stage == 0)
                {
                    if (CrossesThreshold(a, b, c, t1, out var s0, out var s1, out var s2, out var m01, out var m02))
                    {
                        SplitOnce(verts, subTris, s0, m01, m02, t1, t2, 1);
                        SplitOnce(verts, subTris, m01, s1, s2, t1, t2, 1);
                        SplitOnce(verts, subTris, m01, s2, m02, t1, t2, 1);
                        return;
                    }
                    stage = 1;
                }
                if (stage == 1)
                {
                    if (CrossesThreshold(a, b, c, t2, out var s0, out var s1, out var s2, out var m01, out var m02))
                    {
                        EmitTri(verts, subTris, s0.pos, m01.pos, m02.pos, (s0.e + m01.e + m02.e) / 3f);
                        EmitTri(verts, subTris, m01.pos, s1.pos, s2.pos, (m01.e + s1.e + s2.e) / 3f);
                        EmitTri(verts, subTris, m01.pos, s2.pos, m02.pos, (m01.e + s2.e + m02.e) / 3f);
                        return;
                    }
                }
                EmitTri(verts, subTris, a.pos, b.pos, c.pos, (a.e + b.e + c.e) / 3f);
            }

            static bool CrossesThreshold(Sample a, Sample b, Sample c, float th,
                out Sample v0, out Sample v1, out Sample v2, out Sample m01, out Sample m02)
            {
                bool ba = a.e < th, bb = b.e < th, bc = c.e < th;
                int cnt = (ba ? 1 : 0) + (bb ? 1 : 0) + (bc ? 1 : 0);
                if (cnt == 0 || cnt == 3)
                {
                    v0 = v1 = v2 = m01 = m02 = default;
                    return false;
                }
                if ((cnt == 1 && ba) || (cnt == 2 && !ba)) { v0 = a; v1 = b; v2 = c; }
                else if ((cnt == 1 && bb) || (cnt == 2 && !bb)) { v0 = b; v1 = c; v2 = a; }
                else { v0 = c; v1 = a; v2 = b; }

                m01 = LerpE(v0, v1, th);
                m02 = LerpE(v0, v2, th);
                return (v0.pos - m01.pos).sqrMagnitude > 1e-6f && (v0.pos - m02.pos).sqrMagnitude > 1e-6f && (m01.pos - m02.pos).sqrMagnitude > 1e-6f;
            }

            static Sample LerpE(Sample a, Sample b, float th)
            {
                float den = b.e - a.e;
                float t = Mathf.Abs(den) > 1e-6f ? Mathf.Clamp01((th - a.e) / den) : 0.5f;
                return new Sample
                {
                    pos = Vector3.Lerp(a.pos, b.pos, t),
                    e = th,
                    outerF = Mathf.Lerp(a.outerF, b.outerF, t)
                };
            }

            static Sample LerpBoundary(Sample a, Sample b)
            {
                float den = a.outerF - b.outerF;
                float t = Mathf.Abs(den) > 1e-6f ? Mathf.Clamp01(a.outerF / den) : 0.5f;
                return new Sample
                {
                    pos = Vector3.Lerp(a.pos, b.pos, t),
                    e = Mathf.Lerp(a.e, b.e, t),
                    outerF = 0f
                };
            }

            void EmitTri(List<Vector3> verts, List<int>[] subTris, Vector3 a, Vector3 b, Vector3 c, float eMean)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-6f) return;
                Vector3 centroid = (a + b + c) / 3f;
                int sm = Classify(centroid.x, centroid.z, eMean);
                int n = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                subTris[sm].Add(n); subTris[sm].Add(n + 1); subTris[sm].Add(n + 2);
            }

            void EmitSkirt(List<Vector3> verts, List<int>[] subTris, Vector3 p0, Vector3 p1)
            {
                float bottomY = env.waterLevel - env.riverbedDepth;
                Vector3 b0 = new Vector3(p0.x, bottomY, p0.z);
                Vector3 b1 = new Vector3(p1.x, bottomY, p1.z);
                int n = verts.Count;
                verts.Add(p0); verts.Add(b0); verts.Add(b1);
                verts.Add(p0); verts.Add(b1); verts.Add(p1);
                for (int k = 0; k < 6; k++) subTris[SubSoil].Add(n + k);
            }

            int Classify(float x, float z, float eMean)
            {
                if (eMean < env.sandWidth) return SubSand;
                if (eMean < env.sandWidth + env.soilWidth) return SubSoil;
                return ClassifyGrass(x, z);
            }

            int ClassifyGrass(float x, float z)
            {
                float p = Mathf.PerlinNoise(x / env.grassPatchScale + seedOff + 500f, z / env.grassPatchScale + seedOff * 0.5f + 500f);
                return p > 0.54f ? SubGrassDark : SubGrassLight;
            }
        }

        static void BuildLand(RiverEnvironment env, Centerline cl, Mesh mesh)
        {
            var lb = new LandBuilder(env, cl);
            lb.Build(mesh);
        }
    }
}
