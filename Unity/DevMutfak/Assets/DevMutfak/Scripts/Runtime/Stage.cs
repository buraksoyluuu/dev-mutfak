using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Sahnenin duran kısmı: kamera, ışık, üç kat manzarası, bant, kazan, tezgâh, satıcı ahtapot, yan sandık.</summary>
    public sealed class Stage
    {
        public readonly Camera Cam; public readonly Transform Root, Belt, Pot, Counter, Side; public readonly float BeltLength; public Vector3 PotMouth { get; private set; } // bant uzayında (sağ el)
        public float PotSize { get; private set; } = 1; public Sparks IslandFx; public bool Away; private readonly Transform[] _far = new Transform[3]; private Transform _farWheel; public static readonly Vector3 RivalAt = new Vector3(-2.62f, 0, -2.3f); public float PotKick, Heat, Swirl, Foam; public bool FoamReady; public int JuiceFood = -1; public float JuiceLevel;
        public static readonly float[] SpotX = { .95f, -.55f, -2.05f }; public static readonly Vector3 PotAt = new Vector3(-.35f, 0, 1.05f), CrateTop = new Vector3(2.5f, 1.4f, -1.2f);
        private static readonly string[] Tier = { "#5b4bb0", "#12857f", "#c9562a", "#b8386a", "#2b56b0", "#c9922a" };
        private static readonly string[][] Themes = { new[] { "#1597b0", "#f6d59a", "#8ee6d3", "#27bcc4", "#0f86a8", "#ffe2b0" }, new[] { "#2c6f63", "#a9c77a", "#9cc9a0", "#3f9184", "#1d5a58", "#ffeab8" }, new[] { "#4f86ad", "#f7fbff", "#c4e6f0", "#6fb0cf", "#34698f", "#f2f0ff" } };

        private readonly Light _sun; private readonly Material _ground, _sea, _potM, _juiceM; private readonly Transform[] _env = new Transform[3]; private readonly Transform[] _rings = new Transform[4], _flames = new Transform[8], _bub = new Transform[7]; private readonly List<Transform> _palms = new List<Transform>();
        private readonly Material _swirlM, _foamM; private readonly Transform _swirl, _foamT, _spoon; private float _spin, _foamS; private readonly Transform _juice, _potFace, _oct, _heap; private readonly List<Transform> _oarm = new List<Transform>(), _slats = new List<Transform>(); private float _potSq, _octSq, _octV, _heatShown; private readonly float[] _armK = new float[8]; private int _armN = 2, _armI; private float _slat;

        public Stage()
        {
            Root = new GameObject("Sahne").transform; Cam = Object.FindObjectOfType<Camera>(); if (!Cam) Cam = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.nearClipPlane = .5f; Cam.farClipPlane = 80; Cam.allowHDR = false; Cam.allowMSAA = true;
            var old = Object.FindObjectOfType<Light>(); _sun = old ? old : new GameObject("Gunes", typeof(Light)).GetComponent<Light>(); _sun.type = LightType.Directional; _sun.intensity = 1.25f; _sun.shadows = LightShadows.Soft; _sun.shadowStrength = .62f; _sun.shadowBias = .04f; _sun.shadowNormalBias = .3f; _sun.transform.rotation = Quaternion.LookRotation(Art.V(8, -13, -5));
            RenderSettings.fog = false;

            _ground = Art.NewLit(false); _ground.SetFloat("_Grain", .13f); _ground.SetVector("_GrainScale", new Vector4(9, 9, 22, 0)); _ground.SetFloat("_Rim", 0); BuildIsland();
            _sea = new Material(Resources.Load<Shader>("Shaders/DMWater")); var sea = Art.Node("deniz", Root, 0, -.2f, 0); Art.Put(sea, new MeshMaker().Face(Color.white, 0, new Vector3(-45, 0, -45), new Vector3(-45, 0, 45), new Vector3(45, 0, 45), Vector3.up).Face(Color.white, 0, new Vector3(-45, 0, -45), new Vector3(45, 0, 45), new Vector3(45, 0, -45), Vector3.up).Build("deniz"), _sea, false);
            BuildPier(); for (int i = 0; i < 3; i++) _env[i] = Art.Node("manzara" + i, Root); Beach(_env[0]); Forest(_env[1]); Snow(_env[2]);

            // bant: yerel +z (sağ el) aşağı akış yönü
            Vector3 a = Art.V(1.1f, 3.3f, -9.6f), b = Art.V(-.15f, 2.15f, -.75f); BeltLength = (a - b).magnitude; Belt = new GameObject("Bant").transform; Belt.SetParent(Root, false); Belt.localPosition = a; Belt.localRotation = Quaternion.LookRotation(a - b, Vector3.up); BuildBelt();
            // kazan
            Pot = Art.Node("Kazan", Root, PotAt.x, PotAt.y, PotAt.z); Art.Contact(Pot, 0, .03f, 0, 3.7f); _potM = Art.NewLit(true); _potM.SetFloat("_Grain", .03f);
            var prof = Curve(new[] { new Vector2(.01f, .12f), new Vector2(.8f, .14f), new Vector2(1.12f, .4f), new Vector2(1.22f, .8f), new Vector2(1.12f, 1.2f), new Vector2(1, 1.4f), new Vector2(1.12f, 1.52f), new Vector2(1.16f, 1.6f), new Vector2(1.05f, 1.62f), new Vector2(.94f, 1.5f), new Vector2(.92f, 1.3f) }, 36);
            Art.Put(Art.Node("govde", Pot), new MeshMaker().Turn(Color.white, .8f, prof, 40).Build("kazan"), _potM);
            Color gold = Art.Hex("#e0ab47"), ink = Art.Hex("#2a1238"); var pm = new MeshMaker(); foreach (int s in new[] { -1, 1 }) pm.Ring(gold, .9f, s * 1.25f, 1.02f, 0, .24f, .08f, Art.Rot(0, .31f, 0), 1, 18);
            for (int i = 0; i < 9; i++) { float q = i / 9f * Mathf.PI * 2; pm.Ball(Art.Hex(i % 2 == 0 ? "#a5673f" : "#8d5636"), .15f, Mathf.Cos(q) * .95f, .1f, Mathf.Sin(q) * .95f, .2f, .16f, .2f, seg: 10); }
            pm.Rod(Art.Hex("#2b2350"), .2f, 0, .34f, 0, 1.02f, .98f, .04f, null, 28); Art.Model("ayak", Pot, pm); _potFace = Art.Node("yuz", Pot, 0, .9f, 1.1f); var f = new MeshMaker(); foreach (int s in new[] { -1, 1 }) f.Ball(Color.white, .7f, s * .34f, .05f, 0, .2f, .24f, .12f).Ball(ink, .9f, s * .32f, .05f, .1f, .11f, .14f, .06f).Ball(Color.white, 0, s * .32f + .04f, .11f, .16f, .035f, seg: 8).Ball(Art.Hex("#ff9fd0"), .1f, s * .62f, -.2f, -.08f, .13f, .08f, .05f, seg: 10);
            f.Ring(ink, .5f, 0, -.18f, .11f, .16f, .045f, Art.Rot(0, 0, Mathf.PI), .5f, 14); Art.Put(_potFace, f.Build("yuz"), Art.Lit, false);
            float[] ry = { .5f, .8f, 1.1f, 1.3f }, rr = { 1.17f, 1.25f, 1.17f, 1.08f }; for (int i = 0; i < 4; i++) _rings[i] = Art.Model("halka", Pot, new MeshMaker().Ring(gold, .95f, 0, ry[i], 0, rr[i], .055f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 36));
            _juiceM = Art.NewLit(false); _juice = Art.Node("su", Pot, 0, .6f, 0); Art.Put(_juice, new MeshMaker().Rod(Color.white, .85f, 0, 0, 0, 1, 1, .02f, null, 32).Build("su"), _juiceM, false); var bm = new MeshMaker().Ball(Color.white, .9f, 0, 0, 0, 1, seg: 10).Build("kopuk"); for (int i = 0; i < _bub.Length; i++) { _bub[i] = Art.Node("kopuk", _juice); Art.Put(_bub[i], bm, _juiceM, false); }
            // karıştırma: girdap kolları, köpük halkası, kepçe
            _swirlM = Art.NewLit(true); var sw = new MeshMaker(); for (int k = 0; k < 4; k++) for (int i = 0; i < 14; i++) { Vector3 S(float t, float w) { float sa = k * Mathf.PI / 2 + t * 3.4f, r = .1f + t * .84f; return new Vector3(Mathf.Cos(sa) * (r + w), .015f, Mathf.Sin(sa) * (r + w)); } float t0 = i / 14f, t1 = (i + 1) / 14f, w0 = .085f * Mathf.Sin(t0 * Mathf.PI), w1 = .085f * Mathf.Sin(t1 * Mathf.PI); sw.Face(Color.white, .9f, S(t0, -w0), S(t0, w0), S(t1, w1), Vector3.up).Face(Color.white, .9f, S(t0, -w0), S(t1, w1), S(t1, -w1), Vector3.up); }
            _swirl = Art.Node("girdap", _juice); Art.Put(_swirl, sw.Build("girdap"), _swirlM, false);
            _foamM = Art.NewLit(false); var fo = new MeshMaker(); for (int i = 0; i < 26; i++) { float fa = i / 26f * Mathf.PI * 2, r = .86f + .07f * Mathf.Sin(i * 2.7f); fo.Ball(Color.white, .5f, Mathf.Cos(fa) * r, .02f, Mathf.Sin(fa) * r, .13f + .05f * Art.Hash(i, 3), .11f + .05f * Art.Hash(i, 5), .13f + .05f * Art.Hash(i, 3), seg: 8); if (i % 2 == 0) fo.Ball(Color.white, .5f, Mathf.Cos(fa + .1f) * .66f, .0f, Mathf.Sin(fa + .1f) * .66f, .1f + .06f * Art.Hash(i, 7), .08f, .1f, seg: 8); } _foamT = Art.Node("kopukhalka", Pot); Art.Put(_foamT, fo.Build("kopukhalka"), _foamM, false);
            _spoon = Art.Model("kepce", Pot, new MeshMaker().Rod(Art.Hex("#b9793f"), .3f, .62f, .75f, 0, .07f, .06f, 1.9f, Art.Rot(0, 0, -.32f), 10).Ball(Art.Hex("#c98a4c"), .3f, .36f, -.1f, 0, .2f, .12f, .16f, seg: 12).Ball(Art.Hex("#c98a4c"), .3f, .92f, 1.68f, 0, .1f, seg: 10));
            for (int i = 0; i < 8; i++) { float q = i / 8f * Mathf.PI * 2 + .2f; var fm = Art.NewGlow(null, Art.Hex(i % 2 == 0 ? "#ff5a1f" : "#ffc21f")); _flames[i] = Art.Model("alev", Pot, new MeshMaker().Rod(Color.white, 1, 0, .4f, 0, 0, .2f, .8f, null, 8), Mathf.Cos(q), .02f, Mathf.Sin(q), false, fm); }
            // tezgâh
            Counter = Art.Node("Tezgah", Root, 2.05f, 0, 3.05f); Counter.localRotation = Art.Q(0, -.12f, 0); Art.Contact(Counter, 0, .2f, 0, 2.9f, 2.3f); var c = new MeshMaker().Box(Art.Hex("#c08350"), .3f, 0, .6f, 0, 1.75f, 1, 1.2f, .1f).Box(Art.Hex("#f4ead9"), .7f, 0, 1.15f, 0, 2, .16f, 1.45f, .06f);
            for (int i = 0; i < 8; i++) { var col = Art.Hex(i % 2 == 1 ? "#fbf3e4" : "#d95b43"); c.Box(col, .15f, -.875f + i * .25f, .98f, .7f, .25f, .34f, .05f, .02f, Art.Rot(.28f, 0, 0)).Rod(col, .15f, -.875f + i * .25f, .82f, .745f, .125f, .125f, .05f, Art.Rot(Mathf.PI / 2 + .28f, 0, 0), 12); } Art.Model("tezgah", Counter, c);
            // yan sandık
            Side = Art.Node("Sandik", Root, 2.5f, 0, -1.2f); Side.localRotation = Art.Q(0, -.12f, 0); Art.Contact(Side, 0, .02f, 0, 2.6f, 3.4f); var sd = new MeshMaker().Box(Art.Hex("#c99561"), .3f, 0, .85f, 0, 1.5f, .16f, 2.3f); foreach (float x in new[] { -.6f, .6f }) foreach (float z in new[] { -.95f, .95f }) sd.Rod(Art.Hex("#c9713a"), .3f, x, .42f, z, .09f, .11f, .85f, null, 10);
            foreach (float z in new[] { -.55f, .55f }) { var w = Art.Hex("#d6a56c"); sd.Box(w, .1f, 0, .97f, z, 1.24f, .06f, .92f, .01f); foreach (int q in new[] { -1, 1 }) sd.Box(w, .1f, 0, 1.13f, z + q * .46f, 1.3f, .4f, .07f, .02f).Box(w, .1f, q * .62f, 1.13f, z, .07f, .4f, .92f, .02f); } Art.Model("sandik", Side, sd);
            _heap = Art.Node("yigin", Side, 0, 1, 0);
            // satıcı ahtapot
            var oct = Art.Node("Ahtapot", Root, 2.2f, 0, 1.95f); oct.localRotation = Art.Q(0, -.2f, 0); _oct = Art.Node("beden", oct); var pk = Art.Hex("#ff86b8"); var o = new MeshMaker().Ball(pk, .4f, 0, 1.85f, 0, .66f, .7f, .6f, seg: 24).Ball(pk, .4f, 0, 1.35f, .05f, .5f, .35f, .45f);
            foreach (int s in new[] { -1, 1 }) o.Ball(Color.white, .7f, s * .24f, 1.84f, .5f, .17f, .2f, .12f).Ball(ink, .9f, s * .23f, 1.83f, .6f, .09f, .12f, .06f).Ball(Color.white, 0, s * .23f + .03f, 1.88f, .65f, .03f, seg: 8).Ball(Art.Hex("#ff5a95"), .2f, s * .43f, 1.62f, .42f, .1f, .06f, .05f, seg: 10);
            o.Ring(ink, .5f, 0, 1.62f, .57f, .12f, .03f, Art.Rot(0, 0, Mathf.PI), .5f, 12).Rod(Color.white, .2f, 0, 2.56f, 0, .36f, .33f, .26f); foreach (var h in new[] { new Vector2(-.22f, 0), new Vector2(.22f, 0), new Vector2(0, .18f), new Vector2(0, -.18f) }) o.Ball(Color.white, .15f, h.x, 2.75f, h.y, .27f, .22f, .27f, seg: 12); Art.Model("ahtapot", _oct, o);
            for (int i = 0; i < 8; i++) { int s = i % 2 == 1 ? 1 : -1, k = i / 2; var am = new MeshMaker(); for (int j = 0; j < 7; j++) { float t = j / 6f; am.Ball(pk, .4f, s * (.1f + t * .62f), -.05f + Mathf.Sin(t * 2.6f) * .24f + k * .1f, .12f + t * (.5f - k * .16f), .17f - .075f * t, seg: 10); } _oarm.Add(Art.Model("kol", _oct, am, s * .38f, 1.42f - k * .05f, .12f - k * .12f)); }
            // rakibin tezgâhı ve uzaktan görünen kurulu parçalar
            var rs = Art.Node("RakipTezgah", Root, RivalAt.x + .05f, 0, RivalAt.z + 1.05f); Art.Contact(rs, 0, .02f, 0, 2f, 1.4f); var rm = new MeshMaker().Box(Art.Hex("#7a4b2a"), .2f, 0, .4f, 0, 1.45f, .8f, .6f, .06f).Box(Art.Hex("#efe3ff"), .4f, 0, .84f, 0, 1.6f, .1f, .75f, .04f); for (int i = 0; i < 6; i++) rm.Box(Art.Hex(i % 2 == 0 ? "#6b3fd1" : "#efe3ff"), .15f, -.625f + i * .25f, .68f, .34f, .25f, .28f, .05f, .02f); Art.Model("tezgah", rs, rm);
            _far[0] = Art.Node("tekneuzak", Root, -3.7f, 0, -13); Island.Boat(_far[0]); _far[1] = Art.Node("feneruzak", Root, 4.1f, -.2f, -11.5f); Island.Lighthouse(_far[1]); _far[2] = Art.Node("dolapuzak", Root, -4.4f, 0, -9.2f); _farWheel = Island.Wheel(_far[2]); SetBuilt(0);
            Fit(); SetFloor(0);
        }
        public void SetBuilt(int n) { for (int i = 0; i < 3; i++) _far[i].gameObject.SetActive(i > 0 && n >= 8 + i); }
        /// <summary>Günün ışığı: öğle, gün batımı, pembe sabah, mehtap.</summary>
        public void SetMood(int m) { if (m == 0) return; string[] c = m == 4 ? new[] { "#5a68b8", "#10143c", "#3d5aa8", "#22357e", "#141f55" } : m == 1 ? new[] { "#ffb877", "#c4677a", "#ffcf9e", "#e58a78", "#8b5089" } : m == 2 ? new[] { "#ffd9ea", "#8fa8e0", "#e3dcff", "#a9b8f0", "#7a86cc" } : new[] { "#b9c8ff", "#26356e", "#7fa2e8", "#3f5fae", "#26356e" }; _sun.color = Art.Hex(c[0]).linear; Cam.backgroundColor = Art.Hex(c[1]); _sea.SetColor("_Sh", Art.Hex(c[2]).linear); _sea.SetColor("_Md", Art.Hex(c[3]).linear); _sea.SetColor("_Dp", Art.Hex(c[4]).linear); }

        private static Vector2[] Curve(Vector2[] p, int n)
        {
            var o = new Vector2[n + 1]; for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * (p.Length - 1); int k = Mathf.Min((int)t, p.Length - 2); float u = t - k; Vector2 a = p[Mathf.Max(0, k - 1)], b = p[k], c = p[k + 1], d = p[Mathf.Min(p.Length - 1, k + 2)];
                float x = .5f * (2 * b.x + (c.x - a.x) * u + (2 * a.x - 5 * b.x + 4 * c.x - d.x) * u * u + (3 * b.x - a.x - 3 * c.x + d.x) * u * u * u), y = .5f * (2 * b.y + (c.y - a.y) * u + (2 * a.y - 5 * b.y + 4 * c.y - d.y) * u * u + (3 * b.y - a.y - 3 * c.y + d.y) * u * u * u); o[i] = new Vector2(Mathf.Max(.001f, x), y);
            }
            return o;
        }

        // ---------- manzara ----------
        private static float Shore(float a) => 1 + .035f * Mathf.Sin(3 * a + 1) + .022f * Mathf.Sin(5 * a) + .012f * Mathf.Sin(9 * a + 2);
        private void BuildIsland()
        {
            const float gr = 9.9f; var t = Art.Node("ada", Root);
            Art.Put(t, new MeshMaker().Surface(72, 16, (u, v) =>
            {
                float a = u * Mathf.PI * 2, k = v * 1.5f, r = k * gr * Shore(a), e = Mathf.Clamp01((k - .86f) / .5f); return new Vector3(Mathf.Cos(a) * r * .62f, -1.5f * e * e, Mathf.Sin(a) * r - .5f);
            }, (u, v) => { float k = v * 1.5f, w = Mathf.Clamp01((k - .9f) / .07f), q = 1 - .3f * w; return new Color(q, q * (1 - .03f * w), q * (1 - .06f * w)); }, .02f, Vector3.up).Build("ada"), _ground, false);
        }
        private void BuildPier()
        {
            var m = new MeshMaker(); string[] c = { "#d9ac7c", "#cfa072", "#e0b78a", "#d4a677" }; for (int i = 0; i < 10; i++) { m.Box(Art.Hex(c[i * 7 % 4]), .25f, -4.23f + i * .94f, .07f + i * 5 % 3 * .008f, 4.5f, .9f, .2f, 4.2f, .035f); foreach (float z in new[] { 2.65f, 6.35f }) foreach (float x in new[] { -.25f, .25f }) m.Rod(Art.Hex("#7d6a5c"), .7f, -4.23f + i * .94f + x, .185f, z, .035f, .035f, .02f, null, 8); }
            var w = Art.NewLit(false); w.SetFloat("_Grain", .16f); w.SetVector("_GrainScale", new Vector4(26, 3, 2.2f, 0)); Art.Model("iskele", Root, m, 0, 0, 0, true, w);
        }
        private static void Rock(MeshMaker m, float x, float z, float s, string col) { for (int i = 0; i < 3; i++) m.Ball(Art.Hex(col), .08f, x + (Art.Hash(i, x) - .5f) * s * .9f, s * (.22f - i * .04f), z + (Art.Hash(z, i) - .5f) * s * .7f, s * (.85f - i * .2f), s * (.62f - i * .13f), s * (.75f - i * .15f), Art.Rot(i, x, i * 2), 8); }
        private static void Tuft(MeshMaker m, float x, float z, float s, string col)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f, h = (.45f + .4f * Art.Hash(i, x)) * s, l = (.22f + .2f * Art.Hash(i, z)) * s, c = Mathf.Cos(a), n = Mathf.Sin(a), w = .045f * s; var o = new Vector3(x + c * .1f * s, 0, z + n * .1f * s); var side = new Vector3(-n * w, 0, c * w); var tip = o + new Vector3(c * l, h, n * l); var up = new Vector3(c * .3f, 1, n * .3f).normalized; var k = Color.Lerp(Art.Hex(col), Color.black, .22f * Art.Hash(i, 3));
                m.Face(k, .1f, o - side, o + side, tip, up);
            }
        }
        private static void Leaf(MeshMaker m, Vector3 p, Vector3 dir, float s, Color c)
        {
            dir = dir.normalized; var side = Vector3.Cross(dir, Vector3.up); side = side.sqrMagnitude < .01f ? Vector3.right : side.normalized; var up = (dir + Vector3.up).normalized; m.Face(c, .12f, p, p + dir * s * .5f + side * s * .36f, p + dir * s, up).Face(c, .12f, p, p + dir * s, p + dir * s * .5f - side * s * .36f, up);
        }
        private static void Crown(MeshMaker m, float x, float y, float z, float r, int n, params string[] cols)
        {
            m.Ball(Art.Hex("#23401f"), .02f, x, y, z, r * .8f, r * .64f, r * .8f, seg: 12); for (int i = 0; i < n; i++)
            { float u = 2 * ((i + .5f) / n) - 1, a = i * 2.39996f, q = Mathf.Sqrt(1 - u * u), k = r * (.72f + .3f * Art.Hash(i, x * 3 + z)); var v = new Vector3(Mathf.Cos(a) * q, u * .8f, Mathf.Sin(a) * q); Leaf(m, new Vector3(x, y, z) + v * k, v + new Vector3(Art.Hash(i, 1) - .5f, -.45f, Art.Hash(i, 2) - .5f), r * (.34f + .16f * Art.Hash(i, 4)), Color.Lerp(Color.black, Art.Hex(cols[(int)(Art.Hash(i, 8) * cols.Length)]), .7f + .3f * (u * .5f + .5f))); }
        }
        private void Beach(Transform t)
        {
            var m = new MeshMaker(); Rock(m, -3.5f, -3.1f, .5f, "#a89a8c"); Rock(m, 4.5f, -5.6f, .75f, "#9c8f84"); Rock(m, -5.5f, -7.2f, .9f, "#8f8780"); Rock(m, 3.9f, .9f, .3f, "#b3a595");
            float[] g = { -4.7f, -3.4f, 1.1f, -4.9f, -2.9f, .8f, -4.6f, .9f, 1.2f, -4.9f, 1.4f, .9f, 4.7f, -1.4f, 1.1f, 4.4f, -1, .8f, 4.9f, .2f, 1, -3.1f, -7.4f, 1, 3.6f, -7, 1.2f, -4.3f, 2, .7f, -5, 7.4f, 1.2f, 4.9f, 7.2f, 1.2f }; string[] gc = { "#7ea34c", "#9ab65a", "#6a9244" }; for (int i = 0; i < g.Length; i += 3) Tuft(m, g[i], g[i + 1], g[i + 2], gc[i / 3 % 3]);
            void Star(float x, float z, float s, string c) { for (int i = 0; i < 5; i++) { float a = i / 5f * Mathf.PI * 2; m.Ball(Art.Hex(c), .1f, x + Mathf.Cos(a) * .42f * s, .05f, z + Mathf.Sin(a) * .42f * s, .46f * s, .13f * s, .17f * s, Art.Rot(0, -a, 0), 8); } } Star(3.55f, -1.9f, .55f, "#e0704a"); Star(-3.3f, .5f, .42f, "#e8a13d");
            foreach (var s in new[] { new Vector2(-2.9f, -.4f), new Vector2(3.2f, .35f), new Vector2(-3.6f, 1.6f), new Vector2(-2.7f, -4.6f) }) m.Ball(Art.Hex("#f5e0d0"), .4f, s.x, .02f, s.y, .15f, .08f, .12f, seg: 10);
            Art.Model("kumsal", t, m, mat: Art.LitTwoSided); Palm(t, -4.2f, -5.4f, 4.3f, 1.05f, 0); Palm(t, 4.3f, -3.4f, 3.6f, .92f, 2.6f); Palm(t, -5.3f, -3.4f, 3.2f, .8f, .4f);
        }
        public void Palm(Transform t, float x, float z, float h, float s, float ry)
        {
            var g = Art.Node("palmiye", t, x, 0, z); g.localScale = Vector3.one * s; g.localRotation = Art.Q(0, ry, 0); Art.Contact(g, 0, .02f, 0, 1.5f); var m = new MeshMaker();
            for (int i = 0; i < 22; i++) { float q = i / 21f, r = .23f - .1f * q; m.Rod(Art.Hex(i % 2 == 0 ? "#8c6642" : "#a47c53"), .06f, q * q * .95f, h * q, 0, r * 1.12f, r * .9f, h / 21f * 1.15f, Art.Rot(0, 0, -.42f * q), 10); } Art.Model("govde", g, m);
            var l = new MeshMaker(); string[] c = { "#3f8f3a", "#55a345", "#2f7a35", "#79b14e" };
            for (int i = 0; i < 15; i++)
            {
                l.At = Matrix4x4.TRS(Vector3.zero, Art.Rot(0, i * 2.4f, 0) * Art.Rot(0, 0, (i < 9 ? 0 : .38f) + (Art.Hash(i, 3) - .5f) * .3f), Vector3.one * (.82f + Art.Hash(i, 7) * .32f)); Vector3 P(float q) => new Vector3(q * 2.15f, .42f * Mathf.Sin(q * 2.1f) - 1.05f * q * q * q - .1f * q, 0);
                for (int k = 0; k < 15; k++) { float q = .08f + k / 15f * .9f, w = .62f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1, q * .86f + .1f)), .7f); foreach (int sd in new[] { -1, 1 }) { var tip = P(q) + new Vector3(w * .62f, -w * .34f, sd * w); var mid = (P(q + .05f) + tip) * .5f + new Vector3(.03f, .05f, sd * w * .05f); l.Face(Art.Hex(c[i % 4]), .22f, P(q), mid, P(q + .05f), new Vector3(0, 1, sd * .35f).normalized).Face(Art.Hex(c[i % 4]), .22f, P(q), tip, mid, new Vector3(0, 1, sd * .35f).normalized); } }
            }
            l.At = Matrix4x4.identity; for (int i = 0; i < 4; i++) l.Ball(Art.Hex("#7a4f2a"), .2f, Mathf.Cos(i * 1.7f) * .23f, -.2f, Mathf.Sin(i * 1.7f) * .23f, .17f, seg: 10); _palms.Add(Art.Model("yaprak", g, l, .95f, h, 0, true, Art.LitTwoSided));
        }
        private static void Forest(Transform t)
        {
            var m = new MeshMaker(); string[] a = { "#4f9440", "#6aa84a", "#3d7f38", "#8bbb55" }, b = { "#5f9f3e", "#86b548", "#4b8a3c", "#b5c653" };
            void Tree(float x, float z, float h, float r, string[] c) { m.Rod(Art.Hex("#7b5638"), .04f, x, h / 2, z, .16f, .32f, h, Art.Rot(0, 0, .04f), 10); Crown(m, x, h + r * .45f, z, r, 260, c); Crown(m, x + r * .7f, h + r * .05f, z + .3f, r * .62f, 120, c); Crown(m, x - r * .65f, h + r * .1f, z + .2f, r * .58f, 110, c); }
            Tree(-4.4f, -5.2f, 2.6f, 1.35f, a); Tree(4.7f, -4.1f, 2.2f, 1.2f, b); Tree(-4.7f, -.9f, 1.5f, .95f, b); Crown(m, 4.4f, .35f, -.7f, .6f, 110, a); Crown(m, -3.5f, .25f, -3, .45f, 90, b); Crown(m, 4.8f, .3f, .5f, .45f, 80, b); Crown(m, -4.7f, .3f, 1.7f, .5f, 80, a); Rock(m, -3.2f, -4.4f, .4f, "#7f857a"); Rock(m, 3.6f, -1.7f, .32f, "#8b9184");
            for (int i = 0; i < 34; i++) Tuft(m, (i % 2 == 0 ? -1 : 1) * (2.9f + Art.Hash(i, 1) * 2.3f), -8 + Art.Hash(i, 2) * 10.2f, .45f + Art.Hash(i, 3) * .55f, b[i % 4]);
            foreach (var q in new[] { new Vector3(-3.15f, .5f, -1.9f), new Vector3(3.45f, .42f, .55f), new Vector3(3.9f, .36f, -2.5f), new Vector3(-3.5f, .36f, 1.5f) }) { float k = q.y; m.Rod(Art.Hex("#f0e4cf"), .1f, q.x, .35f * k, q.z, .16f * k, .24f * k, .7f * k, null, 10).Ball(Art.Hex("#c9402f"), .5f, q.x, .7f * k, q.z, .56f * k, .36f * k, .56f * k); for (int i = 0; i < 6; i++) { float w = i * 2.4f, r = .2f + .05f * i; m.Ball(Art.Hex("#fff6e8"), .1f, q.x + Mathf.Cos(w) * r * k, (.7f + .36f * Mathf.Sqrt(1 - r * r / .32f)) * k, q.z + Mathf.Sin(w) * r * k, .07f * k, .035f * k, .07f * k, seg: 6); } }
            Art.Model("orman", t, m, mat: Art.LitTwoSided);
        }
        private static void Snow(Transform t)
        {
            var m = new MeshMaker(); string[] c = { "#2f6350", "#3b7560", "#28584a" }; var w = Art.Hex("#f7fbff");
            void Pine(float x, float z, float s) { m.Rod(Art.Hex("#5d4230"), .04f, x, .4f * s, z, .16f * s, .24f * s, s, null, 9); for (int k = 0; k < 5; k++) { float r = 1.25f - k * .22f, y = .75f + k * .6f; int n = 14 - k; for (int i = 0; i < n; i++) { float a = i / (float)n * Mathf.PI * 2 + k * .4f, ca = Mathf.Cos(a), sa = Mathf.Sin(a); m.Ball(Art.Hex(c[i % 3]), .05f, x + ca * r * .5f * s, (y + .05f) * s, z + sa * r * .5f * s, r * .56f * s, .12f * s, .24f * s, Art.Rot(0, -a, 0) * Art.Rot(0, 0, -.42f), 8).Ball(w, .1f, x + ca * r * .6f * s, (y + .13f) * s, z + sa * r * .6f * s, r * .38f * s, .08f * s, .2f * s, Art.Rot(0, -a, 0) * Art.Rot(0, 0, -.42f), 8); } } m.Rod(w, .1f, x, 3.95f * s, z, 0, .26f * s, .9f * s, null, 9); }
            Pine(-4.3f, -5.4f, 1.25f); Pine(4.7f, -4.3f, 1.1f); Pine(-4.7f, -1, .85f); Pine(5, -8, 1.35f); Pine(-5.3f, -8.5f, 1.2f); foreach (var q in new[] { new Vector3(-3.3f, .75f, -2.9f), new Vector3(3.7f, .6f, -1.2f), new Vector3(-4.6f, .8f, 1.5f), new Vector3(4.8f, .75f, .5f), new Vector3(-3, .8f, -6.6f) }) m.Ball(w, .05f, q.x, -.05f, q.z, q.y, q.y * .42f, q.y * .8f); Rock(m, 4.1f, -2.5f, .4f, "#7f8c9c");
            foreach (var q in new[] { new Vector3(3.6f, .42f, .75f), new Vector3(3.95f, .3f, .4f), new Vector3(-3.6f, .4f, -4.2f) }) m.Box(Art.Hex("#bfe6fa"), .95f, q.x, q.y / 2, q.z, q.y, q.y, q.y, .05f, Art.Rot(0, q.x, 0)); foreach (var q in new[] { new Vector3(6.3f, .9f, -7), new Vector3(-6.6f, .8f, -4), new Vector3(6.8f, .7f, -1.5f) }) m.Rod(w, .2f, q.x, -.18f, q.z, q.y, q.y * .9f, .25f, null, 7); Art.Model("kar", t, m, mat: Art.LitTwoSided);
        }
        private void BuildBelt()
        {
            float bl = BeltLength; Color brass = Art.Hex("#d9a441"), red = Art.Hex("#d95b43"), wood = Art.Hex("#c98d58"); var m = new MeshMaker().Box(Art.Hex("#d9cdb6"), .06f, 0, -.05f, bl / 2, 3, .1f, bl, .01f); foreach (int s in new[] { -1, 1 }) { m.Box(red, .6f, s * 1.62f, .06f, bl / 2, .3f, .56f, bl, .08f).Box(wood, .4f, s * 1.62f, .4f, bl / 2, .36f, .12f, bl, .04f); for (int i = 0; i < 9; i++) m.Rod(brass, .9f, s * 1.79f, .06f, .6f + i * 1.08f, .11f, .11f, .09f, Art.Rot(0, 0, Mathf.PI / 2), 12); } m.Rod(brass, .9f, 0, -.28f, bl, .3f, .3f, 3.1f, Art.Rot(0, 0, Mathf.PI / 2), 20); Art.Model("bant", Belt, m);
            var sm = new MeshMaker().Box(Art.Hex("#c5b799"), .1f, 0, 0, 0, 2.94f, .03f, .07f, .01f).Build("cita"); for (int i = 0; i < 18; i++) { var t = Art.Node("cita", Belt); Art.Put(t, sm, Art.Lit, false); _slats.Add(t); }
            var l = new MeshMaker(); foreach (int s in new[] { -1, 1 }) l.Rod(Art.Hex("#9a6238"), .15f, -.15f + s * 1.5f, 1, -1.75f, .16f, .2f, 2.4f, null, 12); Art.Model("bantayak", Root, l);
        }

        // ---------- kurallardan gelen görünüm ----------
        public void SetFloor(int f)
        {
            var t = Themes[f % 3]; Cam.backgroundColor = Art.Hex(t[0]); _ground.color = Art.Hex(t[1]).linear; _sea.SetColor("_Sh", Art.Hex(t[2]).linear); _sea.SetColor("_Md", Art.Hex(t[3]).linear); _sea.SetColor("_Dp", Art.Hex(t[4]).linear); _sea.SetFloat("_Ice", f == 2 ? 1 : 0); _sun.color = Art.Hex(t[5]).linear; for (int i = 0; i < 3; i++) _env[i].gameObject.SetActive(i == f % 3);
        }
        /// <summary>Kazan her seviyede büyür, her iki seviyede renk ve altın halka alır. Servis her seviyede bir kol ekler.</summary>
        public void SetLevels(int cook, int serve)
        {
            PotSize = 1 + Mathf.Min(.5f, .07f * cook); float x = PotAt.x - (PotSize - 1) * 1.2f; Pot.localPosition = Art.V(x, 0, PotAt.z); _potM.color = Art.Hex(Tier[cook / 2 % Tier.Length]).linear; for (int i = 0; i < 4; i++) _rings[i].gameObject.SetActive(i < cook / 2);
            var p = Belt.InverseTransformPoint(Art.V(x, 1.6f, PotAt.z)); PotMouth = new Vector3(p.x, p.y, -p.z); _armN = Mathf.Min(8, 2 + serve); for (int i = 0; i < 8; i++) _oarm[i].gameObject.SetActive(i < _armN);
        }
        public void SetHeap(Mesh wedge, Material m)
        {
            var r = new System.Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); for (int i = 0; i < 44; i++) { int l = i / 16; float w = .46f - l * .1f; var t = Art.Node("dilim", _heap, R(-w, w), .06f + l * .13f, (i % 2 == 0 ? -.55f : .55f) + R(-.28f, .28f)); t.localRotation = Art.Q(R(0, 6), R(0, 6), R(0, 6)); t.localScale = Vector3.one * .62f; Art.Put(t, wedge, m, false); t.gameObject.SetActive(false); }
        }
        public void ShowCrate(int count) { int n = count == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(count / (float)Config.CrateCapacity * _heap.childCount), 1, _heap.childCount); for (int i = 0; i < _heap.childCount; i++) _heap.GetChild(i).gameObject.SetActive(i < n); }
        public void Give() { _octV += 6; _armK[_armI++ % _armN] = 1; }
        /// <summary>Tezgâhtaki yer: j meyve sırası, k arkaya doğru.</summary>
        public Vector3 GlassSlot(int j, int k) => Counter.TransformPoint(Art.V(-.55f + j * .55f, 1.25f + k / 3 % 4 * .5f, .36f - k % 3 * .33f));

        public void Fit()
        {
            float aspect = Mathf.Max(.3f, Screen.width / (float)Mathf.Max(1, Screen.height)); if (_set != null) { Cam.fieldOfView = 2 * Mathf.Atan(Mathf.Max(.375f, .172f / aspect)) * Mathf.Rad2Deg; Cam.transform.position = _set.Value.at; Cam.transform.rotation = Quaternion.LookRotation(_set.Value.to - _set.Value.at, Vector3.up); return; } if (Away) { Cam.fieldOfView = 2 * Mathf.Atan(Mathf.Max(.42f, .212f / aspect)) * Mathf.Rad2Deg; Cam.transform.position = Art.V(60, 13.5f, 19.5f); Cam.transform.rotation = Quaternion.LookRotation(Art.V(60, -1.5f, 4.9f) - Art.V(60, 13.5f, 19.5f), Vector3.up); return; } Cam.fieldOfView = 2 * Mathf.Atan(Mathf.Max(.375f, .172f / aspect)) * Mathf.Rad2Deg; Aim(); // sahnenin kamerası
        }
        // sahne kamerası: iş neredeyse oraya yaklaşır, sahne değişince kayarak geçer
        private static readonly Vector3 HomeAt = new Vector3(0, 14.5f, 14), HomeTo = new Vector3(0, .2f, -1.35f); private Vector3 _ca = HomeAt, _ct = HomeTo, _ga = HomeAt, _gt = HomeTo;
        public void Focus(SceneKind? k, bool jump = false)
        {
            switch (k) { case SceneKind.Cut: _ga = new Vector3(.2f, 12.9f, 7.55f); _gt = new Vector3(.2f, 1.5f, -2.75f); break; case SceneKind.Cook: _ga = new Vector3(PotAt.x - .1f, 9.8f, 9.2f); _gt = new Vector3(PotAt.x - .1f, 1.2f, 1); break; case SceneKind.Serve: case SceneKind.Final: _ga = new Vector3(-.3f, 10.6f, 14.2f); _gt = new Vector3(-.3f, .9f, 3.1f); break; default: _ga = HomeAt; _gt = HomeTo; break; } if (jump) { _ca = _ga; _ct = _gt; if (!Away) Aim(); }
        }
        private void Aim() { var a = Art.V(_ca.x, _ca.y, _ca.z); Cam.transform.position = a; Cam.transform.rotation = Quaternion.LookRotation(Art.V(_ct.x, _ct.y, _ct.z) - a, Vector3.up); }
        public void Look(bool away) { _set = null; Away = away; Fit(); }
        /// <summary>Özel gün sahnesi: kendi kamerası, gökyüzü ve ışığı var.</summary>
        public void LookAt(Vector3 at, Vector3 to, Color sky, Color sun) { _set = (at, to); Away = true; Cam.backgroundColor = sky; _sun.color = sun.linear; Fit(); } private (Vector3 at, Vector3 to)? _set;
        public void Shake(float s, float time) { if (Away) return; Aim(); Cam.transform.position += new Vector3(Mathf.Sin(time * 71) * s, Mathf.Sin(time * 93) * s, 0); }

        public void Tick(float dt, float time)
        {
            if (!Away) { float ce = 1 - Mathf.Exp(-6 * dt); _ca = Vector3.Lerp(_ca, _ga, ce); _ct = Vector3.Lerp(_ct, _gt, ce); }
            if (_far[2].gameObject.activeSelf) _farWheel.localRotation = Art.Q(0, 0, time * .3f);
            for (int i = 0; i < _palms.Count; i++) _palms[i].localRotation = Art.Q(Mathf.Cos(time * .8f + i) * .03f, 0, Mathf.Sin(time * 1.1f + i) * .035f);
            _slat = (_slat + dt * 2.7f) % (BeltLength / _slats.Count); for (int i = 0; i < _slats.Count; i++) _slats[i].localPosition = Art.V(0, .012f, i * BeltLength / _slats.Count + _slat);
            PotKick += (-220 * _potSq - 11 * PotKick) * dt; _potSq += PotKick * dt; float q = Mathf.Clamp(_potSq, -.25f, .25f), bo = Heat * Mathf.Sin(time * 26) * .012f; Pot.localScale = new Vector3((1 - q * .5f - bo) * PotSize, (1 + q + bo) * PotSize, (1 - q * .5f - bo) * PotSize);
            _heatShown = Mathf.Lerp(_heatShown, Heat, Mathf.Min(1, dt * 9)); for (int i = 0; i < 8; i++) { bool on = _heatShown > .04f; _flames[i].gameObject.SetActive(on); if (on) _flames[i].localScale = new Vector3(.7f + _heatShown * .6f, _heatShown * (.7f + .35f * Mathf.Sin(time * 17 + i * 1.7f)), .7f + _heatShown * .6f); }
            bool has = JuiceFood >= 0 && JuiceLevel > .01f; _juice.gameObject.SetActive(has); if (has) { var c = FoodLook.All[JuiceFood].Drink; _juiceM.color = c.linear; float y = .5f + .86f * JuiceLevel; _juice.localPosition = Art.V(0, y, 0); float r = y < 1.2f ? 1.08f : 1.08f - (y - 1.2f) * .8f; _juice.localScale = new Vector3(r, 1, r); for (int i = 0; i < _bub.Length; i++) { float t = (time * (.5f + .7f * _heatShown) + i * .37f) % 1, a = i * 2.4f; _bub[i].localPosition = Art.V(Mathf.Cos(a) * .2f * (1 + i % 4), .01f, Mathf.Sin(a) * .2f * (1 + i % 4)); _bub[i].localScale = Vector3.one * (.02f + .11f * Mathf.Sin(t * Mathf.PI) * (.5f + _heatShown)); } }
            Swirl = Mathf.Max(0, Swirl - dt * 1.1f); _spin += dt * (1.5f + Swirl * 9) * (Swirl > .01f ? 1 : 0); bool sp = has && Swirl > .02f; _swirl.gameObject.SetActive(sp); _spoon.gameObject.SetActive(sp); float jy = .5f + .86f * JuiceLevel; if (sp) { var jc = FoodLook.All[JuiceFood].Drink; _swirlM.color = Color.Lerp(jc, Color.white, .5f).linear; _swirl.localRotation = Art.Q(0, _spin, 0); _swirl.localScale = new Vector3(1, 1, 1) * Mathf.Min(.98f, .3f + Swirl * 1.2f); _spoon.localPosition = Art.V(0, jy, 0); _spoon.localRotation = Art.Q(0, _spin, 0); _spoon.localScale = Vector3.one * Mathf.Min(1, Swirl * 5); }
            _foamS = Mathf.Lerp(_foamS, has ? Foam : 0, Mathf.Min(1, dt * 10)); bool fm2 = _foamS > .12f; _foamT.gameObject.SetActive(fm2); if (fm2) { float pu = FoamReady ? 1 + .06f * Mathf.Sin(time * 22) : 1; _foamM.color = Color.Lerp(Color.white, Art.Hex("#ffd24a"), FoamReady ? .75f + .25f * Mathf.Sin(time * 22) : 0).linear; _foamT.localPosition = Art.V(0, Mathf.Lerp(jy, Mathf.Max(jy, 1.5f), _foamS), 0); _foamT.localScale = new Vector3(pu * 1.04f, .5f + _foamS * 1.5f, pu * 1.04f); _foamT.localRotation = Art.Q(0, _spin * .5f, 0); }
            _potFace.localScale = Vector3.one * (1 + .12f * Swirl); _potFace.localRotation = Art.Q(0, 0, Mathf.Sin(_spin) * .1f * Swirl);
            _octV += (-200 * _octSq - 10 * _octV) * dt; _octSq += _octV * dt; q = Mathf.Clamp(_octSq, -.25f, .25f); _oct.localScale = new Vector3(1 - q * .5f, 1 + q, 1 - q * .5f); _oct.localRotation = Art.Q(0, 0, Mathf.Sin(time * 2) * .03f);
            for (int i = 0; i < 8; i++) { _armK[i] = Mathf.Max(0, _armK[i] - dt * 3.2f); float k = Mathf.Sin(_armK[i] * Mathf.PI); _oarm[i].localRotation = Art.Q(Mathf.Sin(time * 3 + i) * .1f - k * .9f, -k * .8f, 0); }
        }
    }
}
