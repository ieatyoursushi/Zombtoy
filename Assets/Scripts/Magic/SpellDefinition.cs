using UnityEngine;

[CreateAssetMenu(menuName = "Zombtoy/Spell")]
public sealed class SpellDefinition : ScriptableObject
{
    public string id, displayName;
    [TextArea] public string description;
    public GameObject prefab;
    public Sprite icon;
    [Range(0,100)] public int cost;
    [Min(0)] public float cooldown;
    public Color color = Color.cyan;
}
