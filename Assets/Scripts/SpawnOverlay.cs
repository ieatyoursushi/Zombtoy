using UnityEngine;

namespace Zombtoy.Arena
{
    // Read-only projection of the most recent decision. Never samples a random stream.
    internal sealed class SpawnOverlay
    {
        readonly SpatialSpawner source;
        readonly Vector3 center;
        readonly float span;
        bool visible;
        Texture2D ground;
        GUIStyle text;
        static readonly Color Mint = new Color(.41f, 1, .78f);
        static readonly Color Amber = new Color(1, .76f, .32f);
        static readonly Color Rose = new Color(.98f, .4f, .52f);
        static readonly Color White = new Color(.93f, .96f, 1);
        const int Resolution = 320;

        public SpawnOverlay(SpatialSpawner source)
        {
            this.source = source;
            var bounds = source.Surface.Bounds;
            center = bounds.center;
            span = Mathf.Max(1, bounds.size.x, bounds.size.z)*1.05f;
            visible = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-spawnMap") >= 0;
        }

        internal void Toggle() => visible = !visible;
        public void Dispose()
        {
            if (ground != null) Object.Destroy(ground);
        }

        Vector2 Project(Vector3 v) => new Vector2(.5f + (v.x-center.x)/span, .5f + (v.z-center.z)/span);
        static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;

        Texture2D DrawGround()
        {
            var pixels = new Color32[Resolution*Resolution];
            foreach (var triangle in source.Surface.Triangles)
            {
                var a = Project(triangle.A)*Resolution;
                var b = Project(triangle.B)*Resolution;
                var c = Project(triangle.C)*Resolution;
                var min = Vector2.Min(a, Vector2.Min(b,c));
                var max = Vector2.Max(a, Vector2.Max(b,c));
                float sign = Mathf.Sign(Cross(b-a, c-a));
                for (int y=(int)min.y; y<=max.y; y++)
                for (int x=(int)min.x; x<=max.x; x++)
                {
                    var p = new Vector2(x+.5f,y+.5f);
                    if (Cross(b-a,p-a)*sign >= 0 && Cross(c-b,p-b)*sign >= 0 && Cross(a-c,p-c)*sign >= 0)
                        pixels[y*Resolution+x] = new Color32(39,62,77,255);
                }
            }
            var texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        public void Draw(ArenaRoster roster)
        {
            if (!visible || Event.current.type != EventType.Repaint) return;
            if (ground == null) ground = DrawGround();
            if (text == null) text = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
            var color = GUI.color;
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.height / 700f, Screen.width / 1120f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width - 306 * scale, (Screen.height - 454 * scale) * .5f, 0),
                Quaternion.identity, Vector3.one*scale);
            void Box(Rect r, Color ink)
            {
                GUI.color = ink;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
            }
            void Label(float x, float y, string value, Color ink)
            {
                GUI.color = Color.white;
                text.normal.textColor = ink;
                GUI.Label(new Rect(x,y,276,22),value,text);
            }
            void Mark(Vector3 point, int size, Color ink)
            {
                var p = Project(point);
                Box(new Rect(16+p.x*252-size/2, 40+(1-p.y)*252-size/2, size, size), ink);
            }

            Box(new Rect(0, 0, 284, 454), new Color(.035f, .05f, .09f, .95f));
            Box(new Rect(0,0,284,3),Mint);
            Label(14,10,"SPAWN MAP     /     F6 to hide",Mint);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(16,40,252,252),ground);
            var d = source.Last;
            int eligible = 0;
            foreach (var sample in d.Samples)
            {
                bool ok = sample.probability > 0;
                if (ok) eligible++;
                Mark(sample.point, ok ? 5 : 3, ok ? Amber : Rose);
            }
            if (d.type != null) Mark(d.player,9,White);
            if (d.type != null && d.winner >= 0)
            {
                var p = d.Samples[d.winner].point;
                Mark(p,13,Color.black);
                Mark(p,9,Mint);
            }
            Label(14,298,"Player",White);
            Label(69,298,"Skipped",Rose);
            Label(137,298,"Pool",Amber);
            Label(188,298,"Chosen",Mint);
            string result = d.winner < 0 ? "deferred" : $"{d.distance:F1} units";
            Label(14,325,d.type == null ? "Waiting for the first draw" : $"{d.type}   /   {result}",White);
            Label(14,347,$"{eligible} in pool    {d.queries} {(d.queries == 1 ? "path" : "paths")}    {d.Samples.Count} draws",White);
            Label(14,370,$"{source.Accepted} placed    {source.Deferred} deferred",Mint);
            var director = roster.Director;
            if (director != null)
            {
                var pop = roster.Population;
                var phase = director.Current.Phase;
                string mode = director.Policy is NumberedWaves wave
                    ? $"Wave {wave.Wave}    {(phase == Phase.Wave ? $"{wave.Remaining}/{wave.Allocation} to deploy" : phase.ToString())}"
                    : $"{director.Mode}    {phase}";
                Label(14, 395, mode, Mint);
                string feedback = director.Policy is Adaptive a ? $"    Signal {a.Smoothed:F2}" : "";
                Label(14, 417, $"Threat {pop.Threat}/{pop.Target}    +{pop.Overflow} excess{feedback}", White);
            }
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
