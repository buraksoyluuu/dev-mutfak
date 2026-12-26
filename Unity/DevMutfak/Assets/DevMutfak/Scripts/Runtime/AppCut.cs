using System;
using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    // İnce kesim: çizgi parmağın girdiği yerden çıktığı yere kadar izlenir, köşede yeni kesik başlar, yalnız geçilen parça bölünür.
    public sealed partial class App
    {
        private struct Seg { public Vector2 A, B; public int Touch; public float T; } private readonly List<Seg> _segs = new List<Seg>(); private int _segFood, _strokeId, _foundLater; private float _foundT;
        private const float Zone = 1.28f, Corner = .2f, MinSeg = .28f;
        /// <summary>Meyvenin sade hâli: zırh, bomba, buz ve bileme taşı kendi hareketini kullanır.</summary>
        private bool Fine => _sim.Staged && _sim.FoodOn && _sim.Landed && !_sim.StoneOn && _sim.Twist == Twist.None && _sim.Shell == 0;
        private void Draw(Finger f, Vector2 p, Vector2 c, float r)
        {
            bool inside = (p - c).magnitude < r * Zone; if (f.Pts.Count == 0) { if (inside) { f.Pts.Add(p); f.Id = ++_strokeId; } return; } _h.Trail(f.Pts[f.Pts.Count - 1], p, _h.BladeTint);
            if (!inside) { Commit(f, f.Pts[0], p, r); f.Pts.Clear(); return; } f.Pts.Add(p); Vector2 a = f.Pts[0], v = p - a; float l2 = v.sqrMagnitude, far = 0; int at = -1;
            for (int i = 1; i < f.Pts.Count - 1; i++) { var w = f.Pts[i] - a; float t = l2 < 1 ? 0 : Mathf.Clamp01(Vector2.Dot(w, v) / l2), q = (w - v * t).magnitude; if (q > far) { far = q; at = i; } }
            if (far > r * Corner) { var k = f.Pts[at]; Commit(f, a, k, r); f.Pts.RemoveRange(0, at); } // köşe: Z üç ayrı kesiktir
        }
        private void EndDraw(Finger f, float r) { if (f.Pts.Count > 1) Commit(f, f.Pts[0], f.Pts[f.Pts.Count - 1], r); f.Pts.Clear(); }
        private void Commit(Finger f, Vector2 a, Vector2 b, float r)
        {
            if (!Fine || (b - a).magnitude < r * MinSeg) return; if (_segFood != _sim.FoodNo) { _segs.Clear(); _segFood = _sim.FoodNo; } bool kid = _p.Band == AgeBand.Under13; var ids = _k.Crossed(a, b, (float)Config.Cover(_p.Band), kid ? r * .22f : 0, out var shift); a += shift; b += shift;
            void Mark() { _segs.Add(new Seg { A = a, B = b, Touch = f.Id, T = Time.unscaledTime }); Shape(r); Drain(); } if (ids.Count == 0) { _k.Nick((a + b) * .5f); return; } var v = b - a; float l = Mathf.Max(1, v.magnitude), ang = Mathf.Atan2(v.y, v.x); var m = _k.FruitOnScreen(); float off = Mathf.Abs((m.x - a.x) * v.y - (m.y - a.y) * v.x) / l;
            _k.CutPlane(a, b, out var n, out var d); bool perfect = _sim.GuideAngle != null && l > r * 1.1f && Slicer.IsPerfect(-ang, _sim.GuideAngle.Value, off / r); int blades = 1, cuts = _sim.Cuts; if (!_sim.Cut(n, d, perfect, ids)) { _k.Nick((a + b) * .5f); if (_sim.Cuts == cuts && _sim.FoodOn) Mark(); return; } /* aralığın içinden geçen çizgi de şekle sayılır */ foreach (var e in _sim.Events) if (e.Type == Ev.Cut) blades = e.A;
            Haptics.Tap(1); _combo = _comboT > 0 ? _combo + 1 : 0; _comboT = .8f; _s.Cut(_combo); _k.Strike(n, d, blades, (a + b) * .5f, Mathf.Clamp(l / (r * 2.1f) + .12f, .4f, 1)); _k.Juice(a, b); _h.Slash((a + b) * .5f, ang, l * 1.06f, blades, r * .42f, false);
            Mark();
        }

        // ---------- usta kesimi: çizilen şekli tanır ----------
        private static float Turn(Vector2 a, Vector2 b) => Vector2.Angle(a, b); private static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { float K(Vector2 o, Vector2 p, Vector2 q) => (p.x - o.x) * (q.y - o.y) - (p.y - o.y) * (q.x - o.x); return K(a, b, c) * K(a, b, d) < 0 && K(c, d, a) * K(c, d, b) < 0; }
        private void Shape(float r)
        {
            int n = _segs.Count; var z = _segs[n - 1]; Vector2 Dir(int i) => _segs[i].B - _segs[i].A; float now = z.T;
            int run = 1; while (run < n && _segs[n - run - 1].Touch == z.Touch && Turn(Dir(n - run - 1), Dir(n - run)) > 105) run++; if (run >= 5) { _sim.Master(3); return; }
            if (n >= 3 && _segs[n - 3].Touch == z.Touch && now - _segs[n - 3].T < 2.5f && Turn(Dir(n - 3), Dir(n - 2)) > 95 && Turn(Dir(n - 2), Dir(n - 1)) > 95 && Turn(Dir(n - 3), Dir(n - 1)) < 35 && Mathf.Min(Dir(n - 3).magnitude, Dir(n - 1).magnitude) > r * .55f) { _sim.Master(2); return; }
            if (n >= 2 && now - _segs[n - 2].T < 1.8f && Dir(n - 1).magnitude > r * 1.1f && Dir(n - 2).magnitude > r * 1.1f) { float t = Turn(Dir(n - 2), Dir(n - 1)); if (t > 90) t = 180 - t; if (t > 40 && Cross(_segs[n - 2].A, _segs[n - 2].B, z.A, z.B)) _sim.Master(1); }
        }
    }
}
