using System;
using UnityEngine;
using UnityEngine.AI;

namespace Zombtoy.Arena
{
    // Level1 only. Install one ground layer before the authored agents and sceneLoaded.
    [DefaultExecutionOrder(-10000)]
    public sealed class ArenaLayout : MonoBehaviour
    {
        public enum Room { MostlyOpen, DistributedCover, Original }
        public NavMeshData original, open, cover;
        public GameObject nightlight;
        public Room Active { get; private set; }
        NavMeshDataInstance installed;
        Renderer[] tallProps;
        Transform player;
        Camera lens;
        readonly System.Collections.Generic.List<BoxCollider> managerBoxes = new();
        public NavMeshAgent[] openingAgents;

        internal static Room Selection()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-originalArena") >= 0) return Room.Original;
            if (Array.IndexOf(args, "-coverArena") >= 0) return Room.DistributedCover;
#if UNITY_EDITOR
            return (Room)UnityEditor.SessionState.GetInt("Zombtoy.Level1", 0);
#else
            return Room.MostlyOpen;
#endif
        }

        void Awake()
        {
            ArenaRun.Begin();
            Active = ArenaRun.Settings?.Room ?? Selection();
            if (Active != Room.Original)
            {
                Arrange(Active);
                PlaceSupplies();
                lens = Camera.main;
                player = GameObject.FindGameObjectWithTag("Player").transform;
                tallProps = Array.ConvertAll(new[] { "Stool", "Dollhouse", "Drawers", "Bat" },
                    name => transform.Find(name).GetComponent<Renderer>());
                // This persistent manager carries an invisible solid box at the old wall.
                foreach (var manager in FindObjectsByType<EnemyManager>(FindObjectsSortMode.None))
                {
                    if (!manager.TryGetComponent<BoxCollider>(out var box) || !box.enabled) continue;
                    box.enabled = false;
                    managerBoxes.Add(box);
                }
                Physics.SyncTransforms();
            }
            installed = NavMesh.AddNavMeshData(Data(Active));
            if (!installed.valid) throw new InvalidOperationException("Missing navigation for " + Active);
            AddManaSupplies();
            // Native components can register before any managed Awake, regardless of execution order.
            foreach (var agent in openingAgents)
            {
#if ARENA_PROBE
                // Only the historical split and clearance fixtures need the retired actors.
                if (Environment.GetEnvironmentVariable("ARENA_SPLIT") == "1" ||
                    Environment.GetEnvironmentVariable("ARENA_TRAVERSAL") == "1")
                    agent.gameObject.SetActive(true);
#endif
                if (agent.gameObject.activeSelf) agent.enabled = true;
            }
        }

        public NavMeshData Data(Room room) => room == Room.Original ? original :
            room == Room.DistributedCover ? cover : open;

        // Cut away tall silhouettes only along the live view ray to the player's head.
        // Movement, shooting, the default spawn frustum and both camera modes stay independent.
        void LateUpdate()
        {
            if (!player || !lens) return;
            var head = player.position + Vector3.up * 1.35f;
            var toEye = lens.orthographic ? -lens.transform.forward : (lens.transform.position - head).normalized;
            foreach (var prop in tallProps)
            {
                var t = prop.transform;
                var ray = new Ray(t.InverseTransformPoint(head), t.InverseTransformVector(toEye));
                prop.forceRenderingOff = prop.localBounds.IntersectRay(ray);
            }
        }

        void OnDestroy()
        {
            if (installed.valid) installed.Remove();
            foreach (var box in managerBoxes) if (box) box.enabled = true;
        }

        // Same construction for editor bake and play. Always start from the untouched scene.
        public const float Scale = 1.3575f;
        public void Arrange(Room room)
        {
            bool tactical = room == Room.DistributedCover;
            var floor = transform.Find("Floor/Planks").parent;
            var wall = transform.Find("Wall/Stars").parent;
            foreach (var t in new[] { floor, wall })
            {
                t.position *= Scale;
                t.localScale = new Vector3(Scale, 1, Scale);
            }
            foreach (Transform t in transform)
            {
                if (t.name == "LevelExtent") t.gameObject.SetActive(false);
                if (t.name == "Wall" && t != wall) t.gameObject.SetActive(false);
                if (t.name == "Floor" && t != floor)
                {
                    // Mouse aim plane extends beyond even the two nearest corners.
                    t.position = Vector3.down * .01f;
                    t.localScale = new Vector3(200, 200, 1);
                }
            }
            foreach (var c in wall.GetComponentsInChildren<Collider>()) c.enabled = false;
            for (int i = 0; i < 4; i++)
            {
                var edge = new GameObject("Boundary") { layer = gameObject.layer };
                edge.transform.SetParent(transform, false);
                edge.transform.rotation = Quaternion.Euler(0, 45+90*i, 0);
                edge.transform.position = edge.transform.forward * (24.5f*Scale + .5f) + Vector3.up*4;
                edge.AddComponent<BoxCollider>().size = new Vector3(50*Scale+2, 8, 1);
            }

            // Tall silhouettes occupy the far rim. Keep both axial lanes open for large toys.
            void Place(string name, float x, float z, float size = 1, float turn = 0, bool copy = false)
            {
                var t = transform.Find(name);
                if (copy)
                {
                    t = Instantiate(t, transform);
                    t.name = name + " II";
                }
                t.position = new Vector3(x, t.position.y, z);
                t.localScale *= size;
                t.Rotate(0, turn, 0, Space.World);
            }
            Place("Dollhouse", -30, 10, 1.14f);
            Place("Drawers", 8, 32, 1.18f);
            Place("Bat", 34, 9, 1.08f);
            Place("Clock", 20, 21);
            Place("Stool", -13, 24, 1.1f);
            Place("Robot", tactical ? -9 : -21, tactical ? 9 : 15);
            Place("Firetruck", tactical ? 9 : 26, tactical ? 8 : 11);
            Place("Hearse", tactical ? -8 : -23, tactical ? -9 : -12);
            Place("Train", tactical ? 9 : 23, tactical ? -8 : -10);
            Place("Arches", tactical ? -22 : -32, -7);
            Place("SpinningTop", -7, tactical ? -22 : -30);
            Place("Blox", tactical ? 17 : 14, -20);
            Place("Blox", -13, -22.5f, 1, 90, true);
            Place("Robot", 12, 20, 1, 110, true);
            Place("Train", -7, 34, 1, 80, true);
            Place("Firetruck", 33, -8, 1, 40, true);
            Place("Arches", 8, -32, 1, 120, true);

            // Small, moulded star lamps mark opposite flanks in different colours.
            Lamp(-36, 5, 20, false);
            Lamp(-19, -17, -25, false);
            Lamp(-6, -36, 14, false);
            Lamp(-4, 38, -12, false);
            Lamp(31, 7, -24, true);
            Lamp(22, -16, 25, true);
            Lamp(6, -36, -16, true);
            Lamp(15, 24, 10, true);
        }

        void Lamp(float x, float z, float yaw, bool pink)
        {
            var lamp = Instantiate(nightlight, new Vector3(x,.075f,z), Quaternion.Euler(0,yaw,0), transform);
            if (!pink) return;
            var color = new Color(1,.095f,.4f);
            lamp.GetComponentInChildren<Light>().color = color;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_EmissionColor", color);
            lamp.GetComponent<MeshRenderer>().SetPropertyBlock(tint, 2);
        }

        void AddManaSupplies()
        {
            var catalog = EquipmentCatalog.Current;
            if (!catalog || !catalog.manaBottle) return;
            var hero = GameObject.FindGameObjectWithTag("Player");
            var points = new System.Collections.Generic.List<Transform>();
            var path = new NavMeshPath();
            // Separate anchors and manager keep both original supply budgets intact.
            Vector2[] locations = { new(-6, 4), new(4, 7), new(-7,-9), new(12,-4),
                new(0, 24), new(17, 10), new(-14, -15), new(13,-21), new(-25,9), new(26,-12) };
            foreach (var v in locations)
            {
                if (!NavMesh.SamplePosition(new Vector3(v.x, 0, v.y), out var hit, 2, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(hero.transform.position, hit.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                var anchor = new GameObject("Mana point").transform;
                anchor.SetParent(transform);
                anchor.position = hit.position + Vector3.up * .42f;
                points.Add(anchor);
            }
            var manager = new GameObject("Mana supplies").AddComponent<ItemManager>();
            manager.playerHealth = hero.GetComponent<PlayerHealth>();
            manager.spawnPoints = points.ToArray();
            manager.item = catalog.manaBottle.gameObject;
            manager.spawnTime = 7;
            manager.MaximumItemNumber = 3;
        }

        static void PlaceSupplies()
        {
            Vector2[] health = {
                new(-8,0), new(8,0), new(0,17), new(0,-12), new(20,-5),
                new(0,-36), new(0,35), new(-18,6), new(36,0), new(-36,0)
            };
            Vector2[] ammo = {
                new(-5,-4), new(6,-4), new(5,15), new(-4,-16), new(21,6),
                new(7,-19), new(-5,21), new(-24,3), new(29,0), new(20,13),
                new(0,5), new(-15,-4), new(0,-27), new(-24,0)
            };
            foreach (var manager in FindObjectsByType<ItemManager>(FindObjectsSortMode.None))
            {
                var points = manager.item.GetComponent<HealthPotion>() ? health : ammo;
                for (int i = 0; i < manager.spawnPoints.Length; i++)
                {
                    var anchor = manager.spawnPoints[i];
                    anchor.position = new Vector3(points[i].x, anchor.position.y, points[i].y);
                }
            }
        }
    }
}
