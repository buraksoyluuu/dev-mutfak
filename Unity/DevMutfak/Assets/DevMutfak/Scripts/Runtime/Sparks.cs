using System.Collections.Generic;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Damla, buhar, parıltı ve konfeti: tek ağ, tek çizim. Konumlar dünya uzayındadır.</summary>
    public sealed class Sparks
    {
        private struct P { public Vector3 X, V; public float T, Life, Size, Grow, G; public Color C; }
        private readonly P[] _p; private int _i; private readonly Mesh _m; private readonly Vector3[] _v; private readonly Color[] _c; private readonly Transform _cam;
        public Sparks(Transform root, Transform cam, int max = 260)
        {
            _cam = cam; _p = new P[max]; _v = new Vector3[max * 4]; _c = new Color[max * 4]; var uv = new Vector2[max * 4]; var t = new int[max * 6];
            for (int i = 0; i < max; i++) { uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0); int k = i * 6, b = i * 4; t[k] = b; t[k + 1] = b + 1; t[k + 2] = b + 2; t[k + 3] = b; t[k + 4] = b + 2; t[k + 5] = b + 3; }
            _m = new Mesh { name = "parcacik", vertices = _v, colors = _c, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 600) }; _m.MarkDynamic(); var g = new GameObject("Parcaciklar").transform; g.SetParent(root, false); Art.Put(g, _m, Art.NewGlow(Art.Dot, Color.white), false).sharedMaterial.renderQueue = 3100;
        }
        private void Add(Vector3 x, Vector3 v, float life, float size, float grow, float g, Color c) { _p[_i] = new P { X = x, V = v, Life = life, Size = size, Grow = grow, G = g, C = c }; _i = (_i + 1) % _p.Length; }
        public void Splash(Vector3 at, int n, float power, Color a, Color b) { for (int i = 0; i < n; i++) { float w = Random.value * 6.283f, r = Random.Range(.4f, power); Add(at, new Vector3(Mathf.Cos(w) * r, Random.Range(1.5f, power + 1.5f), Mathf.Sin(w) * r - .8f), Random.Range(.4f, .8f), Random.Range(.14f, .34f), 0, 15, i % 3 == 2 ? Color.white : i % 2 == 0 ? a : b); } }
        /// <summary>Kesik boyunca iki yana su.</summary>
        public void Slash(Vector3 at, Vector3 along, Vector3 side, Color a, Color b) { for (int i = 0; i < 30; i++) { int s = i % 2 * 2 - 1; Add(at + along * Random.Range(-1.3f, 1.3f), side * (s * Random.Range(1.5f, 4)) + Vector3.up * Random.Range(2, 4.6f), Random.Range(.35f, .75f), Random.Range(.12f, .3f), 0, 15, i % 4 == 3 ? Color.white : i % 3 == 0 ? a : b); } }
        public void Steam(Vector3 at, int n, float width) { for (int i = 0; i < n; i++) Add(at + new Vector3(Random.Range(-.8f, .8f) * width, 0, Random.Range(-.5f, .5f)), new Vector3(Random.Range(-.4f, .4f), Random.Range(1.6f, 2.8f), 0), Random.Range(.7f, 1.1f), Random.Range(.6f, 1), 1.3f, 0, new Color(1, 1, 1, .5f)); }
        public void Glitter(Vector3 at, int n, Color c) { for (int i = 0; i < n; i++) { var d = Random.onUnitSphere; Add(at + d * .3f, d * Random.Range(1.5f, 4.5f), Random.Range(.35f, .7f), Random.Range(.15f, .4f), -.2f, 4, i % 3 == 0 ? Color.white : c); } }
        private static readonly string[] Conf = { "#e4473c", "#f8c044", "#3ec6ff", "#7a5cff", "#ffffff" };
        public void Confetti() { for (int i = 0; i < 130; i++) Add(new Vector3(Random.Range(-3f, 3f), Random.Range(6f, 12f), Random.Range(-6f, 3f)), new Vector3(Random.Range(-.6f, .6f), -Random.Range(2f, 4f), 0), Random.Range(2.5f, 4), Random.Range(.25f, .45f), 0, 0, Art.Hex(Conf[i % 5])); }
        public void Tick(float dt)
        {
            Vector3 r = _cam.right * .5f, u = _cam.up * .5f; for (int i = 0; i < _p.Length; i++)
            {
                var p = _p[i]; int b = i * 4; if (p.T >= p.Life) { _v[b] = _v[b + 1] = _v[b + 2] = _v[b + 3] = Vector3.zero; continue; }
                p.T += dt; p.V.y -= p.G * dt; p.X += p.V * dt; _p[i] = p; float k = Mathf.Clamp01(p.T / p.Life), s = p.Size * (1 + p.Grow * k); Vector3 a = r * s, q = u * s; _v[b] = p.X - a - q; _v[b + 1] = p.X - a + q; _v[b + 2] = p.X + a + q; _v[b + 3] = p.X + a - q; var c = p.C; c.a *= Mathf.Min(1, (1 - k) * 2.2f); _c[b] = _c[b + 1] = _c[b + 2] = _c[b + 3] = c.linear;
            }
            _m.vertices = _v; _m.colors = _c;
        }
    }

    /// <summary>Banttan kazana akan yüzlerce dilim: tek ağ, tek çizim. Kural değil, yalnız görüntü (sayıları DaySim tutar).</summary>
    public sealed class Slices
    {
        private sealed class P { public int St, Food, Slot; public Vector3 X, V, O, E; public float T, Wait, Spin, H, S, Rx, Ry, Rz; public bool Crate; }
        private readonly List<P> _p = new List<P>(); private readonly Stack<P> _free = new Stack<P>(); private readonly Mesh _m; private readonly Vector3[][] _wv = new Vector3[2][]; private readonly Color[][] _wc; private readonly int[] _wt; private readonly int _n;
        private Vector3[] _v = new Vector3[0]; private Vector3[] _nn = new Vector3[0]; private Color[] _c = new Color[0]; private int _shown; private readonly Stage _st; private readonly Vector3 _crate;
        public const int Max = 300; public readonly Mesh Sample; public System.Action<int> OnPot;

        public Slices(Stage st)
        {
            _st = st; _wc = new Color[FoodLook.All.Length][]; Sample = Wedge(FoodLook.All[0]); _wv[0] = Sample.vertices; _wv[1] = Sample.normals; _wt = Sample.triangles; _n = _wv[0].Length; for (int i = 0; i < _wc.Length; i++) _wc[i] = Wedge(FoodLook.All[i]).colors;
            _v = new Vector3[Max * _n]; _nn = new Vector3[Max * _n]; _c = new Color[Max * _n]; var t = new int[Max * _wt.Length]; for (int i = 0; i < Max; i++) for (int k = 0; k < _wt.Length; k++) t[i * _wt.Length + k] = i * _n + _wt[k];
            _m = new Mesh { name = "dilimler", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = _v, normals = _nn, colors = _c, triangles = t, bounds = new Bounds(new Vector3(0, 0, -5), Vector3.one * 24) }; _m.MarkDynamic(); var g = Art.Node("Dilimler", st.Belt); Art.Put(g, _m, Art.Lit); var c = st.Belt.InverseTransformPoint(Art.V(Stage.CrateTop.x, Stage.CrateTop.y, Stage.CrateTop.z)); _crate = new Vector3(c.x, c.y, -c.z);
        }
        /// <summary>Üç renkli küçük dilim: iç, beyaz, kabuk.</summary>
        private static Mesh Wedge(FoodLook f)
        {
            var m = new MeshMaker(); const float th = .085f; Vector3 P(float r, float a, float z) => new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r - .3f, z); float[] rs = { 0, .46f, .52f, .6f }; Color[] cs = { f.F2, f.W, f.B };
            for (int k = 0; k < 3; k++) for (int i = 0; i < 2; i++) { float a = -.5f + i * .5f, b = a + .5f; foreach (float z in new[] { th, -th }) { var n = new Vector3(0, 0, z > 0 ? 1 : -1); if (k > 0) m.Face(cs[k], .5f, P(rs[k], a, z), P(rs[k + 1], a, z), P(rs[k + 1], b, z), n); m.Face(cs[k], .5f, P(rs[k], a, z), P(rs[k + 1], b, z), k > 0 ? P(rs[k], b, z) : P(rs[k + 1], a, z), n); } if (k == 2) { var n = new Vector3(Mathf.Sin(a + .25f), Mathf.Cos(a + .25f), 0); m.Face(cs[2], .5f, P(.6f, a, th), P(.6f, a, -th), P(.6f, b, -th), n).Face(cs[2], .5f, P(.6f, a, th), P(.6f, b, -th), P(.6f, b, th), n); } }
            foreach (float s in new[] { -.5f, .5f }) { var n = new Vector3(Mathf.Sign(s) * Mathf.Cos(s), -Mathf.Abs(Mathf.Sin(s)), 0); m.Face(Color.Lerp(f.F2, Color.black, .1f), .5f, P(0, s, th), P(.6f, s, th), P(.6f, s, -th), n).Face(Color.Lerp(f.F2, Color.black, .1f), .5f, P(0, s, th), P(.6f, s, -th), P(0, s, -th), n); }
            return m.Build("dilim");
        }
        public void Clear() => _p.Clear();
        private P New() { var p = _free.Count > 0 ? _free.Pop() : new P(); p.T = 0; p.Crate = false; return p; }
        private static float R(float a, float b) => Random.Range(a, b);
        /// <summary>Bir parça dağıldı: n dilim fırlar, banda düşer.</summary>
        public void Burst(Vector3 at, int n, int food, int slot)
        {
            for (int i = 0; i < n && _p.Count < Max; i++) { var p = New(); p.St = 1; p.Food = food; p.Slot = slot; p.X = new Vector3(Mathf.Clamp(at.x + R(-.35f, .35f), -1.2f, 1.2f), at.y + R(-.3f, .3f), at.z + R(-.35f, .35f)); p.V = new Vector3(R(-1.6f, 1.6f), R(1.6f, 4.2f), R(.3f, 2.6f)); p.Wait = R(.9f, 1.7f); p.Spin = R(-9, 9); p.H = R(.1f, .5f); p.S = R(.85f, 1.12f); p.Rx = R(0, 6); p.Ry = R(0, 6); p.Rz = R(0, 6); _p.Add(p); }
        }
        public void FromCrate(int n, int food, int slot) { for (int i = 0; i < n && _p.Count < Max; i++) { var p = New(); p.St = 3; p.Food = food; p.Slot = slot; p.X = p.O = _crate + new Vector3(R(-.4f, .4f), 0, R(-.6f, .6f)); p.E = Mouth(); p.S = 1; p.Spin = 7; _p.Add(p); } }
        private Vector3 Mouth() => _st.PotMouth + new Vector3(R(-.45f, .45f), 0, R(-.4f, .4f));

        public void Tick(float dt, System.Func<int, bool> potFull)
        {
            float bl = _st.BeltLength; int o = 0; for (int i = _p.Count - 1; i >= 0; i--)
            {
                var p = _p[i]; if (p.St < 3) p.Wait -= dt;
                if (p.St == 1) { p.V.y -= 15 * dt; p.X += p.V * dt; p.Rx += p.Spin * dt; p.Rz += p.Spin * .7f * dt; if (Mathf.Abs(p.X.x) > 1.3f) { p.X.x = Mathf.Clamp(p.X.x, -1.3f, 1.3f); p.V.x *= -.4f; } if (p.X.y < p.H && p.V.y < 0) { if (p.V.y < -3.5f) { p.V.y *= -.32f; p.V.x *= .5f; p.Spin *= .5f; } else p.St = 2; } }
                else if (p.St == 2) { p.X.z = Mathf.Min(bl - .25f - (i % 7) * .05f, p.X.z + 2.7f * dt); p.X.y = Mathf.Lerp(p.X.y, p.H, dt * 6); p.Rx = Mathf.Lerp(p.Rx % 6.28f, -1.57f, dt * 7); p.Ry = Mathf.Lerp(p.Ry, 0, dt * 7); }
                if (p.St < 3 && p.Wait <= 0) { p.Crate = potFull(p.Slot); p.St = 3; p.T = 0; p.O = p.X; p.E = p.Crate ? _crate : Mouth(); }
                if (p.St == 3) { p.T += dt / .42f; float t = Mathf.Min(1, p.T); p.X = Vector3.Lerp(p.O, p.E, t); p.X.y += Mathf.Sin(t * Mathf.PI) * (p.Crate ? 1.6f : 1.1f); p.Rx += 7 * dt; if (t >= 1) { if (!p.Crate) OnPot?.Invoke(p.Food); _p.RemoveAt(i); _free.Push(p); continue; } }
                var q = Art.Q(p.Rx, p.Ry, p.Rz); var x = new Vector3(p.X.x, p.X.y, -p.X.z); float s = p.S * .72f; var col = _wc[p.Food]; for (int k = 0; k < _n; k++) { _v[o + k] = x + q * (_wv[0][k] * s); _nn[o + k] = q * _wv[1][k]; _c[o + k] = col[k]; } o += _n;
            }
            int used = o; for (; o < _shown; o++) _v[o] = Vector3.zero; _shown = used; _m.vertices = _v; _m.normals = _nn; _m.colors = _c;
        }
    }
}
