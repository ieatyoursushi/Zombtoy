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

    // Copy only visual transforms and meshes. Neither AI nor pickup scripts run in the menu.
    public void Replica(GameObject source)
    {
        if (item) { item.SetActive(false); Destroy(item); }
        item = new GameObject("Replica pivot");
        item.transform.SetParent(stage.transform,false);
        item.transform.localPosition = Vector3.forward*4;
        var map = new System.Collections.Generic.Dictionary<Transform,Transform>();
        Transform Copy(Transform t)
        {
            if (map.TryGetValue(t,out var existing)) return existing;
            var part = new GameObject(t.name);
            part.layer=PreviewLayer;
            var result=part.transform;
            result.SetParent(t==source.transform ? item.transform : Copy(t.parent),false);
            result.localScale=t.localScale;
            if (t!=source.transform) { result.localRotation=t.localRotation; result.localPosition=t.localPosition; }
            map.Add(t,result);
            return result;
        }
        foreach (var original in source.GetComponentsInChildren<Renderer>(true))
        {
            if (!original.enabled || !original.gameObject.activeSelf) continue;
            if (original is SkinnedMeshRenderer skin && skin.sharedMesh)
            {
                // Optimized imports hide their bones inside the Animator. Show the bind mesh.
                if (skin.bones.Length==0)
                {
                    var visual=Copy(skin.transform).gameObject;
                    visual.transform.localRotation=Quaternion.identity;
                    visual.AddComponent<MeshFilter>().sharedMesh=skin.sharedMesh;
                    visual.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                    continue;
                }
                var clone=Copy(skin.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                clone.sharedMesh=skin.sharedMesh;
                clone.bones=System.Array.ConvertAll(skin.bones,b=>b?Copy(b):null);
                clone.rootBone=skin.rootBone ? Copy(skin.rootBone) : null;
                clone.sharedMaterials=skin.sharedMaterials;
                clone.localBounds=skin.localBounds;
                clone.updateWhenOffscreen=true;
            }
            else if (original is MeshRenderer && original.TryGetComponent<MeshFilter>(out var mesh) && mesh.sharedMesh)
            {
                var part=Copy(original.transform).gameObject;
                part.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials=original.sharedMaterials;
            }
        }
        var renderers=item.GetComponentsInChildren<Renderer>();
        if (renderers.Length==0) return;
        var bounds=renderers[0].bounds;
        foreach(var r in renderers) bounds.Encapsulate(r.bounds);
        Copy(source.transform).position+=item.transform.position-bounds.center;
        float size=Mathf.Max(.001f,Mathf.Max(bounds.extents.x,bounds.extents.y,bounds.extents.z));
        item.transform.localScale=Vector3.one/size;
        lens.orthographicSize=1.42f;
        lens.aspect=495f/455;
        yaw=155; pitch=11;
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
