using UnityEngine;
using UnityEngine.AI;

// A light enemy can be inside more than one vortex when a designer reduces the cooldown.
public sealed class TornadoPull : MonoBehaviour
{
    int sources;
    NavMeshAgent agent;
    Rigidbody body;
    RigidbodyConstraints previous;
    bool resume;

    public void Enter()
    {
        if (sources++ > 0) return;
        agent = GetComponent<NavMeshAgent>();
        resume = agent && agent.enabled && agent.isOnNavMesh;
        if (resume) agent.enabled = false;
        body = GetComponent<Rigidbody>();
        if (!body) return;
        previous = body.constraints;
        body.constraints &= ~(RigidbodyConstraints.FreezePositionY |
                              RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ);
    }

    public void Exit()
    {
        if (sources == 0 || --sources != 0) return;
        if (body) body.constraints = previous;
        if (resume && agent && gameObject.activeInHierarchy && !GetComponent<EnemyHealth>().isDead)
            agent.enabled = true;
    }
}
