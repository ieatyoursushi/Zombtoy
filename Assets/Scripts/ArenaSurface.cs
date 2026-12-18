using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Zombtoy.Arena
{
    // One loaded ground layer, one agent bake. Rebuild this cache on layout changes.
    public sealed class ArenaSurface
    {
        public readonly struct Triangle
        {
            public readonly Vector3 A, B, C;
            public readonly double End;
            public Triangle(Vector3 a, Vector3 b, Vector3 c, double end)
            {
                A = a; B = b; C = c; End = end;
            }
        }

        readonly List<Triangle> triangles = new List<Triangle>();
        public IReadOnlyList<Triangle> Triangles => triangles;
        public double Area { get; private set; }
        public float Scale { get; private set; }
        public Bounds Bounds { get; private set; }
        public static NavMeshQueryFilter Walkable =>
            new NavMeshQueryFilter { agentTypeID = 0, areaMask = 1 };

        public static ArenaSurface ReachableFrom(Vector3 player)
        {
            var mesh = NavMesh.CalculateTriangulation();
            var path = new NavMeshPath();
            var filter = Walkable;
            bool found = NavMesh.SamplePosition(player, out var origin, 2, filter);
            return new ArenaSurface(mesh.vertices, mesh.indices, (index, point) =>
            {
                if (!found || mesh.areas[index] != 0 ||
                    !NavMesh.CalculatePath(origin.position, point, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) return false;
                var corners = path.corners;
                return corners.Length > 0 && (corners[corners.Length-1] - point).sqrMagnitude < .0025f;
            });
        }

        public ArenaSurface(Vector3[] vertices, int[] indices, Func<int, Vector3, bool> include)
        {
            var bounds = new Bounds();
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                double area = Math.Abs(Vector3.Cross(b-a, c-a).y) * .5;
                if (area <= 0 || !include(i/3, (a+b+c)/3)) continue;
                if (triangles.Count == 0) bounds = new Bounds(a, Vector3.zero);
                bounds.Encapsulate(a); bounds.Encapsulate(b); bounds.Encapsulate(c);
                Area += area;
                triangles.Add(new Triangle(a, b, c, Area));
            }
            Bounds = bounds;
            Scale = Mathf.Sqrt((float)Area);
        }

        public bool Sample(System.Random rng, out Vector3 point)
        {
            point = default;
            if (triangles.Count == 0) return false;
            double draw = rng.NextDouble() * Area;
            int lo = 0, hi = triangles.Count - 1;
            while (lo < hi)
            {
                int mid = lo + (hi-lo)/2;
                if (draw < triangles[mid].End) hi = mid;
                else lo = mid + 1;
            }
            var triangle = triangles[lo];
            // Fold the second half of a uniform square onto the unit simplex.
            float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
            if (u + v > 1) { u = 1-u; v = 1-v; }
            point = triangle.A + u*(triangle.B-triangle.A) + v*(triangle.C-triangle.A);
            return true;
        }

        // Conservative AABB support test against the default camera side planes.
        // Looking along local +Z, a point is inside if |x| <= z*tan(horizontal half FOV).
        static readonly Quaternion InverseTilt = Quaternion.Euler(-30, 0, 0);
        static readonly Vector3 Offset = new Vector3(.987f, 15, -22);
        public static bool Outside(Vector3 player, Bounds body, float frame = 1f)
        {
            Vector3 c = InverseTilt * (body.center - player - Offset);
            float y = Mathf.Tan(17.5f * Mathf.Deg2Rad) * frame;
            float x = y * 16f/9f;
            Vector3 e = body.extents;
            float halfY = .8660254f * e.y + .5f * e.z;
            float far = c.z + .5f * e.y + .8660254f * e.z;
            return far <= 0 || Mathf.Abs(c.x) - e.x > far*x || Mathf.Abs(c.y) - halfY > far*y;
        }
    }
}
