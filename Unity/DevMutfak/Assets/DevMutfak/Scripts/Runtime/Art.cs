using System.Collections.Generic;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>
    /// Koddan model üretimi. Bütün ölçüler prototipteki gibi sağ el eksenindedir (z izleyiciye doğru);
    /// Unity'ye çevirme (z → -z, üçgen yönü) yalnızca burada yapılır.
    /// </summary>
    public static class Art
    {
        private static Shader _lit, _glow;
        private static Material _mat, _two;
        private static Texture2D _dot;

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, -z);
        public static Vector3 V(DevMutfak.Core.Vec3 p) => new Vector3((float)p.X, (float)p.Y, -(float)p.Z);
        /// <summary>Sağ el dönüşünü Unity eksenine aynalar.</summary>
        public static Quaternion Q(float rx, float ry, float rz) { var q = Rot(rx, ry, rz); return new Quaternion(-q.x, -q.y, q.z, q.w); }
        /// <summary>Radyan, uygulama sırası Rx·Ry·Rz (ayna yok; MeshMaker içinde kullanılır).</summary>
        public static Quaternion Rot(float rx, float ry, float rz) =>
            Quaternion.AngleAxis(rx * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(ry * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(rz * Mathf.Rad2Deg, Vector3.forward);

        public static Color Hex(string h, float a = 1) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }

        public static Material Lit => _mat ? _mat : _mat = NewLit(false);
        public static Material LitTwoSided => _two ? _two : _two = NewLit(true);
        public static Material NewLit(bool twoSided)
        {
            if (!_lit) _lit = Resources.Load<Shader>("Shaders/DMLit");
            var m = new Material(_lit); if (twoSided) m.SetFloat("_Cull", 0); return m;
        }
        public static Material NewGlow(Texture t, Color c)
        {
            if (!_glow) _glow = Resources.Load<Shader>("Shaders/DMGlow");
            return new Material(_glow) { mainTexture = t, color = c.linear };
        }
        /// <summary>Yumuşak yuvarlak: buhar, gölge, parıltı.</summary>
        public static Texture2D Dot
        {
            get
            {
                if (_dot) return _dot;
                const int n = 64; _dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "dot", wrapMode = TextureWrapMode.Clamp }; var p = new Color[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                { float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f, a = Mathf.Clamp01(1 - d); p[y * n + x] = new Color(1, 1, 1, a * a * (3 - 2 * a)); }
                _dot.SetPixels(p); _dot.Apply(); return _dot;
            }
        }

        public static Transform Node(string name, Transform parent, float x = 0, float y = 0, float z = 0)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = V(x, y, z); return t;
        }
        public static MeshRenderer Put(Transform t, Mesh m, Material mat, bool shadow = true)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = mat.shader == _lit || shadow; return r;
        }
        public static Transform Model(string name, Transform parent, MeshMaker m, float x = 0, float y = 0, float z = 0, bool shadow = true, Material mat = null)
        {
            var t = Node(name, parent, x, y, z); Put(t, m.Build(name), mat ? mat : Lit, shadow); return t;
        }
        /// <summary>Yerdeki temas gölgesi.</summary>
        public static void Contact(Transform parent, float x, float y, float z, float w, float h = 0)
        {
            if (h <= 0) h = w; var t = Node("golge", parent, x, y, z); t.localScale = new Vector3(w, 1, h);
            if (_shade == null) { _shade = new Mesh { name = "golge", vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) }, uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; _shadeM = NewGlow(Dot, new Color(.16f, .07f, .03f, .6f)); _shadeM.renderQueue = 2990; }
            Put(t, _shade, _shadeM, false);
        }
        private static Mesh _shade; private static Material _shadeM;
        public static float Hash(float x, float y) { float v = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }
    }

    /// <summary>Tek ağda çok parça: köşe rengi rgb, parlaklık alfa. Yön hatası olmasın diye üçgenler normale göre çevrilir.</summary>
    public sealed class MeshMaker
    {
        private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>(); private readonly List<int> _t = new List<int>();
        private struct Shape { public Vector3[] V, N; public int[] T; }
        private static readonly Dictionary<string, Shape> Cache = new Dictionary<string, Shape>();
        public Matrix4x4 At = Matrix4x4.identity;
        public int Count => _v.Count;

        private static Shape Get(string key, System.Func<Shape> make) { if (!Cache.TryGetValue(key, out var s)) Cache[key] = s = make(); return s; }

        private MeshMaker Add(Shape s, Matrix4x4 m, Color col, float gloss)
        {
            m = At * m; var nm = m.inverse.transpose; int b = _v.Count; Color c = col.linear; c.a = gloss;
            for (int i = 0; i < s.V.Length; i++) { _v.Add(m.MultiplyPoint3x4(s.V[i])); _n.Add(nm.MultiplyVector(s.N[i]).normalized); _c.Add(c); }
            for (int i = 0; i < s.T.Length; i += 3) Tri(b + s.T[i], b + s.T[i + 1], b + s.T[i + 2]);
            return this;
        }
        private void Tri(int a, int b, int c)
        {
            var g = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
            // sağ elde dışa bakan üçgen, z aynalanınca Unity'nin ön yüzü için ters sırada yazılır
            if (Vector3.Dot(g, _n[a] + _n[b] + _n[c]) >= 0) { _t.Add(a); _t.Add(c); _t.Add(b); } else { _t.Add(a); _t.Add(b); _t.Add(c); }
        }

        public MeshMaker Ball(Color c, float gloss, float x, float y, float z, float sx, float sy = -1, float sz = -1, Quaternion? r = null, int seg = 16)
        {
            if (sy < 0) sy = sx; if (sz < 0) sz = sx;
            var s = Get("ball" + seg, () => Grid(seg, seg * 3 / 4, (u, v) => { float t = v * Mathf.PI, a = u * Mathf.PI * 2; return new Vector3(Mathf.Sin(t) * Mathf.Cos(a), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(a)); }, null));
            return Add(s, Matrix4x4.TRS(new Vector3(x, y, z), r ?? Quaternion.identity, new Vector3(sx, sy, sz)), c, gloss);
        }
        /// <summary>Silindir/koni; ekseni y, merkezde.</summary>
        public MeshMaker Rod(Color c, float gloss, float x, float y, float z, float top, float bottom, float h, Quaternion? r = null, int seg = 16, float flat = 1)
        {
            top = Mathf.Max(top, .001f); var p = new[] { new Vector2(.0001f, -h / 2), new Vector2(bottom, -h / 2), new Vector2(bottom, -h / 2), new Vector2(top, h / 2), new Vector2(top, h / 2), new Vector2(.0001f, h / 2) };
            return Add(Lathe(p, seg, true), Matrix4x4.TRS(new Vector3(x, y, z), r ?? Quaternion.identity, new Vector3(1, 1, flat)), c, gloss);
        }
        public MeshMaker Turn(Color c, float gloss, Vector2[] profile, int seg = 32) => Add(Lathe(profile, seg, false), Matrix4x4.identity, c, gloss);
        public MeshMaker Ring(Color c, float gloss, float x, float y, float z, float radius, float tube, Quaternion? r = null, float arc = 1, int seg = 28)
        {
            Vector3 P(float u, float v, float k) { float a = u * Mathf.PI * 2 * arc, b = v * Mathf.PI * 2, q = radius + Mathf.Cos(b) * k; return new Vector3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, Mathf.Sin(b) * k); }
            var s = Grid(seg, 8, (u, v) => P(u, v, tube), (u, v) => (P(u, v, tube) - P(u, v, 0)).normalized);
            return Add(s, Matrix4x4.TRS(new Vector3(x, y, z), r ?? Quaternion.identity, Vector3.one), c, gloss);
        }
        /// <summary>Kenarı yuvarlatılmış kutu.</summary>
        public MeshMaker Box(Color c, float gloss, float x, float y, float z, float w, float h, float d, float round = .06f, Quaternion? r = null)
        {
            var s = Get($"box{w:0.###},{h:0.###},{d:0.###},{round:0.###}", () =>
            {
                var hs = new Vector3(w / 2, h / 2, d / 2); float k = Mathf.Min(round, Mathf.Min(hs.x, Mathf.Min(hs.y, hs.z)) * .99f); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int ax = 0; ax < 3; ax++) for (int sg = -1; sg <= 1; sg += 2)
                {
                    int b = v.Count, i1 = (ax + 1) % 3, i2 = (ax + 2) % 3;
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                    {
                        float S(int q, float e) => q == 0 ? -e : q == 1 ? -e + k : q == 2 ? e - k : e;
                        var p = new Vector3(); p[ax] = sg * hs[ax]; p[i1] = S(i, hs[i1]); p[i2] = S(j, hs[i2]);
                        var q0 = new Vector3(Mathf.Clamp(p.x, -hs.x + k, hs.x - k), Mathf.Clamp(p.y, -hs.y + k, hs.y - k), Mathf.Clamp(p.z, -hs.z + k, hs.z - k)); var nn = (p - q0).normalized; v.Add(q0 + nn * k); n.Add(nn);
                        if (i < 3 && j < 3) { int o = b + i * 4 + j; t.Add(o); t.Add(o + 1); t.Add(o + 5); t.Add(o); t.Add(o + 5); t.Add(o + 4); }
                    }
                }
                return new Shape { V = v.ToArray(), N = n.ToArray(), T = t.ToArray() };
            });
            return Add(s, Matrix4x4.TRS(new Vector3(x, y, z), r ?? Quaternion.identity, Vector3.one), c, gloss);
        }
        /// <summary>Düz yüzlü serbest üçgen. Işığı yukarıdan alsın diye normal istenirse verilir.</summary>
        public MeshMaker Face(Color c, float gloss, Vector3 a, Vector3 b, Vector3 d, Vector3? normal = null)
        {
            var n = normal ?? Vector3.Cross(b - a, d - a).normalized; return Add(new Shape { V = new[] { a, b, d }, N = new[] { n, n, n }, T = new[] { 0, 1, 2 } }, Matrix4x4.identity, c, gloss);
        }
        /// <summary>Parametrik yüzey; renk noktaya göre değişebilir.</summary>
        public MeshMaker Surface(int us, int vs, System.Func<float, float, Vector3> f, System.Func<float, float, Color> col, float gloss, Vector3 up)
        {
            int b = _v.Count; var s = Grid(us, vs, f, null); for (int i = 0; i < s.N.Length; i++) if (up != Vector3.zero && Vector3.Dot(s.N[i], up) < 0) s.N[i] = s.N[i] * -1f;
            if (up != Vector3.zero && (f(0, 0) - f(.5f, 0)).sqrMagnitude < 1e-8f) for (int i = 0; i <= us; i++) s.N[i] = up; // merkez noktada yön belirsiz kalmasın
            Add(s, Matrix4x4.identity, Color.white, gloss); int k = b;
            for (int j = 0; j <= vs; j++) for (int i = 0; i <= us; i++) { var c = col(i / (float)us, j / (float)vs).linear; c.a = gloss; _c[k++] = c; }
            return this;
        }

        private static Shape Grid(int us, int vs, System.Func<float, float, Vector3> f, System.Func<float, float, Vector3> nf)
        {
            var v = new Vector3[(us + 1) * (vs + 1)]; var n = new Vector3[v.Length]; var t = new List<int>();
            for (int j = 0; j <= vs; j++) for (int i = 0; i <= us; i++)
            {
                float u = i / (float)us, w = j / (float)vs; int k = j * (us + 1) + i; v[k] = f(u, w);
                if (nf != null) n[k] = nf(u, w);
                else
                {
                    const float e = .004f; var du = f(Mathf.Min(1, u + e), w) - f(Mathf.Max(0, u - e), w); var dv = f(u, Mathf.Min(1, w + e)) - f(u, Mathf.Max(0, w - e)); var q = Vector3.Cross(du, dv);
                    n[k] = q.sqrMagnitude > 1e-14f ? q.normalized : v[k].normalized; if (nf == null && Vector3.Dot(n[k], v[k]) < 0) n[k] = n[k] * -1f;
                }
                if (i < us && j < vs) { t.Add(k); t.Add(k + 1); t.Add(k + us + 2); t.Add(k); t.Add(k + us + 2); t.Add(k + us + 1); }
            }
            return new Shape { V = v, N = n, T = t.ToArray() };
        }
        private static Shape Lathe(Vector2[] p, int seg, bool hard)
        {
            int m = p.Length; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j < m; j++)
            {
                Vector2 a = hard ? (j % 2 == 0 ? p[j] : p[j - 1]) : p[Mathf.Max(0, j - 1)], b = hard ? (j % 2 == 0 ? p[j + 1] : p[j]) : p[Mathf.Min(m - 1, j + 1)], d = b - a, nn = new Vector2(d.y, -d.x);
                float l = Mathf.Sqrt(nn.x * nn.x + nn.y * nn.y); if (l > 1e-6f) nn = nn * (1 / l);
                for (int i = 0; i <= seg; i++) { float q = i / (float)seg * Mathf.PI * 2, c = Mathf.Cos(q), s = Mathf.Sin(q); v.Add(new Vector3(c * p[j].x, p[j].y, s * p[j].x)); n.Add(new Vector3(c * nn.x, nn.y, s * nn.x)); }
            }
            for (int j = 0; j < m - 1; j++) { if (hard && j % 2 == 1) continue; for (int i = 0; i < seg; i++) { int k = j * (seg + 1) + i; t.Add(k); t.Add(k + 1); t.Add(k + seg + 2); t.Add(k); t.Add(k + seg + 2); t.Add(k + seg + 1); } }
            return new Shape { V = v.ToArray(), N = n.ToArray(), T = t.ToArray() };
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            var v = new Vector3[_v.Count]; var n = new Vector3[_v.Count]; for (int i = 0; i < v.Length; i++) { v[i] = Flip(_v[i]); n[i] = Flip(_n[i]); }
            m.vertices = v; m.normals = n; m.SetColors(_c); m.SetTriangles(_t, 0); m.RecalculateBounds(); return m;
        }
        private static Vector3 Flip(Vector3 p) => new Vector3(p.x, p.y, -p.z);
    }
}
