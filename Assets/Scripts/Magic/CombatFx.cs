using UnityEngine;

// Unit circles share a vertex-colour material. Ground warnings never enter physics queries.
public static class CombatFx
{
    public static LineRenderer Ring(string label, Material material, Vector3 center, float radius,
                                    Color tint, float width = .075f)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.loop = true;
        line.positionCount = 64;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = tint;
        line.transform.position = center;
        line.transform.localScale = Vector3.one * radius;
        for (int i = 0; i < line.positionCount; i++)
        {
            float a = 2 * Mathf.PI * i / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)));
        }
        return line;
    }

    public static void Trail(GameObject projectile, Material material, Color tint)
    {
        var tail = projectile.AddComponent<TrailRenderer>();
        tail.sharedMaterial = material;
        tail.time = .24f;
        tail.minVertexDistance = .06f;
        tail.startWidth = .2f;
        tail.endWidth = 0;
        tail.startColor = tint;
        tail.endColor = Color.clear;
    }
}
