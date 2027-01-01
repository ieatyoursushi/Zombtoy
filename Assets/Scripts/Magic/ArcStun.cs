using UnityEngine;
using UnityEngine.AI;

public sealed class ArcStun : MonoBehaviour
{
    EnemyHealth health;
    NavMeshAgent agent;
    Animator anim;
    LineRenderer bolt;
    AudioSource crackle;
    bool wasStopped;
    float oldSpeed, next;

    public static void Apply(EnemyHealth victim, SpellDefinition spell, bool sound)
    {
        if (victim.ImmuneToControl) return;
        float seconds = spell.stunSeconds * (victim.sizeClass == EnemyHealth.Weight.Titan ?
            spell.titanStun : victim.sizeClass == EnemyHealth.Weight.Giant ? spell.giantStun : 1);
        if (seconds <= 0) return;
        // Return movement ownership before remembering the pre-stun agent state.
        if (victim.TryGetComponent<SelfDestruct>(out var duck) && duck.IsArming) duck.ResetFuse();
        if (!victim.TryGetComponent<ArcStun>(out var stun)) stun = victim.gameObject.AddComponent<ArcStun>();
        victim.stunnedUntil = Mathf.Max(victim.stunnedUntil, Time.time + seconds);
        stun.StartStun(victim,spell,sound);
    }

    void StartStun(EnemyHealth victim, SpellDefinition spell,bool sound)
    {
        if (!bolt)
        {
            health=victim;
            agent=GetComponent<NavMeshAgent>();
            anim=GetComponentInChildren<Animator>();
            bolt=new GameObject("Static").AddComponent<LineRenderer>();
            bolt.transform.SetParent(transform,false);
            bolt.sharedMaterial=spell.arcMaterial;
            bolt.positionCount=15;
            bolt.startWidth=.066f;
            bolt.endWidth=.018f;
        }
        if (!enabled || !bolt.enabled || next==0)
        {
            wasStopped=agent && agent.isOnNavMesh && agent.isStopped;
            if (anim) { oldSpeed=anim.speed; anim.speed=0; }
        }
        if (sound && spell.castSound)
        {
            if (!crackle) crackle=bolt.gameObject.AddComponent<AudioSource>();
            crackle.clip=spell.castSound;
            crackle.pitch=1.32f;
            crackle.volume=.085f;
            crackle.loop=true;
            if (!crackle.isPlaying) crackle.PlayDelayed(.32f);
        }
        enabled=true;
        bolt.enabled=true;
        Tick();
    }
    void Update() => Tick();
    void Tick()
    {
        if (health.isDead || !health.Stunned) { enabled=false; return; }
        if (agent && agent.isOnNavMesh) { agent.isStopped=true; agent.velocity=Vector3.zero; }
        if (Time.time < next) return;
        next=Time.time+.065f;
        float radius=agent ? Mathf.Max(.48f,agent.radius+.14f) : .56f;
        float h=agent ? Mathf.Max(1,agent.height) : 1.5f;
        for(int i=0;i<bolt.positionCount;i++)
        {
            float a=Time.time*19+i*.73f;
            bolt.SetPosition(i,transform.position+new Vector3(Mathf.Sin(a)*radius,
                h*(.22f+.72f*i/14f+.16f*Mathf.Cos(3.5f*a)),Mathf.Cos(a)*radius));
        }
    }
    void OnDisable()
    {
        if (agent && agent.isOnNavMesh) agent.isStopped=wasStopped;
        if (anim) anim.speed=oldSpeed;
        if (bolt) bolt.enabled=false;
        if (crackle) crackle.Stop();
    }
}
