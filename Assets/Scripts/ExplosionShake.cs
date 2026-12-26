using UnityEngine;

// Offsets rendering only. Restore before the next follow or aiming calculation.
public sealed class ExplosionShake : MonoBehaviour
{
    Vector3 displacement;
    float power, started;
    public static void Emit(float strength)
    {
        var camera = Camera.main;
        if (!camera || strength <= 0) return;
        if (!camera.TryGetComponent<ExplosionShake>(out var shake))
            shake = camera.gameObject.AddComponent<ExplosionShake>();
        shake.power = Mathf.Min(.24f, shake.Amplitude + strength);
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
