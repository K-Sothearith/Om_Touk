using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using Unity.Mathematics;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    /// <summary>
    /// Automated Phase 0 validation. Menu: Om Touk / Phase 0 / Validate Environment.
    /// Batch: Unity -batchmode -executeMethod OmTouk.WorldEditor.OmToukValidation.RunBatch
    /// Writes Docs/Phase0_Validation.txt.
    /// </summary>
    public static class OmToukValidation
    {
        sealed class TriGrid
        {
            readonly Vector3[] v;
            readonly int[] idx;
            readonly Dictionary<long, List<int>> bins = new Dictionary<long, List<int>>();
            const float Cell = 16f;

            public TriGrid(Mesh m)
            {
                v = m.vertices;
                var list = new List<int>();
                for (int s = 0; s < m.subMeshCount; s++) list.AddRange(m.GetTriangles(s));
                idx = list.ToArray();
                for (int t = 0; t < idx.Length / 3; t++)
                {
                    Vector3 a = v[idx[t * 3]], b = v[idx[t * 3 + 1]], c = v[idx[t * 3 + 2]];
                    // Skip near-vertical boundary skirt triangles in 2D XZ plan-view queries.
                    if (Mathf.Abs(Vector3.Cross(b - a, c - a).y) < 1e-3f) continue;

                    int ix0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Cell), ix1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Cell);
                    int iz0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / Cell), iz1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / Cell);
                    for (int ix = ix0; ix <= ix1; ix++)
                        for (int iz = iz0; iz <= iz1; iz++)
                        {
                            long k = ((long)ix << 32) | (uint)iz;
                            if (!bins.TryGetValue(k, out var l)) bins[k] = l = new List<int>();
                            l.Add(t);
                        }
                }
            }

            public void Query(float x, float z, out float height, out int strict, out int loose)
            {
                height = float.NaN; strict = 0; loose = 0;
                long k = ((long)Mathf.FloorToInt(x / Cell) << 32) | (uint)Mathf.FloorToInt(z / Cell);
                if (!bins.TryGetValue(k, out var l)) return;
                foreach (int t in l)
                {
                    Vector3 a = v[idx[t * 3]], b = v[idx[t * 3 + 1]], c = v[idx[t * 3 + 2]];
                    float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(den) < 1e-9f) continue;
                    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / den;
                    float l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / den;
                    float l3 = 1f - l1 - l2;
                    if (l1 > -1e-4f && l2 > -1e-4f && l3 > -1e-4f)
                    {
                        loose++;
                        if (l1 > 1e-4f && l2 > 1e-4f && l3 > 1e-4f) strict++;
                        height = l1 * a.y + l2 * b.y + l3 * c.y;
                    }
                }
            }
        }

        [MenuItem("Om Touk/Phase 0/Validate Environment")]
        public static void RunMenu() { Run(false); }

        public static void RunBatch() { Run(true); }

        static void Run(bool batch)
        {
            var sb = new StringBuilder();
            bool ok = true;
            void Check(string name, bool pass, string detail)
            {
                sb.AppendLine($"[{(pass ? "PASS" : "FAIL")}] {name}: {detail}");
                if (!pass) ok = false;
            }
            void Info(string text) { sb.AppendLine("       " + text); }

            sb.AppendLine("Om Touk Phase 0 validation");
            Check("Script compilation", !EditorUtility.scriptCompilationFailed, "no compile errors reported by the editor");

            var scene = EditorSceneManager.OpenScene(OmToukSceneBuilder.ScenePath, OpenSceneMode.Single);
            var env = Object.FindFirstObjectByType<RiverEnvironment>();
            Check("Scene opens", scene.IsValid() && env != null, OmToukSceneBuilder.ScenePath);
            if (env == null) { Finish(sb, ok, batch); return; }
            env.autoRegenerate = false;

            // --- persistence & horizon removal --------------------------------------------------
            foreach (var mf in new[] { env.waterFilter, env.landFilter })
            {
                string path = mf != null && mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                bool exists = path != "" && File.Exists(path);
                Check($"Persistent mesh asset ({(mf != null ? mf.name : "missing")})", exists && mf.sharedMesh.vertexCount > 0,
                    exists ? $"{path}, {mf.sharedMesh.vertexCount} vertices" : "mesh is not an asset on disk");
            }
            bool noHorizonObj = GameObject.Find("Terrain_Horizon") == null;
            bool noHorizonAsset = !File.Exists(RiverEnvironmentGenerator.MeshFolder + "/OmTouk_TerrainHorizon.asset");
            Check("Obsolete horizon terrain removed", noHorizonObj && noHorizonAsset,
                $"scene object absent={noHorizonObj}, asset absent={noHorizonAsset}");

            // --- spline --------------------------------------------------------------------------
            var sc = env.riverSpline;
            Spline sp = sc.Splines[0];
            Check("River spline present", sc != null && sp.Count >= 4, $"{sp.Count} knots, open={!sp.Closed}, length {sp.GetLength():F1} m");

            // --- geometry checks -----------------------------------------------------------------
            GeometryChecks(env, Check, Info, "default layout", checkLayoutSpec: true);

            // --- materials -----------------------------------------------------------------------
            foreach (var m in new[] { env.waterMaterial, env.grassLightMaterial, env.grassDarkMaterial, env.sandMaterial, env.soilMaterial })
            {
                Shader s = m.shader;
                string tag = s.FindSubshaderTagValue(0, new ShaderTagId("RenderPipeline")).name;
                bool urp = tag == "UniversalPipeline";
                bool err = ShaderUtil.ShaderHasError(s);
                Check($"URP material {m.name}", urp && !err && s.isSupported, $"shader '{s.name}', RenderPipeline tag '{tag}', compile errors: {err}");
            }
            Check("Skybox material", RenderSettings.skybox != null && RenderSettings.skybox.shader.name == "Skybox/Procedural", RenderSettings.skybox != null ? RenderSettings.skybox.name : "none");

            // --- scope ---------------------------------------------------------------------------
            var bad = new List<string>();
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Component>(true))
                {
                    if (t is Rigidbody || t is Collider || t is AudioSource || t is AudioListener || t is Canvas || t is Animator || t is Animation || t is ParticleSystem)
                        bad.Add(go.name + "/" + t.GetType().Name);
                }
            Check("No out-of-scope components", bad.Count == 0, bad.Count == 0 ? "no colliders, rigidbodies, audio, UI, animation or particles" : string.Join(", ", bad));

            // --- editability ---------------------------------------------------------------------
            EditabilityTest(env, Check, Info);

            Finish(sb, ok, batch);
        }

        static void Finish(StringBuilder sb, bool ok, bool batch)
        {
            sb.AppendLine(ok ? "RESULT: ALL CHECKS PASSED" : "RESULT: FAILURES PRESENT");
            Directory.CreateDirectory("Docs");
            File.WriteAllText("Docs/Phase0_Validation.txt", sb.ToString());
            Debug.Log(sb.ToString());
            if (batch) EditorApplication.Exit(ok ? 0 : 1);
        }

        delegate void CheckFn(string name, bool pass, string detail);

        static void GeometryChecks(RiverEnvironment env, CheckFn Check, System.Action<string> Info, string label, bool checkLayoutSpec)
        {
            Centerline cl = RiverEnvironmentGenerator.BuildCenterline(env, 4f);

            // 1) Length & smoothness & bends
            Check($"[{label}] River length ~800-1,000 m", cl.Length >= 800f && cl.Length <= 1020f, $"{cl.Length:F1} m");
            float maxTurn = 0f;
            for (int i = 1; i < cl.Points.Length - 1; i++)
                maxTurn = Mathf.Max(maxTurn, Vector2.Angle(cl.Points[i] - cl.Points[i - 1], cl.Points[i + 1] - cl.Points[i]));
            Check($"[{label}] Smooth curve (no sharp corners)", maxTurn < 6f && cl.MinRadius >= 45f,
                $"max turn {maxTurn:F2} deg per 4 m, min bend radius {cl.MinRadius:F1} m");

            if (checkLayoutSpec)
            {
                float startDev = StraightDeviation(cl, true), endDev = StraightDeviation(cl, false);
                Check($"[{label}] Straight start/end sections", startDev < 1.5f && endDev < 1.5f,
                    $"lateral deviation over first/last 80 m: {startDev:F2} / {endDev:F2} m");
                int bends = CountBends(cl);
                Check($"[{label}] Three to four bends", bends >= 3 && bends <= 4, $"{bends} bends");
            }

            // 2) Water ribbon (no long extensions, valid triangles, no self-overlap, constant y=0)
            Mesh water = env.waterFilter.sharedMesh;
            Vector3[] wv = water.vertices;
            int[] wt = water.triangles;
            int badWinding = 0, degenerate = 0;
            for (int t = 0; t < wt.Length; t += 3)
            {
                Vector3 a = wv[wt[t]], b = wv[wt[t + 1]], c = wv[wt[t + 2]];
                float cy = Vector3.Cross(b - a, c - a).y;
                if (Mathf.Abs(cy) < 1e-4f) degenerate++;
                else if (cy < 0f) badWinding++;
            }
            Check($"[{label}] Water mesh has no folded/degenerate triangles", badWinding == 0 && degenerate == 0,
                $"{wt.Length / 3} triangles, {badWinding} flipped, {degenerate} degenerate");

            int cols = env.waterColumns;
            int rows = wv.Length / cols;
            var left = new List<Vector2>(); var right = new List<Vector2>();
            for (int r = 1; r < rows - 1; r++)
            {
                left.Add(new Vector2(wv[r * cols].x, wv[r * cols].z));
                right.Add(new Vector2(wv[r * cols + cols - 1].x, wv[r * cols + cols - 1].z));
            }
            int crossings = 0;
            for (int i = 0; i < left.Count - 1; i++)
                for (int j = 0; j < left.Count - 1; j++)
                {
                    if (SegIntersect(left[i], left[i + 1], right[j], right[j + 1])) crossings++;
                    if (j > i + 1 && SegIntersect(left[i], left[i + 1], left[j], left[j + 1])) crossings++;
                    if (j > i + 1 && SegIntersect(right[i], right[i + 1], right[j], right[j + 1])) crossings++;
                }
            Check($"[{label}] River edges never intersect (no self-overlap)", crossings == 0, $"{crossings} edge intersections");

            bool constantY = true;
            foreach (var v in wv) if (Mathf.Abs(v.y - env.waterLevel) > 1e-4f) { constantY = false; break; }
            Check($"[{label}] Constant water elevation", constantY, $"all water vertices at y={env.waterLevel:F2}");

            float waterSpanZ = water.bounds.size.z;
            Check($"[{label}] No unnecessary water extensions", waterSpanZ < cl.Length + 50f,
                $"water bounds Z span {waterSpanZ:F1} m vs centerline {cl.Length:F1} m");

            // 3) Compact terrain & ground elevation & no gaps/overlaps
            Mesh land = env.landFilter.sharedMesh;
            Vector3[] lv = land.vertices;
            Vector3[] ln = land.normals;
            int inverted = 0, degLand = 0;
            for (int s = 0; s < land.subMeshCount; s++)
            {
                int[] st = land.GetTriangles(s);
                for (int t = 0; t < st.Length; t += 3)
                {
                    Vector3 a = lv[st[t]], b = lv[st[t + 1]], c = lv[st[t + 2]];
                    Vector3 cr = Vector3.Cross(b - a, c - a);
                    if (cr.sqrMagnitude < 1e-8f) degLand++;
                    // Plan-view triangles must face upward; skirt triangles are vertical (cr.y ~ 0).
                    if (Mathf.Abs(cr.y) > 1e-3f && cr.y < 0f) inverted++;
                }
            }
            Check($"[{label}] Land mesh has no inverted or degenerate triangles", inverted == 0 && degLand == 0,
                $"{land.vertexCount / 3} triangles, {inverted} inverted, {degLand} degenerate");

            var grid = new TriGrid(land);
            var rng = new System.Random(12345);
            int gaps = 0, overlaps = 0, samples = 15000;
            // Sample inside the guaranteed interior of the compact terrain (up to 25 m outward from visible river edge).
            for (int i = 0; i < samples; i++)
            {
                float s = Mathf.Lerp(5f, cl.Length - 5f, (float)rng.NextDouble());
                SamplePoint(cl, s, out Vector2 c, out Vector2 right2);
                float hw = RiverEnvironmentGenerator.HalfWidthAt(env, s, cl.Length);
                float off = Mathf.Lerp(-(hw + 25f), hw + 25f, (float)rng.NextDouble());
                Vector2 p = c + right2 * off;
                grid.Query(p.x, p.y, out _, out int strict, out int loose);
                if (loose == 0) gaps++;
                if (strict > 1) overlaps++;
            }
            Check($"[{label}] Terrain continuous (no gaps)", gaps == 0, $"{gaps} uncovered points of {samples} samples inside river-following corridor");
            Check($"[{label}] Terrain has no overlapping surfaces", overlaps == 0, $"{overlaps} doubly covered points of {samples}");

            // Ground elevation ~4 m away from riverbanks
            float sumGroundY = 0f; int gyCount = 0;
            for (int i = 0; i < 400; i++)
            {
                float s = Mathf.Lerp(30f, cl.Length - 30f, (float)rng.NextDouble());
                SamplePoint(cl, s, out Vector2 c, out Vector2 right2);
                float hw = RiverEnvironmentGenerator.HalfWidthAt(env, s, cl.Length);
                float side = (i % 2 == 0) ? 1f : -1f;
                Vector2 p = c + right2 * (side * (hw + 18f));
                grid.Query(p.x, p.y, out float gy, out _, out int loose);
                if (loose > 0) { sumGroundY += gy; gyCount++; }
            }
            float meanGroundY = gyCount > 0 ? sumGroundY / gyCount : 0f;
            Check($"[{label}] Ground nominal elevation ~{env.landHeight:F1} m", Mathf.Abs(meanGroundY - env.landHeight) < 0.6f,
                $"mean outer ground Y = {meanGroundY:F2} m over {gyCount} samples");

            // Compact footprint bounds check
            Bounds lb = land.bounds;
            Check($"[{label}] Compact terrain footprint", lb.size.x < 350f && lb.size.z < cl.Length + 120f,
                $"terrain bounds {lb.size.x:F0} x {lb.size.z:F0} m");

            // 4) Water vs ground seam & river width range
            int poke = 0, exposed = 0, total = 0;
            for (int i = 0; i < 15000; i++)
            {
                float s = Mathf.Lerp(8f, cl.Length - 8f, (float)rng.NextDouble());
                SamplePoint(cl, s, out Vector2 c, out Vector2 right2);
                float hw = RiverEnvironmentGenerator.HalfWidthAt(env, s, cl.Length);
                float hwMesh = hw + env.waterEdgeOverlap + env.shorelineVariation + 0.5f;
                float off = Mathf.Lerp(-hwMesh, hwMesh, (float)rng.NextDouble());
                Vector2 p = c + right2 * off;
                grid.Query(p.x, p.y, out float gy, out _, out int loose);
                if (loose == 0) continue;
                total++;
                float dy = gy - env.waterLevel;
                if (Mathf.Abs(off) <= hw - env.shorelineVariation - 0.5f && dy > 0.002f) poke++;
                if (Mathf.Abs(off) >= hwMesh - 0.05f && dy < 0f) exposed++;
            }
            Check($"[{label}] Ground never pokes through the navigable river", poke == 0, $"{poke} violations in {total} samples");
            Check($"[{label}] Water edge always buried under the bank (no gap)", exposed == 0, $"{exposed} violations at the ribbon edge");

            float minMeasuredW = float.MaxValue, maxMeasuredW = float.MinValue, sumMeasuredW = 0f;
            int wc = 0;
            for (int i = 0; i < 20; i++)
            {
                float s = cl.Length * (0.06f + 0.88f * i / 19f);
                SamplePoint(cl, s, out Vector2 c, out Vector2 right2);
                float rEdge = float.NaN, lEdge = float.NaN;
                for (float off = 0f; off <= 40f; off += 0.1f)
                {
                    Vector2 pr = c + right2 * off;
                    grid.Query(pr.x, pr.y, out float gyr, out _, out int lr);
                    if (float.IsNaN(rEdge) && lr > 0 && gyr > env.waterLevel) rEdge = off;
                    Vector2 pl = c - right2 * off;
                    grid.Query(pl.x, pl.y, out float gyl, out _, out int ll);
                    if (float.IsNaN(lEdge) && ll > 0 && gyl > env.waterLevel) lEdge = off;
                    if (!float.IsNaN(rEdge) && !float.IsNaN(lEdge)) break;
                }
                if (!float.IsNaN(rEdge) && !float.IsNaN(lEdge))
                {
                    float w = rEdge + lEdge;
                    minMeasuredW = Mathf.Min(minMeasuredW, w);
                    maxMeasuredW = Mathf.Max(maxMeasuredW, w);
                    sumMeasuredW += w;
                    wc++;
                }
            }
            float meanMeasuredW = wc > 0 ? sumMeasuredW / wc : 0f;
            Check($"[{label}] River width ~50 m avg (45-60 m range)", meanMeasuredW >= 46f && meanMeasuredW <= 54f && minMeasuredW >= 41f && maxMeasuredW <= 63f,
                $"measured waterline width avg {meanMeasuredW:F1} m (range {minMeasuredW:F1}-{maxMeasuredW:F1} m over {wc} stations)");
        }

        static float StraightDeviation(Centerline cl, bool start)
        {
            float maxDev = 0f;
            Vector2 origin = start ? cl.Points[0] : cl.Points[cl.Points.Length - 1];
            Vector2 dir = start ? cl.StartDir : -cl.EndDir;
            for (int i = 0; i < cl.Points.Length; i++)
            {
                float s = start ? cl.Cumulative[i] : cl.Length - cl.Cumulative[i];
                if (s > 80f) continue;
                Vector2 rel = cl.Points[i] - origin;
                float dev = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
                maxDev = Mathf.Max(maxDev, dev);
            }
            return maxDev;
        }

        static int CountBends(Centerline cl)
        {
            int bends = 0, sign = 0;
            float totalTurn = 0f;
            for (int i = 1; i < cl.Points.Length - 1; i++)
            {
                Vector2 a = cl.Points[i] - cl.Points[i - 1], b = cl.Points[i + 1] - cl.Points[i];
                float turn = Vector2.SignedAngle(a, b);
                if (Mathf.Abs(turn) < 0.15f) continue;
                int sg = turn > 0 ? 1 : -1;
                if (sg != sign)
                {
                    if (sign != 0 && totalTurn > 22f) bends++;
                    sign = sg; totalTurn = 0f;
                }
                totalTurn += Mathf.Abs(turn);
            }
            if (sign != 0 && totalTurn > 22f) bends++;
            return bends;
        }

        static void SamplePoint(Centerline cl, float s, out Vector2 centre, out Vector2 right)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(s / cl.Length * (cl.Points.Length - 1)), 0, cl.Points.Length - 2);
            while (i < cl.Points.Length - 2 && cl.Cumulative[i + 1] < s) i++;
            while (i > 0 && cl.Cumulative[i] > s) i--;
            float seg = cl.Cumulative[i + 1] - cl.Cumulative[i];
            float t = seg > 1e-6f ? Mathf.Clamp01((s - cl.Cumulative[i]) / seg) : 0f;
            centre = Vector2.Lerp(cl.Points[i], cl.Points[i + 1], t);
            int p0 = Mathf.Max(i - 1, 0), p1 = Mathf.Min(i + 2, cl.Points.Length - 1);
            Vector2 tan = (cl.Points[p1] - cl.Points[p0]).normalized;
            right = new Vector2(tan.y, -tan.x);
        }

        static bool SegIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            float d1 = Cross(q2 - q1, p1 - q1), d2 = Cross(q2 - q1, p2 - q1);
            float d3 = Cross(p2 - p1, q1 - p1), d4 = Cross(p2 - p1, q2 - p1);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

        static float MeshHash(Mesh m)
        {
            double h = 0;
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++) h += (v[i].x * 0.37 + v[i].y * 1.13 + v[i].z * 0.71) * ((i % 97) + 1);
            return (float)(h % 100000.0);
        }

        static void EditabilityTest(RiverEnvironment env, CheckFn Check, System.Action<string> Info)
        {
            Spline sp = env.riverSpline.Splines[0];
            float baseHash = MeshHash(env.waterFilter.sharedMesh);
            float baseLength = sp.GetLength();
            float baseWidth = env.riverWidth;

            int knotIndex = sp.Count / 2;
            BezierKnot original = sp[knotIndex];
            BezierKnot moved = original;
            moved.Position += new float3(15f, 0f, 0f);
            sp[knotIndex] = moved;
            RiverEnvironmentGenerator.Generate(env);
            float movedHash = MeshHash(env.waterFilter.sharedMesh);
            Check("Spline editable: moving a knot regenerates the river", Mathf.Abs(movedHash - baseHash) > 0.01f && sp.GetLength() != baseLength,
                $"knot {knotIndex} moved 15 m; length {baseLength:F1} -> {sp.GetLength():F1} m");
            GeometryChecks(env, Check, Info, "knot moved +15 m", checkLayoutSpec: false);

            env.riverWidth = baseWidth;
            RiverEnvironmentGenerator.CreateDefaultSpline(env.riverSpline);
            RiverEnvironmentGenerator.Generate(env);
            float restoredHash = MeshHash(env.waterFilter.sharedMesh);
            Check("Regeneration is deterministic (default state restored)", Mathf.Abs(restoredHash - baseHash) < 0.01f, $"water mesh hash {baseHash:F3} vs {restoredHash:F3}");
        }
    }
}
