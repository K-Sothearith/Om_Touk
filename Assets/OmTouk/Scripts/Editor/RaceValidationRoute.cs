using System;
using System.Linq;
using OmTouk.World;
using OmTouk.WorldEditor;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace OmTouk.GameplayEditor
{
    // Plans a safe line for the virtual gamepad. Scene physics and racer state are untouched.
    sealed class RaceValidationRoute
    {
        const float StationStep = 6f;
        const float LaneStep = 3f;
        const int LaneCount = 13;
        const int CenterLane = LaneCount / 2;
        readonly Vector3[] points;

        public RaceValidationRoute(RiverEnvironment environment, SplineContainer container, Spline spline)
        {
            float length = spline.GetLength();
            int stations = Mathf.CeilToInt(length / StationStep) + 1;
            var candidates = new Vector3[stations, LaneCount];
            var parents = new int[stations, LaneCount];
            float[] costs = Enumerable.Repeat(float.PositiveInfinity, LaneCount).ToArray();
            costs[CenterLane - 1] = 0f;
            var obstacles = GameObject.Find("Obstacles").GetComponentsInChildren<Collider>()
                .Where(collider => collider.enabled && !collider.isTrigger)
                .Select(collider => collider.bounds).ToArray();

            float Clearance(Vector3 point, Bounds bounds)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(point.x - bounds.center.x) - bounds.extents.x);
                float dz = Mathf.Max(0f, Mathf.Abs(point.z - bounds.center.z) - bounds.extents.z);
                return Mathf.Sqrt(dx * dx + dz * dz);
            }

            for (int station = 0; station < stations; station++)
            {
                float distance = Mathf.Min(length, station * StationStep);
                float t = spline.ConvertIndexUnit(distance, PathIndexUnit.Distance, PathIndexUnit.Normalized);
                Vector3 center = container.transform.TransformPoint((Vector3)SplineUtility.EvaluatePosition(spline, t));
                Vector3 forward = container.transform.TransformDirection((Vector3)SplineUtility.EvaluateTangent(spline, t));
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                float limit = RiverEnvironmentGenerator.HalfWidthAt(environment, distance, length) - 6f;
                var localObstacles = obstacles.Where(bounds => Mathf.Abs(bounds.center.x - center.x) < 35f + bounds.extents.x &&
                    Mathf.Abs(bounds.center.z - center.z) < 35f + bounds.extents.z).ToArray();
                var next = Enumerable.Repeat(float.PositiveInfinity, LaneCount).ToArray();

                for (int lane = 0; lane < LaneCount; lane++)
                {
                    float offset = (lane - CenterLane) * LaneStep;
                    Vector3 point = center + right * offset;
                    candidates[station, lane] = point;
                    if (Mathf.Abs(offset) > limit) continue;

                    float clearance = 40f;
                    foreach (Bounds obstacle in localObstacles)
                        clearance = Mathf.Min(clearance, Clearance(point, obstacle));
                    if (clearance < 6f) continue;
                    float locationCost = offset * offset * .006f + 4f * Mathf.Max(0f, 11f - clearance);

                    for (int from = Mathf.Max(0, lane - 1); from <= Mathf.Min(LaneCount - 1, lane + 1); from++)
                    {
                        float cost = costs[from] + locationCost + (from == lane ? 0f : 5f);
                        if (cost >= next[lane]) continue;
                        if (station > 0 && localObstacles.Any(bounds =>
                            Clearance((point + candidates[station - 1, from]) * .5f, bounds) < 6f)) continue;
                        next[lane] = cost;
                        parents[station, lane] = from;
                    }
                }

                if (next.All(float.IsPositiveInfinity))
                    throw new InvalidOperationException($"Virtual gamepad route blocked at {distance:F1} m near {center}.");
                costs = next;
            }

            points = new Vector3[stations];
            int current = Array.IndexOf(costs, costs.Min());
            for (int station = stations - 1; station >= 0; station--)
            {
                points[station] = candidates[station, current];
                current = parents[station, current];
            }
        }

        public Vector3 Evaluate(float distance)
        {
            float index = Mathf.Clamp(distance / StationStep, 0f, points.Length - 1f);
            int first = Mathf.FloorToInt(index);
            return Vector3.Lerp(points[first], points[Mathf.Min(first + 1, points.Length - 1)], index - first);
        }
    }
}
