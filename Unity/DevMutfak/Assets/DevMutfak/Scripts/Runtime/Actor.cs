using System.Collections.Generic;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Pişirilmiş karakter (Tools/Characters/bake.py; KayKit, CC0). Kareler arası konum karıştırılır; iskelet gerekmez.</summary>
    public sealed class Actor
    {
        private sealed class Clip { public string Name; public bool Loop; public int N, At; public float Fps; }
        private sealed class Data { public byte[] B; public int V; public int[] T; public Color[] C; public Vector3 Lo, D; public Dictionary<string, Clip> Clips = new Dictionary<string, Clip>(); }
        private static readonly Dictionary<string, Data> Cache = new Dictionary<string, Data>();
        public readonly Transform Root; private readonly Data _d; private readonly Mesh _m; private readonly Vector3[] _v, _n; private Clip _c, _next; private float _t; public string Now => _c.Name;

        public Actor(string name, Transform parent, float scale = 1)
        {
            _d = Load(name); Root = Art.Node(name, parent); Root.localScale = Vector3.one * scale; Art.Contact(Root, 0, .02f, 0, 1.7f, 1.5f); _v = new Vector3[_d.V]; _n = new Vector3[_d.V]; _m = new Mesh { name = name }; _m.MarkDynamic(); _c = _d.Clips["Idle"]; Pose(); _m.colors = _d.C; _m.triangles = _d.T; _m.bounds = new Bounds(new Vector3(0, 1.2f, 0), Vector3.one * 5); Art.Put(Art.Node("govde", Root), _m, Art.Lit);
        }
        private static Data Load(string name)
        {
            if (Cache.TryGetValue(name, out var d)) return d; var b = Resources.Load<TextAsset>("chars/" + name).bytes; d = new Data { B = b, V = U(b, 4) }; int nt = U(b, 6), nc = U(b, 8), o = 34; Vector3 F(int i) => new Vector3(System.BitConverter.ToSingle(b, i), System.BitConverter.ToSingle(b, i + 4), System.BitConverter.ToSingle(b, i + 8)); d.Lo = F(10); d.D = (F(22) - d.Lo) * (1 / 65535f);
            d.T = new int[nt * 3]; for (int i = 0; i < nt * 3; i += 3) { d.T[i] = U(b, o + i * 2); d.T[i + 2] = U(b, o + i * 2 + 2); d.T[i + 1] = U(b, o + i * 2 + 4); } o += nt * 6; d.C = new Color[d.V]; for (int i = 0; i < d.V; i++) { var c = new Color(b[o + i * 3] / 255f, b[o + i * 3 + 1] / 255f, b[o + i * 3 + 2] / 255f).linear; c.a = .12f; d.C[i] = c; } o += d.V * 3;
            for (int k = 0; k < nc; k++) { int l = b[o]; var c = new Clip { Name = System.Text.Encoding.ASCII.GetString(b, o + 1, l) }; o += 1 + l; c.Loop = b[o] == 1; c.N = U(b, o + 1); c.Fps = System.BitConverter.ToSingle(b, o + 3); o += 7; c.At = o; o += c.N * d.V * 9; d.Clips[c.Name] = c; } return Cache[name] = d;
        }
        private static int U(byte[] b, int i) => b[i] | b[i + 1] << 8;
        /// <summary>then: tek seferlik animasyon bitince geçilecek döngü.</summary>
        public void Play(string clip, string then = null) { var c = _d.Clips[clip]; _next = then == null ? null : _d.Clips[then]; if (c == _c && c.Loop) return; _c = c; _t = 0; }
        public bool Has(string clip) => _d.Clips.ContainsKey(clip);
        private void Pose()
        {
            float f = _t * _c.Fps; int a, b; if (_c.Loop) { a = (int)f % _c.N; b = (a + 1) % _c.N; } else { a = Mathf.Min((int)f, _c.N - 1); b = Mathf.Min(a + 1, _c.N - 1); } float u = f - Mathf.Floor(f), w = 1 - u; var B = _d.B; int s = _d.V * 9, pa = _c.At + a * s, pb = _c.At + b * s, na = pa + _d.V * 6, nb = pb + _d.V * 6; Vector3 lo = _d.Lo, d = _d.D;
            for (int i = 0; i < _d.V; i++, pa += 6, pb += 6, na += 3, nb += 3)
            {
                _v[i] = new Vector3(lo.x + d.x * (U(B, pa) * w + U(B, pb) * u), lo.y + d.y * (U(B, pa + 2) * w + U(B, pb + 2) * u), -(lo.z + d.z * (U(B, pa + 4) * w + U(B, pb + 4) * u)));
                _n[i] = new Vector3(((sbyte)B[na] * w + (sbyte)B[nb] * u) / 127f, ((sbyte)B[na + 1] * w + (sbyte)B[nb + 1] * u) / 127f, -((sbyte)B[na + 2] * w + (sbyte)B[nb + 2] * u) / 127f);
            }
            _m.vertices = _v; _m.normals = _n;
        }
        public void Tick(float dt) { _t += dt; if (!_c.Loop && _next != null && _t * _c.Fps >= _c.N) { _c = _next; _next = null; _t = 0; } if (Root.gameObject.activeInHierarchy) Pose(); }
    }
}
