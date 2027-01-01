using UnityEngine;
using UnityEngine.Rendering;

// A strike owns one world-space mark. The projectile, flash and damage all use that
// same position after lock, even if the target moves or the camera changes.
internal sealed class TitanStrike
{
    readonly Transform root;
    readonly LineRenderer boundary;
    readonly Renderer crosshair;
    readonly MaterialPropertyBlock properties = new();
    readonly Color color;
    readonly float radius;
    readonly EnemyTargetShooting boss;
    readonly Transform mount;
    readonly PlayerHealth player;
    readonly Vector3 offset;
    public bool Missile { get; }
    readonly float beamWidth;
    readonly LineRenderer flare;
    LineRenderer beam, flash;
    Transform rocket;
    Vector3 origin;
    public Vector3 Point => root.position;
    Vector3 Bow => Vector3.up * boss.barrageLift + offset * .52f;
    public Vector3 AscentAim => Point + Bow * 4;
    public bool Valid { get; private set; }

    public TitanStrike(EnemyTargetShooting owner, Transform parent, PlayerHealth victim,
        Transform socket, Vector3 spread, float size, Color tint, bool isRocket, float width = 1.72f)
    {
        boss = owner;
        mount = socket;
        player = victim;
        radius = size;
        color = tint;
        offset = spread;
        Missile = isRocket;
        beamWidth = width;
        root = new GameObject(Missile ? "Rocket mark" : "Beam mark").transform;
        root.SetParent(parent, false);
        boundary = CombatFx.Ring("Impact radius", owner.warning, Vector3.zero, radius, color, .075f);
        boundary.transform.SetParent(root, false);
        crosshair = Object.Instantiate(owner.groundTarget.GetComponent<Renderer>(), root, false);
        crosshair.transform.localPosition = Vector3.zero;
        crosshair.transform.localScale = Vector3.one * (1.94f * radius);
        crosshair.gameObject.SetActive(true);
        if (!Missile) flare = Line("Charge", boss.FlareMaterial);
        Track(0);
    }

    LineRenderer Line(string label, Material material)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.transform.SetParent(root, false);
        line.sharedMaterial = material;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startColor = line.endColor = color;
        return line;
    }

    static void Glow(LineRenderer sprite, Vector3 position, float size)
    {
        Vector3 axis = Camera.main ? Camera.main.transform.right : Vector3.right;
        sprite.startWidth = sprite.endWidth = size;
        sprite.SetPosition(0, position - axis * size * .5f);
        sprite.SetPosition(1, position + axis * size * .5f);
    }

    public void Track(float progress)
    {
        root.position = boss.AimPoint + offset + Vector3.up * .105f;
        Countdown(0, false);
        if (flare) Glow(flare, mount.position, Mathf.Lerp(.1f, 1.25f, progress));
    }

    public void Lock()
    {
        origin = mount.position;
        // Reject blocked marks before committing. A projectile must never invent a
        // second blast point on a wall or detonate on a player crossing its path.
        Valid = Physics.Raycast(Point + Vector3.up, Vector3.down, 2f,
            LayerMask.GetMask("Floor"), QueryTriggerInteraction.Ignore) &&
            !ArenaAim.Covered(origin, Point - origin);
        if (!Valid) root.gameObject.SetActive(false);
        else Countdown(0, true);
    }

    public void Countdown(float progress, bool locked = true)
    {
        boundary.startColor = boundary.endColor = locked ? color : new Color(color.r,color.g,color.b,.45f);
        properties.SetColor("_Color", locked ? Color.Lerp(color, Color.white, .28f) : color);
        properties.SetFloat("_Lock", progress);
        crosshair.SetPropertyBlock(properties);
        if (locked && flare) Glow(flare, mount.position, 1.25f + progress * .96f + Mathf.Sin(progress*24)*.16f);
    }

    public void Launch()
    {
        rocket = Object.Instantiate(boss.smallRocket, origin, Quaternion.identity, root).transform;
        CombatFx.Trail(rocket.gameObject, boss.warning, color);
        rocket.position = origin;
        Fly(0);
    }

    public void Fly(float t)
    {
        // Parabolic ascent, then a steep dive onto the committed crosshair.
        var delta = Point - origin;
        // Fan out in the air before converging on the small impact pattern.
        var bow = Bow;
        var tangent = delta + bow * (4 * (1 - 2*t));
        var next = origin + delta*t + bow*(4*t*(1-t));
        var vortex = Tornado.Intercept(rocket.position, next-rocket.position);
        if (vortex)
        {
            Valid = false;
            vortex.Consume(rocket);
            Dispose();
            return;
        }
        rocket.SetPositionAndRotation(next, Quaternion.LookRotation(tangent));
        Countdown(t);
    }

    public bool Hits() => Hits(player.transform.position);

    public bool Hits(Vector3 position)
    {
        var delta = Vector3.ProjectOnPlane(position - Point, Vector3.up);
        return delta.sqrMagnitude <= radius * radius &&
            !ArenaAim.Covered(Point + Vector3.up * .55f, delta);
    }

    public void Explode()
    {
        boss.Impact(Point, true);
        Dispose();
    }

    public void Discharge(bool lightning, float t)
    {
        if (!beam)
        {
            crosshair.enabled = false;
            beam = Line("Titan discharge", boss.BeamMaterial);
            beam.positionCount = lightning ? 17 : 2;
            flash = Line("Strike flash", boss.FlareMaterial);
        }
        // Open close to full width on the impact frame. Collapse to a filament.
        float pulse = Mathf.Lerp(.68f, 1.24f, Mathf.SmoothStep(0,1,t*9)) *
            (1 - Mathf.SmoothStep(0,1,(t-.24f)/.76f));
        float width = (lightning ? .86f : beamWidth) * pulse;
        beam.startWidth = width;
        beam.endWidth = width * .82f;
        beam.startColor = beam.endColor = new Color(color.r,color.g,color.b,Mathf.Min(1,pulse*2));
        Glow(flare, mount.position, pulse*2.7f);
        Glow(flash, Point + Vector3.up*.18f, pulse*3.4f);
        boundary.startWidth = boundary.endWidth = .14f * pulse;
        for (int i = 0; i < beam.positionCount; i++)
        {
            float u = i / (beam.positionCount-1f);
            var point = Vector3.Lerp(mount.position, Point, u);
            if (i > 0 && i < beam.positionCount-1)
            {
                float seed = i*4.3f + Mathf.Floor(t*13)*1.7f + mount.localPosition.x*8;
                point += new Vector3(Mathf.Sin(seed),Mathf.Sin(seed*2),Mathf.Cos(seed*3)) *
                    (.42f*Mathf.Sin(Mathf.PI*u));
            }
            beam.SetPosition(i,point);
        }
    }

    public void Dispose() => Object.Destroy(root.gameObject);
}
