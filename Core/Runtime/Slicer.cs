using System;
using System.Collections.Generic;

namespace DevMutfak.Core
{
    public readonly struct Vec3
    {
        public readonly double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.X * k, a.Y * k, a.Z * k);
        public double Dot(Vec3 b) => X * b.X + Y * b.Y + Z * b.Z;
        public Vec3 Cross(Vec3 b) => new Vec3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
        public double Length => Math.Sqrt(Dot(this));
        public Vec3 Normalized { get { var l = Length; return l < 1e-12 ? this : this * (1 / l); } }
        public static Vec3 Lerp(Vec3 a, Vec3 b, double t) => a + (b - a) * t;
    }

    public readonly struct Vertex
    {
        public readonly Vec3 P, N;
        public Vertex(Vec3 p, Vec3 n) { P = p; N = n; }
        public static Vertex Lerp(Vertex a, Vertex b, double t) => new Vertex(Vec3.Lerp(a.P, b.P, t), Vec3.Lerp(a.N, b.N, t));
    }

    /// <summary>Kapalı, dışbükey üçgen gövde. Köşeler üçerli.</summary>
    public sealed class Body
    {
        public readonly List<Vertex> V;
        public Body(List<Vertex> v) { V = v; }

        public double Volume
        {
            get { double v = 0; for (int i = 0; i < V.Count; i += 3) v += V[i].P.Dot(V[i + 1].P.Cross(V[i + 2].P)); return Math.Abs(v / 6); }
        }
        /// <summary>Alan ağırlıklı yüzey merkezi.</summary>
        public Vec3 Center
        {
            get
            {
                var c = new Vec3(); double n = 0;
                for (int i = 0; i < V.Count; i += 3)
                {
                    Vec3 a = V[i].P, b = V[i + 1].P, d = V[i + 2].P; double w = (b - a).Cross(d - a).Length;
                    c += (a + b + d) * (w / 3); n += w;
                }
                return c * (1 / n);
            }
        }
    }

    /// <summary>Gerçek kesim: gövde, parmağın çizdiği düzlemden ikiye ayrılır ve kesit yüzeyi kapatılır.</summary>
    public static class Slicer
    {
        public const double Radius = 1.32, HalfLength = 1.85;

        /// <summary>Bütün meyvelerin ortak gövdesi (süper elipsoit).</summary>
        public static Body Fruit()
        {
            const int n = 36, m = 20; var g = new Vertex[m + 1, n]; var o = new List<Vertex>();
            for (int j = 0; j <= m; j++) for (int k = 0; k < n; k++)
            {
                double t = -Math.PI / 2 + Math.PI * j / m, z = Math.Sin(t), r = Math.Pow(Math.Max(0, 1 - z * z), .44), a = k / (double)n * Math.PI * 2;
                double x = Math.Cos(a) * r, y = Math.Sin(a) * r;
                g[j, k] = new Vertex(new Vec3(x * Radius, y * Radius, z * HalfLength), new Vec3(x / Radius, y / Radius, z / HalfLength).Normalized);
            }
            for (int j = 0; j < m; j++) for (int k = 0; k < n; k++)
            {
                Vertex a = g[j, k], b = g[j, (k + 1) % n], c = g[j + 1, k], d = g[j + 1, (k + 1) % n];
                if (j > 0) { o.Add(a); o.Add(b); o.Add(d); }
                if (j < m - 1) { o.Add(a); o.Add(d); o.Add(c); }
            }
            return new Body(o);
        }

        /// <summary>n·p = d düzleminden böler. Düzlem gövdeye değmiyorsa false.</summary>
        public static bool Split(Body body, Vec3 n, double d, out Body low, out Body high)
        {
            var L = new List<Vertex>(); var H = new List<Vertex>(); var E = new List<Vec3>(); low = high = null;
            var lo = new List<Vertex>(4); var hi = new List<Vertex>(4);
            for (int i = 0; i < body.V.Count; i += 3)
            {
                lo.Clear(); hi.Clear();
                for (int e = 0; e < 3; e++)
                {
                    Vertex a = body.V[i + e], b = body.V[i + (e + 1) % 3]; double x = a.P.Dot(n) - d, y = b.P.Dot(n) - d;
                    (x < 0 ? lo : hi).Add(a);
                    if ((x < 0) != (y < 0)) { var p = Vertex.Lerp(a, b, x / (x - y)); lo.Add(p); hi.Add(p); E.Add(p.P); }
                }
                Fan(lo, L); Fan(hi, H);
            }
            if (E.Count < 3 || L.Count == 0 || H.Count == 0) return false;
            var c = new Vec3(); foreach (var e in E) c += e * (1.0 / E.Count);
            var ax = Math.Abs(n.X) > .8 ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
            Vec3 u = ax.Cross(n).Normalized, w = n.Cross(u);
            var P = new List<(double a, Vec3 p)>(E.Count);
            foreach (var e in E) { var q = e - c; P.Add((Math.Atan2(q.Dot(w), q.Dot(u)), e)); }
            P.Sort((a, b) => a.a.CompareTo(b.a));
            var inv = n * -1;
            for (int i = 0; i < P.Count; i++)
            {
                Vec3 a = P[i].p, b = P[(i + 1) % P.Count].p;
                L.Add(new Vertex(c, n)); L.Add(new Vertex(a, n)); L.Add(new Vertex(b, n));
                H.Add(new Vertex(c, inv)); H.Add(new Vertex(b, inv)); H.Add(new Vertex(a, inv));
            }
            low = new Body(L); high = new Body(H); return true;
        }

        private static void Fan(List<Vertex> p, List<Vertex> o) { for (int i = 2; i < p.Count; i++) { o.Add(p[0]); o.Add(p[i - 1]); o.Add(p[i]); } }

        /// <summary>Tam kesim: çizgi açısı 0,33 radyan içinde ve merkeze yarıçapın yarısından yakın.</summary>
        public static bool IsPerfect(double swipeAngle, double guideAngle, double distanceOverRadius)
        {
            double a = Math.Abs(swipeAngle - guideAngle) % Math.PI; if (a > Math.PI / 2) a = Math.PI - a;
            return a < .33 && distanceOverRadius < .5;
        }
    }
}
