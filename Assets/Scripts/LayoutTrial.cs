#if ARENA_PROBE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Zombtoy.Arena;
using static UnityEngine.Object;

// Isolated player only. No scheduling or difficulty changes in a normal run.
static class LayoutTrial
{
    static void Check(bool value, string detail)
    {
        if (!value) throw new Exception("Traversal regression: " + detail);
    }

    static bool Obstacle(Collider c) => c.transform.root.name == "Environment" && c.name != "Planks";

    static Vector3 Ground(Vector3 p)
    {
        p.y = .08f;
        Check(NavMesh.SamplePosition(p, out var hit, .12f, ArenaSurface.Walkable), "off floor " + p);
        return hit.position;
    }

    public static IEnumerator Run(PlayerHealth player, string output)
    {
        var manager = EnemyManager.Instance;
        manager.Roster.Director.Finish();
        manager.Roster.Director = null;
        var layout = FindFirstObjectByType<ArenaLayout>();
        var surface = manager.Roster.Spatial.Surface;
        Check(layout.openingAgents.Length == 2 && layout.openingAgents.All(a => a.enabled && a.isOnNavMesh),
            "opening agents");
        Check(Math.Abs(surface.Area - 3707.52) <= 185.376, "connected area " + surface.Area);
        var path = new NavMeshPath();
        var origin = Ground(player.transform.position);
        int pickups = 0;
        foreach (var items in FindObjectsByType<ItemManager>(FindObjectsSortMode.None))
        {
            foreach (var anchor in items.spawnPoints)
            {
                var p = Ground(anchor.position);
                Check(NavMesh.CalculatePath(origin,p,ArenaSurface.Walkable,path) &&
                    path.status == NavMeshPathStatus.PathComplete, "pickup path " + p);
                Check(!Physics.OverlapCapsule(p+Vector3.up*.75f,p+Vector3.up,.71f,
                    ~0,QueryTriggerInteraction.Ignore).Any(Obstacle), "pickup body " + p);
                Check(Physics.Raycast(p + Vector3.up*15, Vector3.down, 20, 1<<8), "aim plane " + p);
                pickups++;
            }
        }
        Check(pickups == 24, "pickup count");
        var rails = layout.GetComponentsInChildren<BoxCollider>().Where(c => c.name == "Boundary").ToArray();
        Check(rails.Length == 4, "rails");
        foreach (var rail in rails)
        {
            float distance = 24.5f * ArenaLayout.Scale;
            for (int i = -16; i <= 16; i++)
            {
                var p = Vector3.up + rail.transform.right * (i*distance/16);
                Check(rail.Raycast(new Ray(p,rail.transform.forward),out var hit,40) &&
                    Mathf.Abs(hit.distance-distance)<.01f, "boundary " + p);
            }
        }
        foreach (var t in surface.Triangles)
        {
            var p = (t.A+t.B+t.C)/3;
            Check(Mathf.Abs(p.x)+Mathf.Abs(p.z) < 47 && Physics.Raycast(p+Vector3.up*.2f,Vector3.down,
                out var hit,.4f,1<<9,QueryTriggerInteraction.Ignore) && hit.collider.name=="Planks", "support " + p);
        }
        var titan = FindFirstObjectByType<EnemyTargetShooting>().gameObject;
        var clown = FindFirstObjectByType<EnemyShooting>().gameObject;
        clown.SetActive(false);
        titan.SetActive(false);
        player.currentHealth = player.startingHealth = 100000;
        var rows = SpatialTrial.Rows(manager);
        var giant = Instantiate(rows.Single(r => r.enemyPrefab.name == "Giant Hellephant").enemyPrefab,
            Ground(Vector3.left*36), Quaternion.identity);
        int pursuits = 0;
        foreach (var actor in new[] { giant, titan })
        {
            actor.SetActive(true);
            var agent = actor.GetComponent<NavMeshAgent>();
            var capsule = actor.GetComponent<CapsuleCollider>();
            float radius = capsule.radius * actor.transform.lossyScale.x;
            Check(radius >= 2.2f, "unexpected large enemy profile");
            foreach (var axis in new[] { Vector3.left,Vector3.right,Vector3.forward,Vector3.back })
            {
                var start = Ground(axis*36);
                Check(!Physics.SphereCastAll(start + Vector3.up*radius,radius,-axis,36,~0,
                    QueryTriggerInteraction.Ignore).Any(h => Obstacle(h.collider)), "wide lane " + axis);
                Check(agent.Warp(start), "warp " + actor.name);
                float deadline = Time.time + 30;
                while (Vector3.Distance(actor.transform.position,player.transform.position)>4)
                {
                    yield return null;
                    Check(agent.isOnNavMesh && Time.time<deadline,
                        actor.name+" stuck from "+start+" at "+actor.transform.position);
                }
                pursuits++;
            }
            actor.SetActive(false);
        }

        // Drive the real player body through both exits on either side of the four inner props.
        var body = player.GetComponent<Rigidbody>();
        player.GetComponent<PlayerMovement>().enabled = false;
        var tick = new WaitForFixedUpdate();
        var lens = Camera.main;
        var offset = lens.transform.position - player.transform.position;
        int legs = 0;
        foreach (int x in new[] {-1,1})
        foreach (int z in new[] {-1,1})
        {
            foreach (var corner in new[] { new Vector3(x*16,0,0), new Vector3(x*16,0,z*15),
                new Vector3(0,0,z*15), Vector3.zero })
            {
                float deadline = Time.time+6;
                while (Vector3.Distance(body.position,corner)>.25f)
                {
                    var goal = new Vector3(corner.x,body.position.y,corner.z);
                    body.MovePosition(Vector3.MoveTowards(body.position,goal,6*Time.fixedDeltaTime));
                    yield return tick;
                    Check(Time.time<deadline && Mathf.Abs(body.position.y)<.24f, "player "+body.position+" toward "+corner);
                }
                yield return new WaitForSeconds(.8f);
                Check((lens.transform.position - body.position - offset).magnitude < .2f, "camera follow");
                legs++;
            }
        }
        Check(FindObjectsByType<HealthPotion>(FindObjectsSortMode.None).Any(i=>i.gameObjectSpawnPoint) &&
            FindObjectsByType<AmmoItem>(FindObjectsSortMode.None).Any(i=>i.gameObjectSpawnPoint), "live pickups");
        File.WriteAllText(output, $"PASS {layout.Active} pickups={pickups} pursuits={pursuits} legs={legs}");
        Application.Quit(0);
    }
}
#endif
