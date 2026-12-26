using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class WeaponPreview : MonoBehaviour, IDragHandler
{
    const int PreviewLayer = 31;
    GameObject stage, item;
    Camera lens;
    RenderTexture target;
    float yaw, pitch;

    void Awake()
    {
        stage = new GameObject("Armory stage");
        stage.transform.position = Vector3.up * 200;
        lens = stage.AddComponent<Camera>();
        lens.cullingMask = 1 << PreviewLayer;
        lens.orthographic = true;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = new Color32(19, 30, 39, 255);
        lens.farClipPlane = 12;
        target = new RenderTexture(1360, 800, 24) { antiAliasing = 4 };
        lens.targetTexture = target;
        GetComponent<RawImage>().texture = target;
        Lamp(new Vector3(-1, 2, 2), new Color(1, .92f, .76f), 2.5f);
        Lamp(new Vector3(1.6f, .8f, 5.4f), new Color(.47f, .85f, 1), 3.5f);
    }

    void Lamp(Vector3 at, Color color, float intensity)
    {
        var light = new GameObject("Softbox").AddComponent<Light>();
        light.transform.SetParent(stage.transform, false);
        light.transform.localPosition = at;
        light.cullingMask = 1 << PreviewLayer;
        light.color = color;
        light.range = 8;
        light.intensity = intensity;
    }

    public void Show(GameObject model)
    {
        if (item) { item.SetActive(false); Destroy(item); }
        item = new GameObject("Turntable");
        item.transform.SetParent(stage.transform, false);
        item.transform.localPosition = Vector3.forward * 4;
        var visual = Instantiate(model, item.transform, false);
        foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PreviewLayer;
        var renderers = visual.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        visual.transform.position += item.transform.position - bounds.center;
        lens.orthographicSize = Mathf.Max(bounds.extents.z * .77f, bounds.extents.y * 1.55f);
        yaw = 70;
        pitch = 12;
        Rotate();
    }

    void Rotate() => item.transform.localRotation =
        Quaternion.Euler(pitch, 0, 0) * Quaternion.Euler(0, yaw, 0);

    public void OnDrag(PointerEventData e)
    {
        yaw += e.delta.x * .6f;
        pitch = Mathf.Clamp(pitch - e.delta.y * .26f, -32, 32);
        Rotate();
    }

    void OnDisable() { if (stage) stage.SetActive(false); }
    void OnEnable() { if (stage) stage.SetActive(true); }
    void OnDestroy()
    {
        if (lens) lens.targetTexture = null;
        if (target) { target.Release(); Destroy(target); }
        if (stage) Destroy(stage);
    }
}
