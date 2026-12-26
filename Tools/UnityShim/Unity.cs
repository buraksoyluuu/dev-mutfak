// Unity API'sinin oyunda kullanılan alt kümesi. İmzalar Unity 6 ile aynı tutulur; fazlası eklenmez.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; } = ""; internal bool Dead; internal static readonly List<Object> All = new List<Object>();
        public Object() { All.Add(this); }
        public static void Destroy(Object o) { if (o is null || o.Dead) return; o.Dead = true; All.Remove(o); if (o is GameObject g) { g.transform.SetParent(null, false); foreach (var c in g.Comps.ToArray()) { c.Dead = true; All.Remove(c); } foreach (var t in g.transform.Kids.ToArray()) Destroy(t.gameObject); } }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindObjectOfType<T>() where T : Object => All.OfType<T>().FirstOrDefault();
        public static implicit operator bool(Object o) => !(o is null) && !o.Dead;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || ((a is null || a.Dead) && (b is null || b.Dead)); public static bool operator !=(Object a, Object b) => !(a == b);
    }
    public class Component : Object { public GameObject gameObject { get; internal set; } public Transform transform => gameObject.transform; public T GetComponent<T>() => gameObject.GetComponent<T>(); public T[] GetComponentsInChildren<T>(bool inactive = false) { var l = new List<T>(); void Go(Transform t) { l.AddRange(t.gameObject.Comps.OfType<T>()); foreach (var k in t.Kids) if (inactive || k.gameObject.activeSelf) Go(k); } Go(transform); return l.ToArray(); } }
    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { public object StartCoroutine(System.Collections.IEnumerator e) => null; }
    public sealed class GameObject : Object
    {
        internal readonly List<Component> Comps = new List<Component>(); public Transform transform { get; private set; } public bool activeSelf { get; private set; } = true; public bool activeInHierarchy { get { for (var t = transform; !(t is null); t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
        public GameObject(string name, params Type[] c) { this.name = name; Add(c.Contains(typeof(RectTransform)) ? typeof(RectTransform) : typeof(Transform)); foreach (var t in c) if (t != typeof(RectTransform)) Add(t); }
        private Component Add(Type t) { var c = (Component)Activator.CreateInstance(t); c.gameObject = this; Comps.Add(c); if (c is Transform x) transform = x; t.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(c, null); return c; }
        public T AddComponent<T>() where T : Component => (T)Add(typeof(T)); public T GetComponent<T>() => Comps.OfType<T>().FirstOrDefault(); public void SetActive(bool v) => activeSelf = v;
    }
    public class Transform : Component
    {
        internal readonly List<Transform> Kids = new List<Transform>(); public Transform parent { get; private set; } public Vector3 localPosition { get; set; } public Quaternion localRotation { get; set; } = Quaternion.identity; public Vector3 localScale { get; set; } = Vector3.one;
        public void SetAsFirstSibling() => SetSiblingIndex(0); public void SetAsLastSibling() => SetSiblingIndex(9999); public int GetSiblingIndex() => parent.Kids.IndexOf(this); public void SetSiblingIndex(int i) { var k = parent.Kids; k.Remove(this); k.Insert(Math.Min(i, k.Count), this); } public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i]; public void SetParent(Transform p, bool worldPositionStays) { if (worldPositionStays) throw new NotSupportedException(); parent?.Kids.Remove(this); parent = p; p?.Kids.Add(this); }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return parent is null ? m : parent.localToWorldMatrix * m; } }
        public Vector3 position { get => localToWorldMatrix.MultiplyPoint3x4(Vector3.zero); set => localPosition = parent is null ? value : parent.InverseTransformPoint(value); }
        public Quaternion rotation { get => parent is null ? localRotation : parent.rotation * localRotation; set { if (!(parent is null)) throw new NotSupportedException(); localRotation = value; } }
        public Vector3 right => rotation * Vector3.right; public Vector3 up => rotation * Vector3.up; public Vector3 forward => rotation * Vector3.forward;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p); public Vector3 InverseTransformPoint(Vector3 p) => localToWorldMatrix.inverse.MultiplyPoint3x4(p); public Vector3 TransformVector(Vector3 v) => localToWorldMatrix.MultiplyVector(v);
    }
    public sealed class RectTransform : Transform { public Vector2 anchorMin { get; set; } = new Vector2(.5f, .5f); public Vector2 anchorMax { get; set; } = new Vector2(.5f, .5f); public Vector2 pivot { get; set; } = new Vector2(.5f, .5f); public Vector2 anchoredPosition { get; set; } public Vector2 sizeDelta { get; set; } = new Vector2(100, 100);
        public Vector2 offsetMin { get => anchoredPosition - new Vector2(sizeDelta.x * pivot.x, sizeDelta.y * pivot.y); set { var o = value - offsetMin; sizeDelta -= o; anchoredPosition += new Vector2(o.x * (1 - pivot.x), o.y * (1 - pivot.y)); } } public Vector2 offsetMax { get => anchoredPosition + new Vector2(sizeDelta.x * (1 - pivot.x), sizeDelta.y * (1 - pivot.y)); set { var o = value - offsetMax; sizeDelta += o; anchoredPosition += new Vector2(o.x * pivot.x, o.y * pivot.y); } } }

    public struct Vector2
    { public static float Angle(Vector2 a, Vector2 b) { float m = a.magnitude * b.magnitude; return m < 1e-9f ? 0 : MathF.Acos(Math.Clamp((a.x * b.x + a.y * b.y) / m, -1, 1)) * 57.29578f; } public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return a + (b - a) * t; }
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1); public float sqrMagnitude => x * x + y * y; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f); public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0); public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 forward => new Vector3(0, 0, 1);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this * (1 / m) : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f); public static Vector3 operator *(float f, Vector3 a) => a * f;
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion
    { public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, g = d < 0 ? -1 : 1; float x = a.x + (b.x * g - a.x) * t, y = a.y + (b.y * g - a.y) * t, z = a.z + (b.z * g - a.z) * t, w = a.w + (b.w * g - a.w) * t, l = MathF.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x / l, y / l, z / l, w / l); }
        public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float deg, Vector3 a) { float r = deg * MathF.PI / 360, s = MathF.Sin(r); a = a.normalized; return new Quaternion(a.x * s, a.y * s, a.z * s, MathF.Cos(r)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2; return v + t * q.w + Vector3.Cross(u, t); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up) { f = f.normalized; var r = Vector3.Cross(up, f).normalized; var u = Vector3.Cross(f, r); float t = r.x + u.y + f.z; if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); } if (r.x > u.y && r.x > f.z) { float s = MathF.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(s / 4, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); } if (u.y > f.z) { float s = MathF.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((u.x + r.y) / s, s / 4, (f.y + u.z) / s, (f.x - r.z) / s); } { float s = MathF.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s / 4, (r.y - u.x) / s); } }
    }
    public struct Matrix4x4
    {
        internal System.Numerics.Matrix4x4 M; // satır-vektör düzeni
        public static Matrix4x4 identity => new Matrix4x4 { M = System.Numerics.Matrix4x4.Identity };
        public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s) => new Matrix4x4 { M = System.Numerics.Matrix4x4.CreateScale(s.x, s.y, s.z) * System.Numerics.Matrix4x4.CreateFromQuaternion(new System.Numerics.Quaternion(q.x, q.y, q.z, q.w)) * System.Numerics.Matrix4x4.CreateTranslation(t.x, t.y, t.z) };
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { M = b.M * a.M }; public Matrix4x4 inverse { get { System.Numerics.Matrix4x4.Invert(M, out var r); return new Matrix4x4 { M = r }; } } public Matrix4x4 transpose => new Matrix4x4 { M = System.Numerics.Matrix4x4.Transpose(M) };
        public Vector3 MultiplyPoint3x4(Vector3 p) { var r = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(p.x, p.y, p.z), M); return new Vector3(r.X, r.Y, r.Z); } public Vector3 MultiplyVector(Vector3 p) { var r = System.Numerics.Vector3.TransformNormal(new System.Numerics.Vector3(p.x, p.y, p.z), M); return new Vector3(r.X, r.Y, r.Z); }
    }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b) : this(r, g, b, 1) { } public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color operator *(Color a, float f) => new Color(a.r * f, a.g * f, a.b * f, a.a * f); public static Color white => new Color(1, 1, 1, 1); public static Color black => new Color(0, 0, 0, 1);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); } private static float Lin(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f); private static float Gam(float c) => c <= .0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - .055f; public Color gamma => new Color(Gam(r), Gam(g), Gam(b), a); public Color linear => new Color(Lin(r), Lin(g), Lin(b), a);
    }
    public static class ColorUtility { public static bool TryParseHtmlString(string s, out Color c) { int v = Convert.ToInt32(s.Substring(1), 16); if (s.Length != 7) throw new FormatException(s); c = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f, 1); return true; } }
    public static class Mathf
    {
        public const float PI = MathF.PI, Rad2Deg = 57.29578f, Deg2Rad = .01745329f; public static float DeltaAngle(float a, float b) { float d = (b - a) % 360; if (d < 0) d += 360; return d > 180 ? d - 360 : d; } public static float Sin(float f) => MathF.Sin(f); public static float Cos(float f) => MathF.Cos(f); public static float Atan(float f) => MathF.Atan(f); public static float Atan2(float y, float x) => MathF.Atan2(y, x); public static float Sqrt(float f) => MathF.Sqrt(f); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Exp(float f) => MathF.Exp(f); public static float Log(float f) => MathF.Log(f); public static float Abs(float f) => MathF.Abs(f); public static float Sign(float f) => f >= 0 ? 1 : -1; public static float Floor(float f) => MathF.Floor(f);
        public static float MoveTowards(float a, float b, float d) => MathF.Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d; public static float Min(float a, float b) => MathF.Min(a, b); public static int Min(int a, int b) => Math.Min(a, b); public static float Max(float a, float b) => MathF.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b); public static float Clamp01(float f) => MathF.Max(0, MathF.Min(1, f)); public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static int CeilToInt(float f) => (int)MathF.Ceiling(f); public static int FloorToInt(float f) => (int)MathF.Floor(f);
    }
    public static class Random { internal static System.Random R = new System.Random(7); public static float value => (float)R.NextDouble(); public static float Range(float a, float b) => a + value * (b - a); public static int Range(int a, int b) => R.Next(a, b); public static Vector3 onUnitSphere { get { float z = Range(-1f, 1f), t = value * 6.283f, q = MathF.Sqrt(1 - z * z); return new Vector3(MathF.Cos(t) * q, MathF.Sin(t) * q, z); } } }
    public static class Debug { public static bool isDebugBuild => false; public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => throw new Exception("Uyarı: " + o); }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }
    public struct Rect { public float xMin, yMin, width, height; public Rect(float x, float y, float w, float h) { xMin = x; yMin = y; width = w; height = h; } public float xMax => xMin + width; public float yMax => yMin + height; }

    public sealed class Mesh : Object
    {
        internal static int Seq; internal int Id = ++Seq, Ver; private Vector3[] _v = new Vector3[0]; public Rendering.IndexFormat indexFormat { get; set; } public Bounds bounds { get; set; }
        public Vector3[] vertices { get => (Vector3[])_v.Clone(); set { if (indexFormat == Rendering.IndexFormat.UInt16 && value.Length > 65535) throw new Exception("16 bit indeks taştı: " + name); _v = (Vector3[])value.Clone(); Ver++; } }
        private Vector3[] _n; public Vector3[] normals { get => (Vector3[])_n?.Clone(); set => _n = Chk((Vector3[])value.Clone()); } private Color[] _c; public Color[] colors { get => (Color[])_c?.Clone(); set => _c = Chk((Color[])value.Clone()); } private Vector2[] _u; public Vector2[] uv { get => _u; set => _u = Chk((Vector2[])value.Clone()); } private int[] _t = new int[0]; public int[] triangles { get => _t; set { if (value.Length % 3 != 0 || value.Any(i => i >= _v.Length)) throw new Exception("üçgen hatası: " + name); _t = (int[])value.Clone(); } }
        private T[] Chk<T>(T[] a) { if (a.Length != _v.Length) throw new Exception($"dizi boyu {a.Length} ≠ {_v.Length}: {name}"); return a; } public void SetColors(List<Color> c) => colors = c.ToArray(); public void SetTriangles(List<int> t, int sub) => triangles = t.ToArray(); public void MarkDynamic() { }
        public void RecalculateBounds() { if (_v.Length == 0) return; Vector3 a = _v[0], b = _v[0]; foreach (var p in _v) { if (float.IsNaN(p.x + p.y + p.z)) throw new Exception("NaN köşe: " + name); a = new Vector3(MathF.Min(a.x, p.x), MathF.Min(a.y, p.y), MathF.Min(a.z, p.z)); b = new Vector3(MathF.Max(b.x, p.x), MathF.Max(b.y, p.y), MathF.Max(b.z, p.z)); } bounds = new Bounds((a + b) * .5f, b - a); }
    }
    public class Renderer : Component { public Material sharedMaterial { get; set; } public Rendering.ShadowCastingMode shadowCastingMode { get; set; } public bool receiveShadows { get; set; } }
    public sealed class MeshRenderer : Renderer { } public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public sealed class Shader : Object { }
    public class Material : Object { internal static int Seq; internal int Id = ++Seq; internal readonly Dictionary<string, object> P = new Dictionary<string, object>(); public Material(Shader s) { if (!s) throw new Exception("gölgeleyici yok"); shader = s; } public Shader shader { get; } public int renderQueue { get; set; } = -1; public Texture mainTexture { get; set; } public Color color { get => P.TryGetValue("_Color", out var c) ? (Color)c : Color.white; set => P["_Color"] = value; } public void SetFloat(string n, float v) => P[n] = v; public void SetVector(string n, Vector4 v) => P[n] = v; public void SetColor(string n, Color v) => P[n] = v; }
    public enum TextureFormat { RGBA32 } public enum TextureWrapMode { Repeat, Clamp } public class Texture : Object { public TextureWrapMode wrapMode { get; set; } } public sealed class Texture2D : Texture { private readonly int _n; public Texture2D(int w, int h, TextureFormat f, bool mip) { _n = w * h; } internal Texture2D() { } public void SetPixels(Color[] c) { if (c.Length != _n) throw new Exception("doku boyu"); } public void Apply() { } }
    public enum SpriteMeshType { FullRect, Tight } public sealed class Sprite : Object { public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType m, Vector4 border) => new Sprite { name = t.name }; }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public sealed class Camera : Behaviour
    {
        public CameraClearFlags clearFlags { get; set; } public Color backgroundColor { get; set; } public float nearClipPlane { get; set; } public float farClipPlane { get; set; } public float fieldOfView { get; set; } = 60; public bool allowHDR { get; set; } public bool allowMSAA { get; set; } private float T => MathF.Tan(fieldOfView * Mathf.Deg2Rad / 2); private float A => Screen.width / (float)Screen.height;
        public Vector3 WorldToScreenPoint(Vector3 p) { var l = transform.InverseTransformPoint(p); return new Vector3((l.x / (l.z * T * A) * .5f + .5f) * Screen.width, (l.y / (l.z * T) * .5f + .5f) * Screen.height, l.z); }
        public Vector3 ScreenToWorldPoint(Vector3 s) => transform.TransformPoint(new Vector3((s.x / Screen.width * 2 - 1) * s.z * T * A, (s.y / Screen.height * 2 - 1) * s.z * T, s.z));
    }
    public enum LightType { Spot, Directional, Point } public enum LightShadows { None, Hard, Soft } public sealed class Light : Behaviour { public LightType type { get; set; } public float intensity { get; set; } public Color color { get; set; } = Color.white; public LightShadows shadows { get; set; } public float shadowStrength { get; set; } public float shadowBias { get; set; } public float shadowNormalBias { get; set; } }
    public static class RenderSettings { public static Rendering.AmbientMode ambientMode { get; set; } public static Color ambientSkyColor { get; set; } public static Color ambientEquatorColor { get; set; } public static Color ambientGroundColor { get; set; } public static bool fog { get; set; } }
    public enum ShadowQuality { Disable, HardOnly, All } public enum ShadowResolution { Low, Medium, High, VeryHigh } public static class QualitySettings { public static int vSyncCount { get; set; } public static int antiAliasing { get; set; } public static ShadowQuality shadows { get; set; } public static float shadowDistance { get; set; } public static ShadowResolution shadowResolution { get; set; } public static int shadowCascades { get; set; } public static int pixelLightCount { get; set; } }
    public static class Time { public static float unscaledTime { get; internal set; } public static float unscaledDeltaTime { get; internal set; } }
    public static class Screen { public static int width { get; internal set; } = 780; public static int height { get; internal set; } = 1688; public static Rect safeArea => new Rect(0, 68, width, height - 68 - 94); public static int sleepTimeout { get; set; } } public static class SleepTimeout { public const int NeverSleep = -1; }
    public enum SystemLanguage { Turkish, English, German, Spanish, French, Portuguese, Japanese } public enum RuntimePlatform { Android, IPhonePlayer, LinuxPlayer } public static class Application { public static bool isEditor => true; public static string version = System.Environment.GetEnvironmentVariable("DM_VER") ?? "0.5.0"; public static RuntimePlatform platform => RuntimePlatform.LinuxPlayer; public static string Opened; public static void OpenURL(string u) => Opened = u; internal static string Dir = System.IO.Path.GetTempPath(); internal static SystemLanguage Lang = SystemLanguage.Turkish; public static int targetFrameRate { get; set; } public static string persistentDataPath => Dir; public static SystemLanguage systemLanguage = SystemLanguage.Turkish; }
    public enum KeyCode { Escape = 27 } public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled } public struct Touch { public int fingerId { get; set; } public Vector2 position { get; set; } public TouchPhase phase { get; set; } }
    public static class Input { internal static readonly List<Touch> T = new List<Touch>(); public static bool multiTouchEnabled { get; set; } public static int touchCount => T.Count; public static Touch GetTouch(int i) => T[i]; public static bool GetKeyDown(KeyCode k) => false; public static bool GetMouseButtonDown(int b) => false; public static bool GetMouseButton(int b) => false; public static bool GetMouseButtonUp(int b) => false; public static Vector3 mousePosition => default; }
    public sealed class Font : Object { } public sealed class AudioListener : Behaviour { }
    public sealed class AudioClip : Object { private int _n; public static AudioClip Create(string n, int samples, int ch, int rate, bool stream) => new AudioClip { name = n, _n = samples }; public bool SetData(float[] d, int o) { if (d.Length != _n || d.Any(float.IsNaN) || d.All(x => MathF.Abs(x) < .01f)) throw new Exception("ses bozuk: " + name); return true; } }
    public sealed class AudioSource : Behaviour { public bool playOnAwake { get; set; } public float volume { get; set; } public float pitch { get; set; } public bool loop { get; set; } public AudioClip clip { get; set; } public void Play() { } public void PlayDelayed(float s) { } }
    public sealed class TextAsset : Object { internal byte[] B; public byte[] bytes => B; public string text => System.Text.Encoding.UTF8.GetString(B); }
    public static class Resources
    {
        internal static string Root; private static readonly Dictionary<string, Object> C = new Dictionary<string, Object>();
        public static T Load<T>(string p) where T : Object { if (typeof(T) == typeof(TextAsset)) return (T)(Object)new TextAsset { name = p, B = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Root, p + (p.StartsWith("lang/") ? ".txt" : ".bytes"))) }; if (C.TryGetValue(p, out var o)) return (T)o; string ext = typeof(T) == typeof(Shader) ? ".shader" : typeof(T) == typeof(Font) ? ".ttf" : ".png"; if (!System.IO.File.Exists(System.IO.Path.Combine(Root, p + ext))) throw new Exception("Kaynak yok: " + p + ext); var n = (T)Activator.CreateInstance(typeof(T), true); n.name = System.IO.Path.GetFileName(p); C[p] = n; return n; }
    }
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace } public sealed class Canvas : Behaviour { public RenderMode renderMode { get; set; } public float scaleFactor { get { var s = GetComponent<UI.CanvasScaler>(); return MathF.Pow(2, Mathf.Lerp(MathF.Log2(Screen.width / s.referenceResolution.x), MathF.Log2(Screen.height / s.referenceResolution.y), s.matchWidthOrHeight)); } } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight } public enum HorizontalWrapMode { Wrap, Overflow } public enum VerticalWrapMode { Truncate, Overflow }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad } public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}
namespace UnityEngine.Rendering { public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On } public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3 } }
namespace UnityEngine.Events { public delegate void UnityAction(); public class UnityEvent { internal UnityAction A; public void AddListener(UnityAction a) => A += a; public void Invoke() => A?.Invoke(); } }
namespace UnityEngine.EventSystems { public class UIBehaviour : MonoBehaviour { } public class EventSystem : UIBehaviour { internal static EventSystem E; public EventSystem() { E = this; } public static EventSystem current => E; internal Func<Vector2, bool> Hit; public bool IsPointerOverGameObject() => false; public bool IsPointerOverGameObject(int id) => Hit != null && Input.T.Any(t => t.fingerId == id && Hit(t.position)); } public class StandaloneInputModule : UIBehaviour { } }
namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;
    public abstract class Graphic : UIBehaviour { public Color color { get; set; } = Color.white; public bool raycastTarget { get; set; } = true; public RectTransform rectTransform => (RectTransform)transform; }
    public class RawImage : Graphic { public Texture texture { get; set; } } public class Image : Graphic { public enum Type { Simple, Sliced, Tiled, Filled } public Sprite sprite { get; set; } public Type type { get; set; } public float pixelsPerUnitMultiplier { get; set; } = 1; }
    public class Text : Graphic { public string text { get; set; } public Font font { get; set; } public int fontSize { get; set; } public TextAnchor alignment { get; set; } public HorizontalWrapMode horizontalOverflow { get; set; } public VerticalWrapMode verticalOverflow { get; set; } }
    public class Outline : MonoBehaviour { public Color effectColor { get; set; } public Vector2 effectDistance { get; set; } }
    public class Button : UIBehaviour { public Graphic targetGraphic { get; set; } public bool interactable { get; set; } = true; public UnityEngine.Events.UnityEvent onClick { get; } = new UnityEngine.Events.UnityEvent(); }
    public class CanvasScaler : UIBehaviour { public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize } public ScaleMode uiScaleMode { get; set; } public Vector2 referenceResolution { get; set; } public float matchWidthOrHeight { get; set; } } public class GraphicRaycaster : UIBehaviour { }
}
