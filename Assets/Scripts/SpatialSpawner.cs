using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Zombtoy.Arena
{
    internal sealed class SpatialSpawner
    {
        internal const int Draws = 48, PathLimit = 6;
        internal const float Grace = 1f, ChildGrace = .75f, Temperature = .35f;

        [Serializable]
        internal struct Candidate
        {
            public Vector3 point;
            public float score, probability;
            public string reason;
            public bool inset;
        }

        [Serializable]
        internal sealed class Decision
        {
            public string type;
            public Vector3 player;
            public float distance, minimum, radius, time, pathLength;
            public int queries, winner = -1;
            public bool child;
            public List<Candidate> Samples = new List<Candidate>(Draws);
        }

        readonly struct Body
        {
            public readonly float radius, height, reach, speed;
            public Body(GameObject prefab)
            {
                var capsule = prefab.GetComponent<CapsuleCollider>();
                var agent = prefab.GetComponent<NavMeshAgent>();
                var scale = prefab.transform.localScale;
                float width = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                radius = (capsule.radius + new Vector2(capsule.center.x, capsule.center.z).magnitude) * width;
                radius = Mathf.Max(radius, agent.radius * width);
                height = Mathf.Max(2*radius, (capsule.center.y + capsule.height/2) * scale.y);
                var attack = prefab.GetComponent<SphereCollider>();
                reach = Mathf.Max(radius, attack != null && attack.enabled ? attack.radius * width : 0);
                speed = agent.speed;
            }
        }

        readonly struct Footprint
        {
            public readonly Vector3 position;
            public readonly float radius, time;
            public Footprint(Vector3 position, float radius)
            {
                this.position = position;
                this.radius = radius;
                time = Time.time;
            }
        }

        readonly Dictionary<GameObject, Body> bodies = new Dictionary<GameObject, Body>();
        readonly List<Footprint> recent = new List<Footprint>(32);
        readonly List<Footprint> batch = new List<Footprint>();
        readonly NavMeshPath path = new NavMeshPath();
        readonly System.Random ordinary, children;
        readonly Transform player;
        readonly List<int> pool = new List<int>(Draws);
        readonly Vector3[] corners = new Vector3[128];
        readonly Decision decision = new Decision();
        int frame = -1;

        internal ArenaSurface Surface { get; private set; }
        internal Decision Last => decision;
        internal int Accepted { get; private set; }
        internal int Deferred { get; private set; }
        internal event Action<Decision> Evaluated;

        internal SpatialSpawner(Transform player, int seed)
        {
            this.player = player;
            RebuildSurface();
            ordinary = new System.Random(seed ^ 0x31a9);
            children = new System.Random(seed ^ 0x5e17);
        }

        internal void RebuildSurface()
        {
            Surface = ArenaSurface.ReachableFrom(player.position);
            recent.Clear();
            batch.Clear();
            decision.Samples.Clear();
            decision.type = null;
            decision.queries = 0;
            decision.winner = -1;
        }

        static float Horizontal(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b;
            return Mathf.Sqrt(d.x*d.x + d.z*d.z);
        }

        // Search in a uniform disk for nearby group members and death reactions.
        static Vector3 Local(System.Random rng, Vector3 center, float range)
        {
            float r = Mathf.Sqrt((float)rng.NextDouble()) * range;
            float a = (float)rng.NextDouble() * 2 * Mathf.PI;
            return center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))*r;
        }

        bool Clear(Vector3 p, Body body)
        {
            // Include siblings that have not yet entered the physics world.
            foreach (var other in batch)
                if (Horizontal(p, other.position) < body.radius + other.radius + .25f) return false;
            // The legacy Planks collider sits slightly above the bake.
            if (!Physics.Raycast(p + Vector3.up*.2f, Vector3.down, out var support, .4f,
                ~0, QueryTriggerInteraction.Ignore) || support.normal.y < .95f || support.rigidbody != null)
                return false;
            float r = body.radius + .04f;
            Vector3 bottom = support.point + Vector3.up*(r+.03f);
            Vector3 top = bottom + Vector3.up*Mathf.Max(0, body.height-2*body.radius);
            return !Physics.CheckCapsule(bottom, top, r, ~0, QueryTriggerInteraction.Ignore);
        }

        float Score(Vector3 point, float distance, Body body, Vector3? group, bool child)
        {
            float scale = Surface.Scale;
            float preferred = Mathf.Max(decision.minimum, .41f * scale);
            float fit = 1 - Mathf.Clamp01(Mathf.Abs(distance-preferred) / (.36f * scale));
            float clearance = Physics.CheckSphere(point + Vector3.up*(body.radius+1.1f),
                body.radius + .9f, ~0, QueryTriggerInteraction.Ignore) ? 0 : 1;
            float penalty = 0;
            foreach (var old in recent)
            {
                float age = Mathf.Clamp01((Time.time - old.time)/12f);
                float closeness = 1 - Mathf.Clamp01(Horizontal(point, old.position)/(.16f*scale));
                penalty = Mathf.Max(penalty, (1-age)*closeness);
            }
            float cohesion = group.HasValue ? 1 - Mathf.Clamp01(Horizontal(point, group.Value)/6) : 0;
            return .7f*fit + .35f*clearance - .75f*penalty + (child ? 1.8f : 1.2f)*cohesion;
        }

        Candidate Inspect(Vector3 point, Body body, Vector3? center, bool child)
        {
            var sample = new Candidate { point = point, reason = "surface" };
            if (!NavMesh.SamplePosition(point, out var hit, .35f, ArenaSurface.Walkable)) return sample;
            point = sample.point = hit.position;
            float distance = Horizontal(point, decision.player);
            if (distance < decision.minimum) { sample.reason = "near"; return sample; }
            if (!child)
            {
                var bounds = new Bounds(point + Vector3.up*(body.height*.5f),
                    new Vector3(2*body.radius, body.height, 2*body.radius));
                sample.inset = !ArenaSurface.Outside(decision.player, bounds);
                if (sample.inset && !ArenaSurface.Outside(decision.player, bounds, .9f))
                { sample.reason = "view"; return sample; }
            }
            if (!Clear(point, body)) { sample.reason = "blocked"; return sample; }
            sample.score = Score(point, distance, body, center, child);
            sample.reason = "eligible";
            return sample;
        }

        // Softmax draw without replacement. If the winning path fails,
        // retry within the same tier before considering inset positions.
        int Draw(System.Random rng)
        {
            float peak = float.NegativeInfinity;
            foreach (int i in pool) peak = Mathf.Max(peak, decision.Samples[i].score);
            double total = 0;
            foreach (int i in pool) total += Math.Exp((decision.Samples[i].score-peak)/Temperature);
            double threshold = rng.NextDouble();
            int selected = -1;
            foreach (int i in pool)
            {
                var sample = decision.Samples[i];
                double p = Math.Exp((sample.score-peak)/Temperature)/total;
                sample.probability = (float)p;
                decision.Samples[i] = sample;
                threshold -= p;
                if (threshold <= 0 && selected == -1) selected = i;
            }
            return selected == -1 ? pool[pool.Count-1] : selected;
        }

        bool Complete(Vector3 point, Vector3 target)
        {
            decision.queries++;
            if (!NavMesh.CalculatePath(point, target, ArenaSurface.Walkable, path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;
            int n = path.GetCornersNonAlloc(corners);
            if (n < 2 || n == corners.Length || (corners[n-1]-target).sqrMagnitude > .04f) return false;
            decision.pathLength = 0;
            for (int j = 1; j < n; j++) decision.pathLength += Vector3.Distance(corners[j-1], corners[j]);
            return true;
        }

        internal bool Choose(GameObject prefab, Vector3? center, bool child, out Vector3 position)
        {
            position = default;
            if (frame != Time.frameCount) { batch.Clear(); frame = Time.frameCount; }
            if (!bodies.TryGetValue(prefab, out var body)) bodies.Add(prefab, body = new Body(prefab));
            var rng = child ? children : ordinary;
            decision.type = prefab.name;
            decision.player = player.position;
            decision.child = child;
            decision.time = Time.time;
            decision.Samples.Clear();
            decision.radius = body.radius;
            decision.distance = decision.pathLength = decision.queries = 0;
            decision.winner = -1;
            decision.minimum = Mathf.Max(child ? 4 : 6, body.reach + .6f + body.speed*(child ? ChildGrace : Grace));
            if (Surface.Area > 0 && NavMesh.SamplePosition(player.position, out var target, 2, ArenaSurface.Walkable))
            {
                for (int i = 0; i < Draws; i++)
                {
                    Vector3 point;
                    if (center.HasValue && (child || i < Draws/2))
                    {
                        Vector3 origin = center.Value;
                        origin.y = target.position.y;
                        point = child && i == 0 ? origin : Local(rng, origin, child ? 6 : 4);
                    }
                    else if (!Surface.Sample(rng, out point)) break;
                    decision.Samples.Add(Inspect(point, body, center, child));
                }

                for (int tier = 0; tier < 2; tier++)
                {
                    pool.Clear();
                    for (int i = 0; i < decision.Samples.Count; i++)
                    {
                        var sample = decision.Samples[i];
                        if (sample.reason == "eligible" && sample.inset == (tier == 1)) pool.Add(i);
                    }
                    while (pool.Count > 0 && decision.queries < PathLimit)
                    {
                        int index = Draw(rng);
                        var sample = decision.Samples[index];
                        // Recheck immediately before the synchronous admission.
                        if (Complete(sample.point, target.position) && Clear(sample.point, body) &&
                            Horizontal(sample.point, player.position) >= decision.minimum)
                        {
                            position = sample.point;
                            decision.winner = index;
                            decision.distance = Horizontal(position, player.position);
                            var footprint = new Footprint(position, body.radius);
                            batch.Add(footprint);
                            if (recent.Count == 32) recent.RemoveAt(0);
                            recent.Add(footprint);
                            Accepted++;
                            Evaluated?.Invoke(decision);
                            return true;
                        }
                        sample.reason = "recheck";
                        sample.probability = 0;
                        decision.Samples[index] = sample;
                        pool.Remove(index);
                    }
                }
            }
            Deferred++;
            Evaluated?.Invoke(decision);
            return false;
        }
    }
}
