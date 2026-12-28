using UnityEngine;

// One set per target. Repeated Cryo hits refresh the timer on EnemyHealth.
public sealed class FrostOrbit : MonoBehaviour
{
    Transform[] flakes;
    float radius, height, size;
    public void Show(GameObject model, int count, float distance, float center, float scale)
    {
        if (!model) return;
        if (flakes == null)
        {
            flakes = new Transform[count];
            for (int i = 0; i < count; i++)
                flakes[i] = Instantiate(model, transform, false).transform;
        }
        radius = distance;
        height = center;
        size = scale;
        enabled = true;
        LateUpdate();
    }

    void LateUpdate()
    {
        var camera = Camera.main;
        if (!camera || flakes == null) return;
        for (int i = 0; i < flakes.Length; i++)
        {
            var flake = flakes[i];
            float a = Time.time * 3 + (2 * Mathf.PI * i / flakes.Length);
            flake.position = transform.position + new Vector3(radius * Mathf.Cos(a),
                height + radius * .54f * Mathf.Sin(2 * a + Time.time), radius * Mathf.Sin(a));
            flake.rotation = camera.transform.rotation * Quaternion.AngleAxis(Time.time * 86 + i * 40, Vector3.forward)
                * Quaternion.Euler(90, 0, 0);
            flake.localScale = Vector3.one * (size * (1 + .23f * Mathf.Sin(4 * a)));
        }
    }

    void OnDisable()
    {
        if (flakes == null) return;
        foreach (var flake in flakes) if (flake) Destroy(flake.gameObject);
        flakes = null;
    }
}
