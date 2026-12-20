using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Zombtoy.Arena;
using Room = Zombtoy.Arena.ArenaLayout.Room;

public static class ArenaBake
{
    const string Scene = "Assets/Level1.unity";

    static NavMeshData Bake(ArenaLayout layout, Room room)
    {
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(layout.transform, 1 << 9, NavMeshCollectGeometry.PhysicsColliders,
            0, new List<NavMeshBuildMarkup>(), sources);
        // Only Planks contributes ground. Toys and rails are solid even on their top faces.
        for (int i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            source.area = source.component.name == "Planks" ? 0 : 1;
            sources[i] = source;
        }
        var profile = NavMesh.GetSettingsByID(0);
        profile.agentRadius = .75f;
        profile.agentHeight = 1;
        profile.agentSlope = 47.3f;
        profile.agentClimb = .4f;
        profile.overrideVoxelSize = true;
        profile.voxelSize = .025f;
        var data = layout.Data(room);
        if (!data || data == layout.original || layout.open == layout.cover ||
            AssetDatabase.GetAssetPath(data) != $"Assets/Level1/{room}.asset")
            throw new InvalidOperationException("Check the layout's dedicated bake reference");
        if (!NavMeshBuilder.UpdateNavMeshData(data, profile, sources,
            new Bounds(Vector3.zero, new Vector3(110, 12, 110)))) throw new Exception("Bake failed");
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        return data;
    }

    static void Capture(Room room)
    {
        var camera = new GameObject("Plan view").AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(Vector3.up*80, Quaternion.Euler(90,0,0));
        camera.orthographic = true;
        camera.orthographicSize = 52;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.04f,.045f,.09f);
        camera.cullingMask = 1 << 9;
        // Equal survey illumination in all three plan views. No live scene edits.
        var fill = camera.gameObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 1.15f;
        fill.color = new Color(.78f,.85f,1);
        var target = RenderTexture.GetTemporary(1200,1200,24);
        var image = new Texture2D(1200,1200,TextureFormat.RGB24,false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0,0,1200,1200),0,0);
            File.WriteAllBytes($"Builds/Arena/{room}.png",image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }

    static string Compare(Transform root)
    {
        bool Hits(Vector3 start, Vector3 end, float radius)
        {
            var offset = end-start;
            return Physics.SphereCastAll(start, radius, offset.normalized, offset.magnitude,
                1 << 9, QueryTriggerInteraction.Ignore).Any(h => h.transform.root == root && h.collider.name != "Planks");
        }
        int blocked = 0;
        for (int i = 0; i < 360; i++)
        {
            var p = Vector3.up * 1.1f;
            if (Hits(p, p + Quaternion.Euler(0,i,0) * Vector3.forward * 20, .05f)) blocked++;
        }
        var log = $"  blocked {blocked}/360 at 20 units\n";
        var center = Vector3.up*2.88f;
        foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            if (Hits(center, center + dir*36, 2.8f)) log += $"  blocked wide {dir}\n";
        foreach (int x in new[] { -1,1 })
        foreach (int z in new[] { -1,1 })
        {
            var a = Vector3.up*.85f + Vector3.right*16*x;
            var b = Vector3.up*.85f + Vector3.forward*15*z;
            var c = a + Vector3.forward*15*z;
            if (Hits(a,c,.71f) || Hits(c,b,.71f)) log += $"  blocked loop {c}\n";
            var path = new NavMeshPath();
            if (NavMesh.CalculatePath(a,b,ArenaSurface.Walkable,path) && path.status == NavMeshPathStatus.PathComplete)
            {
                var corners = path.corners;
                float length = 0;
                for (int i=1; i<corners.Length; ++i) length += Vector3.Distance(corners[i-1],corners[i]);
                log += $"  {x},{z} diagonal {length:F2} ({corners.Length} corners)\n";
            }
        }
        return log;
    }

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.sceneCount != 1 ||
            string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) || EditorSceneManager.GetActiveScene().isDirty) throw new Exception("Requires one saved, clean scene");
        var before = EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory("Builds/Arena");
        string log = "";
        try
        {
            foreach (Room room in new[] { Room.Original, Room.MostlyOpen, Room.DistributedCover })
            {
                EditorSceneManager.OpenScene(Scene);
                var layout = UnityEngine.Object.FindFirstObjectByType<ArenaLayout>();
                if (room != Room.Original) layout.Arrange(room);
                Physics.SyncTransforms();
                var data = room == Room.Original ? layout.original : Bake(layout, room);
                var instance = NavMesh.AddNavMeshData(data);
                try
                {
                    var surface = ArenaSurface.ReachableFrom(GameObject.Find("Player").transform.position);
                    log += $"{room} area {surface.Area:F3}, {surface.Triangles.Count} of {NavMesh.CalculateTriangulation().indices.Length/3}, {surface.Bounds}\n";
                    log += Compare(layout.transform);
                    if (!Application.isBatchMode) Capture(room);
                }
                finally { instance.Remove(); }
            }
            return log;
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(before); }
    }
}
