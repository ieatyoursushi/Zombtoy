using System.Collections.Generic;
using UnityEngine;

namespace Zombtoy.Jack
{
    // One ordered mine field per run. Mines outlive the Jack that planted them.
    public sealed class JackMine : MonoBehaviour
    {
        static readonly List<JackMine> active = new List<JackMine>();
        PlayerHealth player;
        GameObject pulse;
        int damage;
        float armedAt, trigger, radius, weakenTime, reduction;

        internal static void Plant(JackTackle source, PlayerHealth target, Vector3 point)
        {
            while (active.Count >= Mathf.Max(1, source.mineCap)) active[0].Burst(false);
            var mine = Instantiate(source.mineModel, point + Vector3.up * .025f, source.mineModel.transform.rotation)
                .AddComponent<JackMine>();
            mine.player = target;
            mine.pulse = source.shockWave;
            mine.damage = source.mineDamage;
            mine.trigger = source.mineTrigger;
            mine.radius = source.mineRadius;
            mine.armedAt = Time.time + source.armDelay;
            mine.weakenTime = source.weakenTime;
            mine.reduction = source.reduction;
            active.Add(mine);
        }

        void OnDisable() => active.Remove(this);

        void Update()
        {
            if (!player || player.isDead || Time.timeScale <= 0) return;
            if (Time.time < armedAt || !Near(trigger)) return;
            Burst(true);
        }

        bool Near(float range)
        {
            var delta = player.transform.position - transform.position;
            delta.y = 0;
            return delta.sqrMagnitude <= range * range &&
                !ArenaAim.Covered(transform.position + Vector3.up * .35f, delta);
        }

        void Burst(bool stepped)
        {
            enabled = false;
            JackTackle.Pulse(pulse, transform.position, radius);
            var sound = GameObject.Find("ExplosionSound");
            if (sound && sound.TryGetComponent<AudioSource>(out var speaker)) speaker.Play();
            if (stepped) ExplosionShake.Emit(.16f);
            if (player && !player.isDead && Near(radius))
            {
                player.TakeDamage(damage, gameObject);
                player.Weaken(weakenTime, reduction);
            }
            Destroy(gameObject);
        }
    }
}
