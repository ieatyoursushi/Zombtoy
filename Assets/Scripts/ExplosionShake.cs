using UnityEngine;

// Offsets rendering only. Restore before the next follow or aiming calculation.
public sealed class ExplosionShake : MonoBehaviour
{
    Vector3 displacement;
    float power, started;
    public static void Emit(Vector3 position, float strength)
    {
        var camera = Camera.main;
        if (!camera || !camera.TryGetComponent<CamerFollow>(out var follow) || !follow.target) return;
        float distance = Vector3.Distance(position, follow.target.position);
        float impulse = strength * Mathf.Clamp01(1 - distance / 23);
        if (impulse <= 0) return;
        if (!camera.TryGetComponent<ExplosionShake>(out var shake))
            shake = camera.gameObject.AddComponent<ExplosionShake>();
        shake.power = Mathf.Min(.24f, shake.Amplitude + impulse);
        shake.started = Time.time;
    }

    public float Amplitude => power * Mathf.Pow(Mathf.Clamp01(1 - (Time.time - started) / .32f), 2);

    void OnPreCull()
    {
        Restore();
        float t = (Time.time - started) * 115;
        displacement = (transform.right * Mathf.Cos(t) + transform.up * Mathf.Sin(t * 1.36f)) * Amplitude;
        transform.position += displacement;
    }
    void OnPostRender() => Restore();
    void OnDisable() => Restore();
    void Restore() { transform.position -= displacement; displacement = Vector3.zero; }
}
