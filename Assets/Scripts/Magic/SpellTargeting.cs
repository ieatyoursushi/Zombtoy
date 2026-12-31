using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public sealed class SpellTargeting : MonoBehaviour
{
    SpellDefinition spell;
    LineRenderer ring;
    GameObject held, hud;
    WeaponInventory inventory;
    Text prompt;
    static readonly Color ReadyColor = new(.25f, 1, .76f);
    static readonly Color BlockedColor = new(1, .26f, .3f);

    public void Begin(SpellDefinition definition)
    {
        spell = definition;
        inventory = GetComponent<WeaponInventory>();
        if (inventory) inventory.SetSpellAim(true);
        held = Instantiate(spell.prefab, transform, false);
        held.transform.localPosition = new Vector3(.31f, .83f, .51f);
        if (spell.effect == SpellEffect.Turret) held.transform.localScale *= .65f;
        if (spell.effect == SpellEffect.Turret)
            ring = CombatFx.Ring("Spell target", spell.arcMaterial, transform.position, .62f, ReadyColor);
        hud = new GameObject("Targeting prompt", typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var panel = new GameObject("Cast controls", typeof(RectTransform)).AddComponent<Image>();
        var frame = panel.rectTransform;
        frame.SetParent(hud.transform, false);
        frame.anchorMin = frame.anchorMax = new Vector2(.5f, .15f);
        frame.sizeDelta = new Vector2(840, 62);
        panel.color = new Color32(14, 14, 32, 224);
        panel.raycastTarget = false;
        prompt = new GameObject("Instructions", typeof(RectTransform)).AddComponent<Text>();
        prompt.transform.SetParent(frame, false);
        prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        prompt.alignment = TextAnchor.MiddleCenter;
        prompt.fontSize = 27;
        prompt.raycastTarget = false;
        prompt.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1, -1);
        prompt.rectTransform.anchorMin = Vector2.zero;
        prompt.rectTransform.anchorMax = Vector2.one;
        prompt.rectTransform.offsetMin = prompt.rectTransform.offsetMax = Vector2.zero;
    }

    public bool TryCursor(out Vector3 offset)
    {
        var touch = ArenaTouch.Current;
        if (touch && !touch.HasAim) { offset = transform.forward * 2; return true; }
        return TryScreen(touch ? (Vector3)touch.Aim : Input.mousePosition, out offset);
    }

    public bool TryScreen(Vector2 position, out Vector3 offset)
    {
        offset = Vector3.zero;
        if (!Camera.main || !Physics.Raycast(Camera.main.ScreenPointToRay(position), out var hit,
                100, LayerMask.GetMask("Floor"), QueryTriggerInteraction.Ignore)) return false;
        offset = Vector3.ProjectOnPlane(hit.point - transform.position, Vector3.up);
        return true;
    }

    public bool TryDestination(Vector3 offset, out Vector3 point)
    {
        offset.y = 0;
        point = transform.position + Vector3.ClampMagnitude(offset, spell.range);
        if (spell.effect == SpellEffect.Grenade)
        {
            if (offset.sqrMagnitude < 1) point = transform.position +
                (offset.sqrMagnitude > .001f ? offset.normalized : transform.forward);
            return true;
        }

        if (offset.sqrMagnitude > spell.range * spell.range || offset.sqrMagnitude < .9f * .9f ||
            !NavMesh.SamplePosition(point, out var hit, .3f, Zombtoy.Arena.ArenaSurface.Walkable))
            return false;
        point = hit.position;
        var center = point + Vector3.up * .44f;
        return !ArenaAim.Covered(transform.position + Vector3.up * .44f, point - transform.position) &&
            !Physics.CheckSphere(center, .37f, ArenaAim.Mask, QueryTriggerInteraction.Ignore);
    }

    void LateUpdate()
    {
        if (!spell) return;
        bool aimed = TryCursor(out var offset);
        bool valid = TryDestination(offset, out var point) && aimed;
        if (ring)
        {
            ring.enabled = aimed;
            ring.transform.position = point + Vector3.up * .16f;
            ring.startColor = ring.endColor = valid ? ReadyColor : BlockedColor;
        }
        prompt.color = valid ? Color.white : BlockedColor;
        string confirm = ArenaTouch.Current ? "Tap floor to confirm   •   Reload to cancel" :
            "Click to confirm   •   Esc to cancel";
        prompt.text = valid ? spell.displayName + "    •    " + confirm :
            ArenaTouch.Current ? "Tap clear floor in range   •   Reload to cancel" :
            "Aim at clear floor in range   •   Esc to cancel";
    }

    public void End()
    {
        if (held) Destroy(held);
        if (ring) Destroy(ring.gameObject);
        if (hud) Destroy(hud);
        if (inventory) inventory.SetSpellAim(false);
        spell = null;
    }
}
