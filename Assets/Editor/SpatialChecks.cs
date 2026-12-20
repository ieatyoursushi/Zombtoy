using System;
using UnityEngine;
using UnityEditor;
using Zombtoy.Arena;

public static class SpatialChecks
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception("Spatial check failed: " + message);
    }

    [MenuItem("Tools/Zombtoy/Check Arena sampler")]
    public static void Run()
    {
        // Two unequal projected areas (1 and 3) and a distant disconnected island.
        // The first triangle is tilted to distinguish surface from plan area.
        Vector3[] vertices = {
            new Vector3(0,0,0), new Vector3(2,3,0), new Vector3(0,0,1),
            new Vector3(3,0,0), new Vector3(9,0,0), new Vector3(3,0,1),
            new Vector3(50,0,0), new Vector3(90,0,0), new Vector3(90,0,40)
        };
        var indices = new[] { 0,1,2, 3,4,5, 6,7,8, 0,0,0 };
        foreach (float scale in new[] { .25f, 1f, Mathf.Sqrt(2), 4f, 16f })
        {
            Vector3 offset = new Vector3(8,0,-10);
            var mesh = new ArenaSurface(Array.ConvertAll(vertices, v => v*scale + offset), indices, (i,p) => i != 2);
            Require(mesh.Triangles.Count == 2 && Math.Abs(mesh.Area - 4*scale*scale) < .001, "area");
            var rng = new System.Random(64);
            int first = 0;
            Vector3 sum = default;
            for (int i=0; i<50000; i++)
            {
                Require(mesh.Sample(rng,out var p), "draw");
                p = (p-offset)/scale;
                bool left = p.x < 2.5f;
                if (left) first++;
                float u = left ? p.x/2 : (p.x-3)/6;
                Require(u >= -.00001f && p.z >= -.00001f && u+p.z <= 1.00001f, "triangle support");
                sum += p;
            }
            Require(Math.Abs(first/50000f-.25f)<.01 && Math.Abs(sum.z/50000-1f/3)<.01, "uniform area");
            Debug.Log($"[Spatial] scale={scale} area={mesh.Area:F4} small={first}/50000");
        }
        var empty = new ArenaSurface(vertices, indices, (i,p) => false);
        Require(!empty.Sample(new System.Random(1),out _), "empty surface must defer");
        Require(!ArenaSurface.Outside(Vector3.zero, new Bounds(Vector3.zero, Vector3.one)), "player visible");
        Require(ArenaSurface.Outside(Vector3.zero, new Bounds(Vector3.left*50, Vector3.one)), "outside");
        PopulationChecks.Run();
        ProgressionChecks.Run();
        Debug.Log("[Spatial] PASS 250000 draws");
    }
}
