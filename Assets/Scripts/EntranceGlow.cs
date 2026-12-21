using UnityEngine;

namespace Zombtoy.Arena
{
    // Runs after activation, on the toy's own renderer. No lights,
    // physics changes, random draws, or modifications to the shared asset.
    internal sealed class EntranceGlow : MonoBehaviour
    {
        const float Duration = .55f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Renderer target;
        Material original, fallback;
        MaterialPropertyBlock before, block;
        RunRecord owner;
        Color baseline;
        float elapsed;

        internal static void ShowIfVisible(GameObject actor, RunRecord record)
        {
            var lens = Camera.main;
            Renderer mesh = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!mesh || !mesh.enabled)
            {
                var jack = actor.GetComponentInChildren<Zombtoy.Jack.JackMechanism>();
                if (jack) mesh = jack.chest.GetComponent<MeshRenderer>();
            }
            if (!lens || !mesh || !mesh.enabled || !mesh.sharedMaterial ||
                !mesh.sharedMaterial.HasProperty(Emission) ||
                !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(lens), mesh.bounds)) return;
            var glow = mesh.gameObject.AddComponent<EntranceGlow>();
            glow.StartPulse(mesh, record);
        }

        void StartPulse(Renderer mesh, RunRecord record)
        {
            target = mesh;
            owner = record;
            original = mesh.sharedMaterial;
            baseline = original.GetColor(Emission);
            if (original.HasProperty("_EmissionMap") &&
                (!original.IsKeywordEnabled("_EMISSION") || !original.GetTexture("_EmissionMap")))
            {
                // Unmarked toys use a brief tint of their own diffuse texture.
                fallback = new Material(original);
                fallback.EnableKeyword("_EMISSION");
                fallback.SetTexture("_EmissionMap", original.mainTexture);
                mesh.sharedMaterial = fallback;
                baseline = Color.black;
            }
            before = new MaterialPropertyBlock();
            block = new MaterialPropertyBlock();
            mesh.GetPropertyBlock(before, 0);
            mesh.GetPropertyBlock(block, 0);
            ArenaRun.Effect(owner, true);
            Draw();
        }

        void Draw()
        {
            float strength = 1 - Mathf.SmoothStep(0, 1, elapsed / Duration);
            block.SetColor(Emission, baseline + new Color(.55f, 2.8f, 2.35f, 0) * strength);
            target.SetPropertyBlock(block, 0);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed < Duration) Draw();
            else Destroy(this);
        }

        void OnDisable()
        {
            if (owner == null) return;
            if (target)
            {
                target.SetPropertyBlock(before.isEmpty ? null : before, 0);
                if (fallback) target.sharedMaterial = original;
            }
            if (fallback) Destroy(fallback);
            ArenaRun.Effect(owner, false);
            owner = null;
        }
    }
}
