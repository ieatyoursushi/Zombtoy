using UnityEngine;

// Local +Z runs down the bore. Drive the sleeve from the animated forehead
// in world units, independent of the scale inherited from the giant prefab.
internal sealed class TitanCannon
{
    readonly Transform sleeve;
    readonly Transform brow;
    readonly Vector3 offset;
    readonly float size;
    readonly Transform boss;
    Vector3 aim;
    bool open;
    float extension;
    float kick;
    Quaternion alignment;
    public readonly Transform muzzle;

    public TitanCannon(EnemyTargetShooting owner, string label, Vector3 anchor, float scale)
    {
        boss = owner.transform;
        brow = owner.forehead;
        offset = anchor;
        size = scale;
        sleeve = Object.Instantiate(owner.cannonPrefab, boss, false).transform;
        sleeve.name = label;
        muzzle = new GameObject("Muzzle tip").transform;
        muzzle.SetParent(sleeve, false);
        muzzle.localPosition = Vector3.forward * 1.27f;
        sleeve.gameObject.SetActive(false);
    }

    public void Aim(Vector3 point)
    {
        if (!open) alignment = Quaternion.LookRotation(boss.forward);
        open = true;
        aim = point;
        sleeve.gameObject.SetActive(true);
    }

    public void Recoil() => kick = .24f;
    public void Close() => open = false;

    public void Tick(bool alive)
    {
        if (!alive) { open = false; extension = 0; }
        extension = Mathf.MoveTowards(extension, open ? 1 : 0, Time.deltaTime * (open ? 4.8f : 3.4f));
        kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 1.85f);
        if (extension <= 0)
        {
            sleeve.gameObject.SetActive(false);
            return;
        }
        var pivot = brow.position + boss.TransformDirection(offset);
        var direction = aim - pivot;
        if (direction.sqrMagnitude > .0001f)
            alignment = Quaternion.RotateTowards(alignment, Quaternion.LookRotation(direction), Time.deltaTime*580);
        var axis = alignment * Vector3.forward;
        float f = Mathf.SmoothStep(0, 1, extension);
        sleeve.SetPositionAndRotation(pivot - axis * ((1-f)*.48f + kick), alignment);
        sleeve.localScale = new Vector3(Mathf.Sqrt(f), Mathf.Sqrt(f), f) * (size / boss.lossyScale.x);
    }
}
