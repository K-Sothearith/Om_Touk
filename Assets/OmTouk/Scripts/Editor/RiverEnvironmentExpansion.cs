using System.Collections.Generic;
using UnityEngine;
using OmTouk.World;

namespace OmTouk.WorldEditor
{
    public static partial class RiverEnvironmentGenerator
    {
        internal static IEnumerable<Mesh> BuildExpansion(RiverEnvironment env, Centerline course, float reach)
        {
            return new LandBuilder(env, course).BuildExpansion(reach);
        }

        sealed partial class LandBuilder
        {
            // All tile borders use the original coarse grid. Background interiors use
            // larger cells with fans along the perimeter to meet adjacent tiles exactly.
            const int TileCells = 32;
            const int DistantStep = 4;
            const float ReliefStart = 200f;
            const float ReliefFull = 580f;

            public IEnumerable<Mesh> BuildExpansion(float reach)
            {
                bool[,] split = PrepareGrid();
                float tileSize = coarse * TileCells;
                float tileRadius = tileSize * Mathf.Sqrt(0.5f);
                Vector2 min = cl.Points[0], max = min;
                foreach (Vector2 point in cl.Points)
                {
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                int firstX = Mathf.FloorToInt((min.x - reach - x0) / tileSize);
                int lastX = Mathf.FloorToInt((max.x + reach - x0) / tileSize);
                int firstZ = Mathf.FloorToInt((min.y - reach - z0) / tileSize);
                int lastZ = Mathf.FloorToInt((max.y + reach - z0) / tileSize);

                for (int z = firstZ; z <= lastZ; z++)
                for (int x = firstX; x <= lastX; x++)
                {
                    cl.Query(x0 + (x + 0.5f) * tileSize, z0 + (z + 0.5f) * tileSize,
                        out float distance, out _, out _);
                    if (distance > reach + tileRadius) continue;

                    var vertices = new List<Vector3>();
                    var indices = new[] { new List<int>(), new List<int>() };
                    var vertexIds = new Dictionary<Vector3, int>();
                    int step = distance - tileRadius < ReliefStart ? 1 : DistantStep;

                    for (int row = 0; row < TileCells; row += step)
                    for (int col = 0; col < TileCells; col += step)
                    {
                        int i = (x * TileCells + col) * sub;
                        int j = (z * TileCells + row) * sub;
                        if (step > 1)
                        {
                            DistantCell(i, j, col, row);
                            continue;
                        }

                        int ci = i / sub, cj = j / sub;
                        bool fineCell = ci >= 0 && ci < nx && cj >= 0 && cj < nz && split[ci, cj];
                        int stride = fineCell ? 1 : sub;
                        for (int dz = 0; dz < sub; dz += stride)
                        for (int dx = 0; dx < sub; dx += stride)
                            ClippedCell(i + dx, j + dz, stride);
                    }

                    if (vertices.Count == 0) continue;
                    var mesh = new Mesh { name = $"Land {x:D2} {z:D2}" };
                    mesh.SetVertices(vertices);
                    mesh.subMeshCount = 2;
                    for (int material = 0; material < indices.Length; material++)
                        mesh.SetTriangles(indices[material], material);
                    // Relief uses world-space gradients so normals agree even between tiles.
                    var normals = new List<Vector3>(vertices.Count);
                    foreach (Vector3 point in vertices)
                    {
                        float dx = Relief(point.x + 1f, point.z) - Relief(point.x - 1f, point.z);
                        float dz = Relief(point.x, point.z + 1f) - Relief(point.x, point.z - 1f);
                        normals.Add(new Vector3(-dx, 2f, -dz).normalized);
                    }
                    mesh.SetNormals(normals);
                    yield return mesh;

                    void ClippedCell(int i, int j, int stride)
                    {
                        Sample a = Vertex(i, j), b = Vertex(i, j + stride);
                        Sample c = Vertex(i + stride, j + stride), d = Vertex(i + stride, j);
                        // Match the original cell diagonal and clip its complementary polygon.
                        if (Mathf.Abs(a.e - c.e) <= Mathf.Abs(d.e - b.e))
                        {
                            Clip(a, b, c);
                            Clip(a, c, d);
                        }
                        else
                        {
                            Clip(a, b, d);
                            Clip(b, c, d);
                        }
                    }

                    void Clip(Sample a, Sample b, Sample c)
                    {
                        bool ia = a.outerF <= 0f, ib = b.outerF <= 0f, ic = c.outerF <= 0f;
                        int inside = (ia ? 1 : 0) + (ib ? 1 : 0) + (ic ? 1 : 0);
                        if (inside == 3) return;
                        if (inside == 0)
                        {
                            Triangle(a.pos, b.pos, c.pos);
                            return;
                        }

                        bool loneInside = inside == 1;
                        if (ib == loneInside) (a, b, c) = (b, c, a);
                        else if (ic == loneInside) (a, b, c) = (c, a, b);
                        Vector3 ab = LerpBoundary(a, b).pos, ac = LerpBoundary(a, c).pos;
                        // Relief is zero at this boundary, so these are the original skirt's top vertices.
                        if (loneInside)
                        {
                            Triangle(ab, b.pos, c.pos);
                            Triangle(ab, c.pos, ac);
                        }
                        else Triangle(a.pos, ab, ac);
                    }

                    void DistantCell(int i, int j, int col, int row)
                    {
                        int size = DistantStep * sub;
                        Vector3 a = Vertex(i, j).pos, b = Vertex(i, j + size).pos;
                        Vector3 c = Vertex(i + size, j + size).pos, d = Vertex(i + size, j).pos;
                        if (col > 0 && col + DistantStep < TileCells && row > 0 && row + DistantStep < TileCells)
                        {
                            Triangle(a, b, c);
                            Triangle(a, c, d);
                            return;
                        }

                        Vector3 center = Vertex(i + size / 2, j + size / 2).pos;
                        Edge(i, j, 0, sub, col == 0, a, b);
                        Edge(i, j + size, sub, 0, row + DistantStep == TileCells, b, c);
                        Edge(i + size, j + size, 0, -sub, col + DistantStep == TileCells, c, d);
                        Edge(i + size, j, -sub, 0, row == 0, d, a);

                        void Edge(int u, int v, int du, int dv, bool tileEdge, Vector3 start, Vector3 end)
                        {
                            Vector3 previous = start;
                            for (int k = 1; tileEdge && k < DistantStep; k++)
                            {
                                Vector3 point = Vertex(u + k * du, v + k * dv).pos;
                                Triangle(center, previous, point);
                                previous = point;
                            }
                            Triangle(center, previous, end);
                        }
                    }

                    void Triangle(Vector3 a, Vector3 b, Vector3 c)
                    {
                        if (Vector3.Cross(b - a, c - a).y < 0.000001f) return;
                        Vector3 center = (a + b + c) / 3f;
                        var list = indices[ClassifyGrass(center.x, center.z)];
                        list.Add(Index(a));
                        list.Add(Index(b));
                        list.Add(Index(c));
                    }

                    int Index(Vector3 point)
                    {
                        if (vertexIds.TryGetValue(point, out int id)) return id;
                        id = vertices.Count;
                        vertexIds.Add(point, id);
                        point.y += Relief(point.x, point.z);
                        vertices.Add(point);
                        return id;
                    }
                }

            }

            float Relief(float x, float z)
            {
                cl.Query(x, z, out float distance, out _, out _);
                float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ReliefStart, ReliefFull, distance));
                float rolls = Mathf.PerlinNoise(x / 380f + 25f, z / 380f + 36f);
                return ramp * (13f + rolls * 30f);
            }
        }
    }
}
