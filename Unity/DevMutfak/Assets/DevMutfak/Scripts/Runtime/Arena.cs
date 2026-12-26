using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Özel günlerin sahnesi. SpecialSim'i çizer; kural yazmaz. Mutfaktan ayrı durur (x = 120).</summary>
    public sealed class Arena
    {
        private readonly Stage _st; private readonly Kitchen _k; public readonly Transform Root; public readonly Sparks Fx; private readonly Transform[] _set = new Transform[5]; private readonly Material _sand, _sea; public SpecialSim Sim; private float _t, _shake, _sq, _sv; private Vector3 _at, _to; private static readonly Vector3 O = new Vector3(120, 0, 0);
        private readonly List<Animal> _an = new List<Animal>(); private readonly Dictionary<int, Animal> _who = new Dictionary<int, Animal>(); private readonly Dictionary<int, Transform> _cup = new Dictionary<int, Transform>(), _shot = new Dictionary<int, Transform>(); private readonly Dictionary<string, Actor> _foe = new Dictionary<string, Actor>(); private Actor _boss; private int _bossKind;
        private static Mesh _whole; private static readonly Mesh[] Half = new Mesh[2]; private readonly Mesh _bombM;
        // Dev Meyve
        private readonly Transform[,] _skin = new Transform[SpecialSim.Layers, 2]; private readonly Transform _gem; private static readonly int[] LayerFood = { 0, 1, 4, 3 }; private static readonly float[] LayerSize = { 1.95f, 1.6f, 1.28f, .98f }; private readonly float[] _open = new float[SpecialSim.Layers]; private float _gap;
        // Tek Kesik
        private sealed class Piece { public Transform T; public Mesh M; public Vector3 Out; public int To = -1; public float Go; } private readonly Dictionary<Body, Piece> _pc = new Dictionary<Body, Piece>(); private int _food;
        // Dans
        private readonly Transform[] _ring = new Transform[8], _tile = new Transform[14]; private readonly Material[] _ringM = new Material[8], _tileM = new Material[3]; private float _beat; private int _side; private Transform _aim, _hand, _goal; private int _handFood = -1;

        public Arena(Stage st, Kitchen k)
        {
            _st = st; _k = k; Root = Art.Node("Arena", st.Root, O.x, 0, 0); Fx = new Sparks(st.Root, st.Cam.transform, 320); if (_whole == null) { _whole = Kitchen.ToMesh(Slicer.Fruit()); Slicer.Split(Slicer.Fruit(), new Vec3(1, 0, 0), 0, out var a, out var b); Half[0] = Kitchen.ToMesh(a); Half[1] = Kitchen.ToMesh(b); }
            _sand = Art.NewLit(false); _sand.SetFloat("_Grain", .13f); _sand.SetVector("_GrainScale", new Vector4(9, 9, 22, 0)); _sand.SetFloat("_Rim", 0);
            Art.Put(Art.Node("kum", Root), new MeshMaker().Surface(64, 14, (u, v) => { float a = u * Mathf.PI * 2, q = v * 1.4f, r = q * (1 + .05f * Mathf.Sin(3 * a + 2) + .03f * Mathf.Sin(5 * a)), e = Mathf.Clamp01((q - .84f) / .5f); return new Vector3(Mathf.Cos(a) * r * 6.2f, -1.4f * e * e, Mathf.Sin(a) * r * 8.4f - .6f); }, (u, v) => { float w = Mathf.Clamp01((v * 1.4f - .86f) / .07f), q = 1 - .28f * w; return new Color(q, q * .985f, q * .96f); }, .02f, Vector3.up).Build("kum"), _sand, false);
            _sea = new Material(Resources.Load<Shader>("Shaders/DMWater")); Art.Put(Art.Node("deniz", Root, 0, -.2f, 0), new MeshMaker().Face(Color.white, 0, new Vector3(-28, 0, -50), new Vector3(-28, 0, 30), new Vector3(28, 0, 30), Vector3.up).Face(Color.white, 0, new Vector3(-28, 0, -50), new Vector3(28, 0, 30), new Vector3(28, 0, -50), Vector3.up).Build("deniz"), _sea, false);
            for (int i = 0; i < 5; i++) _set[i] = Art.Node("sahne" + i, Root); st.Palm(Root, -4.6f, -6.6f, 4.4f, 1.05f, .2f); st.Palm(Root, 4.7f, -6.2f, 3.9f, 1, 2.8f);
            // Dev Meyve: iç içe dört kabuk ve çekirdekte hazine
            var g = _set[0]; Art.Contact(g, 0, .03f, 0, 5.4f, 4.6f); var nest = new MeshMaker(); for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2; nest.Rod(Art.Hex(i % 2 == 0 ? "#b98350" : "#a06c3d"), .1f, Mathf.Cos(a) * 1.75f, .3f, Mathf.Sin(a) * 1.75f, .2f, .22f, 1.9f, Art.Rot(Mathf.PI / 2, 0, a + .3f * (i % 3 - 1)) , 8); } Art.Model("yuva", g, nest);
            for (int l = 0; l < SpecialSim.Layers; l++) for (int s = 0; s < 2; s++) { var t = Art.Node("kabuk", g); Art.Put(t, Half[s], FoodLook.All[LayerFood[l]].Material); _skin[l, s] = t; }
            _gem = Art.Node("hazine", g, 0, 2.6f, 0); var gm = new MeshMaker().Ball(Art.Hex("#ffc93c"), 1, 0, 0, 0, .74f, seg: 26); for (int i = 0; i < 5; i++) { float a = i / 5f * Mathf.PI * 2 + Mathf.PI / 2; Vector3 P(float q, float r, float z) => new Vector3(Mathf.Cos(q) * r, Mathf.Sin(q) * r, z); gm.Face(Art.Hex("#fff6cf"), .6f, P(a, .5f, .72f), P(a + .628f, .22f, .78f), new Vector3(0, 0, .82f), Vector3.forward).Face(Art.Hex("#fff6cf"), .6f, P(a, .5f, .72f), P(a - .628f, .22f, .78f), new Vector3(0, 0, .82f), Vector3.forward); } Art.Put(_gem, gm.Build("hazine"), Art.Lit);
            // Fırlat: iskele ve halka hedef
            var w = Art.NewLit(false); w.SetFloat("_Grain", .16f); w.SetVector("_GrainScale", new Vector4(26, 3, 2.2f, 0)); var pm = new MeshMaker(); string[] pc = { "#d9ac7c", "#cfa072", "#e0b78a", "#d4a677" }; for (int r = 0; r < 3; r++) for (int i = 0; i < 9; i++) pm.Box(Art.Hex(pc[(i * 7 + r) % 4]), .25f, -3.2f + i * .8f, .06f, .9f - r * 2.45f, .76f, .16f, 1.7f, .03f); Art.Model("iskele", _set[1], pm, 0, 0, 0, true, w);
            _hand = Art.Node("eldeki", _set[1], 0, .1f, 4.4f); Art.Model("kutuk", _set[1], new MeshMaker().Rod(Art.Hex("#a5673f"), .15f, 0, .1f, 0, .8f, .85f, .4f, null, 20).Rod(Art.Hex("#f0d2a0"), .2f, 0, .31f, 0, .7f, .7f, .04f, null, 20), 0, 0, 4.4f);
            _aim = Art.Node("nisan", _set[1]); Art.Put(_aim, new MeshMaker().Ring(Color.white, 1, 0, 0, 0, .6f, .07f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 28).Build("nisan"), Art.NewGlow(null, Art.Hex("#fff27a")), false);
            // Tek Kesik: yuvarlak tahta
            Art.Model("tahta", _set[2], new MeshMaker().Rod(Art.Hex("#8a5a33"), .2f, 0, 0, 0, 2.05f, 2.05f, .22f, Art.Rot(Mathf.PI / 2, 0, 0), 40).Rod(Art.Hex("#d9a96c"), .3f, 0, 0, .1f, 1.92f, 1.92f, .1f, Art.Rot(Mathf.PI / 2, 0, 0), 40), 0, 3.35f, -1.25f);
            // Dans: ışıklı zemin ve halkalar
            string[] tc = { "#ff4f9e", "#3ec6ff", "#ffd24a" }; for (int i = 0; i < 3; i++) _tileM[i] = Art.NewLit(false); var disc = new MeshMaker().Rod(Color.white, .5f, 0, 0, 0, 1, 1.05f, .12f, null, 24).Build("karo"); for (int i = 0; i < _tile.Length; i++) { bool inn = i < 5; int n = inn ? 5 : 9; float a = (inn ? i : i - 5) / (float)n * Mathf.PI * 2 + (inn ? .3f : 0), r = inn ? 2.5f : 4.6f; _tile[i] = Art.Node("karo", _set[3], Mathf.Cos(a) * r, .03f, Mathf.Sin(a) * r * .95f + .3f); Art.Put(_tile[i], disc, _tileM[i % 3]); }
            var rm = new MeshMaker().Ring(Color.white, 1, 0, 0, 0, 1, .05f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 48).Build("halka"); for (int i = 0; i < _ring.Length; i++) { _ringM[i] = Art.NewGlow(null, Color.white); _ring[i] = Art.Node("halka", _set[3]); Art.Put(_ring[i], rm, _ringM[i], false); } _goal = Art.Model("hedef", _set[3], new MeshMaker().Ring(Color.white, 1, 0, 0, 0, 1.3f, .05f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 48), 0, 1.62f, 0, false, Art.NewGlow(null, Color.white));
            // Boss: meydan
            var am = new MeshMaker().Rod(Art.Hex("#8f5bd6"), .2f, 0, .02f, -4.4f, 2.6f, 2.7f, .3f, null, 36).Rod(Art.Hex("#ffd24a"), .5f, 0, .16f, -4.4f, 2.2f, 2.2f, .06f, null, 36); foreach (int s in new[] { -1, 1 }) am.Rod(Art.Hex("#7a4b2a"), .2f, s * 3, 1.4f, -3.2f, .1f, .12f, 2.8f, null, 10).Box(Art.Hex("#e4473c"), .2f, s * 3 - s * .5f, 2.2f, -3.2f, .95f, .9f, .05f, .02f); Art.Model("meydan", _set[4], am);
            var bo = new MeshMaker().Ball(Art.Hex("#3a3550"), 1, 0, 0, 0, 1.1f, seg: 22).Rod(Art.Hex("#6d678c"), .9f, 0, 1.08f, 0, .26f, .3f, .28f, null, 14).Ball(Art.Hex("#ff7a2a"), 1, 0, 1.36f, 0, .2f, seg: 10); foreach (int s in new[] { -1, 1 }) bo.Ball(Color.white, .9f, s * .38f, .2f, .97f, .23f, .26f, .11f, seg: 12).Ball(Art.Hex("#e4473c"), 1, s * .34f, .18f, 1.07f, .12f, .15f, .07f, seg: 10); _bombM = bo.Build("bomba");
            for (int i = 0; i < 12; i++) { var a = new Animal(i % Animal.Kinds, Root); a.Root.gameObject.SetActive(false); _an.Add(a); } Root.gameObject.SetActive(false);
        }

        // ---------- açılış ----------
        public string Foe => Cards.Model[_bossKind];
        public void Open(SpecialSim s, int foe)
        {
            Sim = s; HitPx = null; _bossKind = foe; _t = 0; _shake = _sq = _sv = _gap = 0; _beat = 0; _handFood = -1; Root.gameObject.SetActive(true); for (int i = 0; i < 5; i++) _set[i].gameObject.SetActive(i == (int)s.Kind); Clean(); foreach (var a in _an) { a.Root.gameObject.SetActive(false); a.Root.localScale = Vector3.one; a.Joy = a.Sad = 0; } if (_boss != null) _boss.Root.gameObject.SetActive(false); for (int i = 0; i < _open.Length; i++) _open[i] = 0;
            string[] sky = { "#ffb4c8", "#35b6c9", "#a99be8", "#2a1a52", "#f08a4b" }, sand = { "#ffe0a6", "#f6d59a", "#f3e4ff", "#5a3f9c", "#f0b06a" }, sh = { "#ffd9e4", "#8ee6d3", "#d5ccff", "#4a3a94", "#ffc27a" }, md = { "#f59ab6", "#27bcc4", "#9c8fe0", "#38297a", "#e0703f" }, dp = { "#e07a9c", "#0f86a8", "#7d6fc9", "#2a1a52", "#b34a35" }, sun = { "#fff0dc", "#ffe2b0", "#ffffff", "#cfc4ff", "#ffd0a0" }; int k = (int)s.Kind;
            _sand.color = Art.Hex(sand[k]).linear; _sea.SetColor("_Sh", Art.Hex(sh[k]).linear); _sea.SetColor("_Md", Art.Hex(md[k]).linear); _sea.SetColor("_Dp", Art.Hex(dp[k]).linear); _sea.SetFloat("_Ice", 0);
            Vector3[] at = { new Vector3(0, 7.2f, 16.8f), new Vector3(0, 10.5f, 14.2f), new Vector3(0, 6.4f, 14), new Vector3(0, 13, 12.6f), new Vector3(0, 8f, 16) }, to = { new Vector3(0, 2.7f, 0), new Vector3(0, .5f, -.6f), new Vector3(0, 2.2f, 0), new Vector3(0, 1.2f, -.3f), new Vector3(0, 3.1f, -1) }; _at = O + Art.V(at[k].x, at[k].y, at[k].z); _to = O + Art.V(to[k].x, to[k].y, to[k].z); _st.LookAt(_at, _to, Art.Hex(sky[k]), Art.Hex(sun[k]));
            if (s.Kind == Special.Giant) { for (int l = 0; l < SpecialSim.Layers; l++) for (int q = 0; q < 2; q++) _skin[l, q].gameObject.SetActive(true); Crowd(6, i => new Vector3(i < 3 ? -2.35f - i * .35f : 2.35f + (i - 3) * .35f, 0, 1.7f - i % 3 * 1.5f), 1); }
            if (s.Kind == Special.Dance) { Crowd(6, i => { float a = i / 6f * Mathf.PI * 2 + .52f; return new Vector3(Mathf.Cos(a) * 2.55f, .1f, Mathf.Sin(a) * 2.9f - .1f); }, .8f); _st.Pot.SetParent(_set[3], false); _st.Pot.localPosition = Vector3.zero; _st.JuiceFood = 0; _st.JuiceLevel = .9f; _st.Heat = .6f; _st.Foam = 0; }
            if (s.Kind == Special.Boss) { if (!_foe.TryGetValue(Foe, out _boss)) _foe[Foe] = _boss = new Actor(Foe, _set[4], 2.05f); _boss.Root.gameObject.SetActive(true); _boss.Root.localPosition = Art.V(0, .18f, -4.4f); _boss.Play("Idle"); Crowd(6, i => new Vector3((i % 2 * 2 - 1) * (2.5f + i / 2 * .25f), 0, 1.6f - i / 2 * 1.7f), .85f); }
            if (s.Kind == Special.FewCuts) _food = 0; Events();
        }
        private void Crowd(int n, System.Func<int, Vector3> at, float scale) { for (int i = 0; i < _an.Count; i++) { bool on = i < n; _an[i].Root.gameObject.SetActive(on); if (!on) continue; var p = at(i); _an[i].Root.localPosition = Art.V(p.x, p.y, p.z); _an[i].Root.localScale = Vector3.one * scale; _an[i].Root.localRotation = Art.Q(0, -p.x * .16f, 0); } }
        public void Close() { if (Sim == null) return; Sim = null; Clean(); if (_st.Pot.parent != _st.Root) { _st.Pot.SetParent(_st.Root, false); _st.Pot.localPosition = Art.V(Stage.PotAt.x, Stage.PotAt.y, Stage.PotAt.z); _st.JuiceFood = -1; _st.Heat = 0; } Root.gameObject.SetActive(false); }
        private void Clean() { foreach (var c in _coins) Object.Destroy(c.T.gameObject); _coins.Clear(); foreach (var c in _cup.Values) Object.Destroy(c.gameObject); _cup.Clear(); foreach (var c in _shot.Values) Object.Destroy(c.gameObject); _shot.Clear(); foreach (var p in _pc.Values) { Object.Destroy(p.M); Object.Destroy(p.T.gameObject); } _pc.Clear(); _who.Clear(); }

        // ---------- dokunma için ekran karşılıkları ----------
        private Vector2 Scr(Vector3 w) { var p = _st.Cam.WorldToScreenPoint(w); return new Vector2(p.x, p.y); }
        public static readonly Vector3 GiantAt = new Vector3(0, 2.6f, 0), DiscAt = new Vector3(0, 3.35f, 0); private const float DiscScale = 1.2f;
        public Vector2 Center => Scr(O + (Sim.Kind == Special.FewCuts ? DiscAt : Sim.Kind == Special.Dance ? new Vector3(0, 1.4f, 0) : GiantAt));
        public float RadiusPx { get { float r = Sim.Kind == Special.FewCuts ? (float)Slicer.Radius * DiscScale : 1.7f; var c = O + (Sim.Kind == Special.FewCuts ? DiscAt : GiantAt); return Scr(c + Vector3.right * r).x - Scr(c).x; } }
        /// <summary>Son vuruşun ekrandaki yeri: su oradan sıçrar.</summary>
        public Vector2? HitPx; private Vector3 HitWorld(float r) { var g = O + GiantAt; if (HitPx == null) return g + new Vector3(0, .2f, -r); var o = _st.Cam.transform.position; var d = (_st.Cam.ScreenToWorldPoint(new Vector3(HitPx.Value.x, HitPx.Value.y, 10)) - o).normalized; return o + d * ((g - o).magnitude - r * .85f); }
        public Vector2 HandPx => Scr(O + Art.V(0, .5f, 4.4f));
        public Vector2 CatcherPx(Catcher c, double ahead) => Scr(O + Art.V((float)Sim.XAt(c, ahead), .8f, (float)c.Z));
        public Vector2 ShotPx(Core.Shot s) => Scr(ShotAt(s));
        private static Vector3 ShotAt(Core.Shot s) { float t = (float)s.T, x = Mathf.Lerp((float)s.From, (float)s.To, t); if (s.Back) x = Mathf.Lerp(0, (float)s.BackX, t / Mathf.Max(.05f, (float)s.BackT)); return O + Art.V(x, 3.4f + Mathf.Sin(Mathf.Min(1, t) * Mathf.PI) * 1.2f - t * .6f, Mathf.Lerp(-3.7f, 6.4f, t)); }
        /// <summary>Ekran noktasının yerdeki karşılığı (sağ el x, z).</summary>
        public (double x, double z) Ground(Vector2 p) { var c = _st.Cam.transform.position; var d = _st.Cam.ScreenToWorldPoint(new Vector3(p.x, p.y, 10)) - c; float t = d.y < -.05f ? (.4f - c.y) / d.y : 60; var q = c + d * t; return (q.x - O.x, -q.z); }
        public bool SliceAt(Vector2 a, Vector2 b)
        {
            var c = O + DiscAt; Vec3 C(Vector3 w) { var l = (w - c) * (1 / DiscScale); return new Vec3(l.x, l.y, -l.z); } var cam = _st.Cam; Vec3 o = C(cam.transform.position), p = C(cam.ScreenToWorldPoint(new Vector3(a.x, a.y, 10))) - o, q = C(cam.ScreenToWorldPoint(new Vector3(b.x, b.y, 10))) - o; var n = p.Cross(q).Normalized; return Sim.Slice(n, n.Dot(o));
        }

        // ---------- olaylar ----------
        public void Events()
        {
            for (int i = 0; i < Sim.Events.Count; i++)
            {
                var e = Sim.Events[i]; switch (e.Type)
                {
                    case SEv.Hit: case SEv.Weak: { var f = FoodLook.All[LayerFood[Mathf.Min(e.A, 3)]]; _sv = e.Type == SEv.Weak ? -9 : -5; _shake = e.Type == SEv.Weak ? .16f : .06f; Fx.Splash(HitWorld(LayerSize[Mathf.Min(e.A, 3)]), e.Type == SEv.Weak ? 26 : 9, e.Type == SEv.Weak ? 5.5f : 3, f.F2, f.F1); break; }
                    case SEv.Layer: { int l = e.A - 1; _open[l] = .001f; _gap = 0; _shake = .35f; _sv = -12; var f = FoodLook.All[LayerFood[l]]; Fx.Splash(O + GiantAt, 60, 7, f.F2, f.F1); Fx.Glitter(O + GiantAt, 50, Hud.Gold); Cheer(1.4f); break; }
                    case SEv.Treasure: _sv = -8; _shake = .1f; Fx.Splash(O + GiantAt, 14, 5.5f, Art.Hex("#ffd24a"), Art.Hex("#fff0b0")); break;
                    case SEv.Thrown: _handFood = -1; break;
                    case SEv.Caught: case SEv.RivalHit: { Drop(e.A); if (!_who.TryGetValue(e.B, out var a)) { if (e.Type == SEv.RivalHit && _boss != null) { _boss.Play("Hit_A"); Fx.Splash(_boss.Root.position + Vector3.up * 1.6f, 40, 5, Hud.Red, Hud.Gold); _bye = 1; } _shake = .15f; break; } _who.Remove(e.B); _out.Add((a, 0)); a.Kick(9); a.Joy = 1; Fx.Splash(a.Root.position + Vector3.up, 16, 3, Hud.Gold, Color.white); break; }
                    case SEv.Splat: if (_cup.TryGetValue(e.A, out var ct)) { int fd = _cupFood[e.A]; Fx.Splash(ct.position, 24, 3.5f, FoodLook.All[fd].F2, FoodLook.All[fd].F1); Drop(e.A); } break;
                    case SEv.NewRound: Cut0(); break; case SEv.CutMade: _shake = .1f; Fx.Splash(O + DiscAt + new Vector3(0, 0, -.8f), 26, 4, FoodLook.All[_food].F2, FoodLook.All[_food].F1); break;
                    case SEv.RoundWon: { int n = 0; foreach (var b in Sim.Pieces) if (_pc.TryGetValue(b, out var p)) { p.To = n < _an.Count && _an[n].Root.gameObject.activeSelf ? n : -2; p.Go = -.35f - n * .06f; n++; } Fx.Glitter(O + DiscAt, 40, Hud.Gold); break; }
                    case SEv.RoundLost: foreach (var a in _an) a.Sad = 1; break;
                    case SEv.Beat: _beat = 1; _side = e.A; foreach (var a in _an) if (a.Root.gameObject.activeSelf) a.Kick(e.A % 2 == 0 ? 5 : 3); break;
                    case SEv.Perfect: case SEv.Good: _st.PotKick += e.Type == SEv.Perfect ? 3.4f : 2; _st.Swirl = Mathf.Min(1, .25f + e.B * .06f); { var f = FoodLook.All[(e.B / 5) % 5]; _st.JuiceFood = (e.B / 5) % 5; Fx.Splash(O + new Vector3(0, 1.7f, 0), e.Type == SEv.Perfect ? 26 : 12, 3.5f + Mathf.Min(3, e.B * .15f), f.Drink, f.F1); if (e.B % 5 == 0) { Fx.Glitter(O + Vector3.up * 2, 50, Hud.Gold); Cheer(.9f); _shake = .1f; } } break;
                    case SEv.Miss: _st.Swirl = 0; break;
                    case SEv.Launch: _boss.Play(_boss.Has("Throw") ? "Throw" : "Interact", "Idle"); break;
                    case SEv.Returned: if (_shot.TryGetValue(e.A, out var st)) Fx.Splash(st.position, 22, 4.5f, Hud.Gold, Color.white); break;
                    case SEv.BossHit: _boss.Play("Hit_A", "Idle"); _shake = .16f; Fx.Splash(_boss.Root.position + new Vector3(0, 3, -.8f), 34, 5, Hud.Red, Hud.Gold); break;
                    case SEv.Hurt: _shake = .4f; break; case SEv.Boom: _shake = .5f; Fx.Splash(O + new Vector3(0, 3, -4), 60, 6, Art.Hex("#ff7a2a"), Art.Hex("#3a3550")); break;
                    case SEv.End: if (Sim.Kind == Special.Giant && e.A == 3) { _shake = .6f; Burst(); Fx.Splash(O + GiantAt, 90, 8, Art.Hex("#ffd24a"), Art.Hex("#fff0b0")); } if (e.A > 0) { Cheer(9); for (int q = 0; q < 6; q++) Fx.Glitter(O + new Vector3(Random.Range(-2f, 2f), Random.Range(2f, 6f), 0), 40, Art.Hex(q % 2 == 0 ? "#ffd24a" : "#ff4f9e")); } if (Sim.Kind == Special.Boss) _boss.Play(Sim.BossHp <= 0 ? "Sit_Floor_Down" : "Cheer", Sim.BossHp <= 0 ? "Sit_Floor_Idle" : null); break;
                }
            }
        }
        private sealed class Coin { public Transform T; public Vector3 P, V; public float S; } private readonly List<Coin> _coins = new List<Coin>(); private static Mesh _coinM; private float _joy, _bye;
        /// <summary>Hazine patlar: jetonlar fışkırır, yere düşüp seker.</summary>
        private void Burst() { if (_coinM == null) _coinM = new MeshMaker().Rod(Art.Hex("#ffc93c"), 1, 0, 0, 0, .34f, .34f, .1f, null, 20).Rod(Art.Hex("#fff0b0"), 1, 0, 0, 0, .22f, .22f, .13f, null, 16).Build("jeton"); for (int i = 0; i < 34; i++) { var t = Art.Node("jeton", Root); Art.Put(t, _coinM, Art.Lit); float a = i * 2.4f, q = Random.Range(1.2f, 4.2f); _coins.Add(new Coin { T = t, P = GiantAt, V = new Vector3(Mathf.Cos(a) * q, Random.Range(5f, 10f), Mathf.Sin(a) * q * .8f - 1), S = Random.Range(6f, 14f) }); } }
        private void TickCoins(float dt) { foreach (var c in _coins) { c.V.y -= 19 * dt; c.P += c.V * dt; if (c.P.y < .12f) { c.P.y = .12f; c.V = new Vector3(c.V.x * .5f, Mathf.Abs(c.V.y) > 1.2f ? -c.V.y * .42f : 0, c.V.z * .5f); if (c.V.y == 0) c.S = 0; } c.T.localPosition = c.P; c.T.localRotation = c.S > 0 ? Art.Q(_t * c.S, _t * c.S * .6f, 0) : Quaternion.identity; } } private readonly List<(Animal a, float t)> _out = new List<(Animal, float)>(); private readonly Dictionary<int, int> _cupFood = new Dictionary<int, int>();
        private void Cheer(float s) => _joy = Mathf.Max(_joy, s);
        private void Drop(int id) { if (_cup.TryGetValue(id, out var t)) { Object.Destroy(t.gameObject); _cup.Remove(id); } }
        private void Cut0()
        {
            foreach (var p in _pc.Values) { Object.Destroy(p.M); Object.Destroy(p.T.gameObject); } _pc.Clear(); _food = new[] { 0, 3, 1, 4, 0 }[Sim.Round % 5]; int n = Mathf.Min(_an.Count, Sim.Need), per = n <= 5 ? n : (n + 1) / 2;
            Crowd(n, i => { int row = i / per, c = i % per, inRow = Mathf.Min(per, n - row * per); return new Vector3((c - (inRow - 1) / 2f) * (n <= 5 ? 1f : .84f), 0, 3.3f - row * 1.35f); }, n <= 5 ? .92f : .78f); foreach (var a in _an) { a.Sad = a.Joy = 0; }
        }

        // ---------- kare ----------
        public void Tick(float dt)
        {
            if (Sim == null) return; _t += dt; var s = Sim; _shake = Mathf.Max(0, _shake - dt * .9f); _st.Cam.transform.position = _at + new Vector3(Mathf.Sin(_t * 71), Mathf.Sin(_t * 93), 0) * _shake * .5f; _sv += (-210 * _sq - 11 * _sv) * dt; _sq += _sv * dt; _beat = Mathf.Max(0, _beat - dt * 3.2f); _joy -= dt; float q = Mathf.Clamp(_sq, -.25f, .25f);
            switch (s.Kind)
            {
                case Special.Giant:
                    _gap = Mathf.Lerp(_gap, s.Core ? 0 : 1 - (float)(s.Hp / s.LayerHp), Mathf.Min(1, dt * 12)); for (int l = 0; l < SpecialSim.Layers; l++)
                    {
                        bool open = _open[l] > 0; if (open) _open[l] += dt * 1.5f; bool on = _open[l] < 1.4f; float z = LayerSize[l]; for (int k = 0; k < 2; k++) { var t = _skin[l, k]; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue; int sd = k * 2 - 1; float g = open ? .5f + _open[l] * 6 : l == s.Layer ? _gap * .5f : 0, fall = open ? _open[l] * _open[l] * 4 : 0; t.localPosition = Art.V(sd * g, GiantAt.y + (open ? Mathf.Sin(Mathf.Min(1, _open[l] * 1.6f) * Mathf.PI) * 1.2f : 0) - fall, 0); t.localRotation = Art.Q(0, sd * (open ? _open[l] * 1.6f : _gap * (l == s.Layer ? .22f : 0)), sd * (open ? -_open[l] * 2.2f : 0)); t.localScale = new Vector3(z * (1 - q * .4f), z * (1 + q), z * .8f); }
                    }
                    _gem.gameObject.SetActive(s.Layer >= 2); _gem.localRotation = Art.Q(0, Mathf.Sin(_t * 2) * .5f, 0); _gem.localScale = Vector3.one * (s.Core && s.Over && s.Medal == 3 ? 0 : (s.Core ? 1.2f + .09f * Mathf.Min(12, s.Bonus) : 1) * (1 + q)); break;
                case Special.Throw: TickThrow(dt); break; case Special.FewCuts: TickCuts(dt); break;
                case Special.Dance:
                {
                    int r = 0; _goal.localPosition = Art.V(0, 1.66f * _st.PotSize, 0); _goal.localScale = Vector3.one * _st.PotSize; foreach (var b in s.Beats) { float left = (float)(b.At - s.Clock); if (b.Done || left > SpecialSim.Approach || r >= _ring.Length) continue; float a = Mathf.Max(-.15f, left / (float)SpecialSim.Approach), near = Mathf.Clamp01(1 - Mathf.Abs(left) * 5); var t = _ring[r]; t.gameObject.SetActive(true); t.localPosition = _goal.localPosition; float w = (1.3f + a * 2.2f) * _st.PotSize; t.localScale = new Vector3(w, 1.4f + near * 2, w); _ringM[r].color = Color.Lerp(Art.Hex(b.Side == 0 ? "#ff5fa8" : "#5fd8ff"), Art.Hex("#fff27a"), near).linear; r++; } for (; r < _ring.Length; r++) _ring[r].gameObject.SetActive(false);
                    string[] tc = { "#ff4f9e", "#3ec6ff", "#ffd24a" }; for (int i = 0; i < 3; i++) _tileM[i].color = Color.Lerp(Art.Hex(tc[i]) * .55f, Art.Hex(tc[i]), _side % 3 == i ? _beat : .1f).linear; for (int i = 0; i < _tile.Length; i++) _tile[i].localScale = new Vector3(1, 1 + (i % 3 == _side % 3 ? _beat * 2 : 0), 1); _st.Tick(dt, _t); break;
                }
                default: TickBoss(dt); break;
            }
            for (int i = _out.Count - 1; i >= 0; i--) { var (a, t) = _out[i]; t += dt; var p = a.Root.localPosition; p.y = Mathf.Abs(Mathf.Sin(t * 12)) * .7f; if (t > .5f) p.x += (p.x < 0 ? -1 : 1) * dt * 7; a.Root.localPosition = p; if (t > 1.4f) { a.Root.gameObject.SetActive(false); a.Joy = 0; _out.RemoveAt(i); } else _out[i] = (a, t); }
            bool crowd = s.Kind != Special.Throw && s.Kind != Special.FewCuts; for (int i = 0; i < _an.Count; i++) { var a = _an[i]; if (!a.Root.gameObject.activeSelf) continue; if (crowd) { a.Joy = _joy > 0 ? 1 : 0; var p = a.Root.localPosition; p.y = (s.Kind == Special.Dance ? .1f + _beat * .25f * (i % 2 == _side % 2 ? 1 : .3f) : 0) + (_joy > 0 ? Mathf.Abs(Mathf.Sin(_t * 9 + i)) * .5f : 0); a.Root.localPosition = p; } a.Tick(dt, _t, false); }
            TickCoins(dt); Fx.Tick(dt);
        }
        private void TickThrow(float dt)
        {
            var s = Sim; foreach (var c in s.Catchers)
            {
                if (c.Rival) { if (_boss == null || !_boss.Root.gameObject.activeSelf || _boss.Root.parent != _set[1]) { if (!_foe.TryGetValue("rival1", out _boss)) _foe["rival1"] = _boss = new Actor("rival", _set[1], .95f); _boss.Root.gameObject.SetActive(true); _boss.Play("Running_A"); _bye = 0; } _boss.Root.localPosition = Art.V((float)c.X, .12f, (float)c.Z); _boss.Root.localRotation = Art.Q(0, Mathf.PI / 2, 0); continue; }
                if (!_who.TryGetValue(c.Id, out var a)) { foreach (var x in _an) if (!x.Root.gameObject.activeSelf) { a = x; break; } if (a == null) continue; _who[c.Id] = a; a.Root.gameObject.SetActive(true); a.Joy = a.Sad = 0; a.Root.localScale = Vector3.one * .92f; a.Kick(6); } float w = Mathf.Clamp01((float)c.WalkIn / .5f); a.Root.localPosition = Art.V((float)c.X, .14f + Mathf.Sin(w * Mathf.PI) * 1.2f + Mathf.Abs(Mathf.Sin(_t * 7 + c.Id)) * .1f, (float)c.Z); a.Root.localRotation = Art.Q(0, Mathf.Cos((float)(s.Clock * c.Speed * 1.6 + c.Phase)) * .5f, 0); a.Joy = Mathf.Sin(_t * 1.7f + c.Id) > .2f ? 1 : 0;
            }
            bool rv = false; foreach (var c in s.Catchers) rv |= c.Rival; if (_boss != null && _boss.Root.parent == _set[1]) { if (!rv) { _bye -= dt; if (_bye <= 0) _boss.Root.gameObject.SetActive(false); } if (_boss.Root.gameObject.activeSelf) _boss.Tick(dt); }
            foreach (var g in s.InAir) { if (!_cup.TryGetValue(g.Id, out var t)) { _cup[g.Id] = t = _k.NewGlass(g.Food, _set[1], out _); t.localScale = Vector3.one * 1.9f; _cupFood[g.Id] = g.Food; } float k = Mathf.Min(1, (float)g.T); t.localPosition = Art.V((float)g.X * k, .5f + Mathf.Sin(k * Mathf.PI) * 2.6f + k * .3f, Mathf.Lerp(4.4f, (float)g.Z, k)); t.localRotation = Art.Q(-k * 6.28f, 0, k * 2); }
            if (s.CanThrow && _handFood != s.NextGlass) { for (int i = _hand.childCount - 1; i >= 0; i--) Object.Destroy(_hand.GetChild(i).gameObject); _handFood = s.NextGlass; var t = _k.NewGlass(_handFood, _hand, out _); t.localPosition = Art.V(0, .28f, 0); t.localScale = Vector3.one * 2.3f; } _hand.gameObject.SetActive(s.CanThrow && _handFood >= 0); _hand.localPosition = Art.V(0, .1f + Mathf.Abs(Mathf.Sin(_t * 4)) * .12f, 4.4f);
        }
        /// <summary>Parmak sürüklenirken bardağın düşeceği yer.</summary>
        public void Aim((double x, double z)? p) { _aim.gameObject.SetActive(p != null); if (p != null) { _aim.localPosition = Art.V((float)p.Value.x, .3f, (float)p.Value.z); _aim.localScale = Vector3.one * (1 + .1f * Mathf.Sin(_t * 14)); } }
        private void TickCuts(float dt)
        {
            var s = Sim; var gone = new List<Body>(); foreach (var e in _pc) if (!s.Pieces.Contains(e.Key)) gone.Add(e.Key); foreach (var b in gone) { Object.Destroy(_pc[b].M); Object.Destroy(_pc[b].T.gameObject); _pc.Remove(b); }
            foreach (var b in s.Pieces) if (!_pc.ContainsKey(b)) { var m = Kitchen.ToMesh(b); var t = Art.Node("dilim", _set[2]); Art.Put(t, m, FoodLook.All[_food].Material); var c = b.Center; _pc[b] = new Piece { T = t, M = m, Out = s.Pieces.Count > 1 ? Art.V((float)c.X, (float)c.Y, 0) * .13f : Vector3.zero }; }
            foreach (var p in _pc.Values)
            {
                if (p.To == -1) { float w = s.Pause > 0 && !s.RoundWon ? Mathf.Sin(_t * 40) * .03f : 0; p.T.localPosition = Vector3.Lerp(p.T.localPosition == Vector3.zero ? DiscAt : p.T.localPosition, DiscAt + p.Out + new Vector3(w, 0, 0), Mathf.Min(1, dt * 12)); p.T.localScale = Vector3.one * DiscScale; continue; }
                p.Go += dt * 1.7f; if (p.Go < 0) { p.T.localScale = Vector3.one * DiscScale * 1.05f; continue; } float k = Mathf.Clamp01(p.Go); var to = p.To >= 0 ? _an[p.To].Root.localPosition + new Vector3(0, .8f, -.4f) : DiscAt + p.Out * 30; p.T.localPosition = Vector3.Lerp(DiscAt + p.Out, to, k * k * (3 - 2 * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .8f; p.T.localScale = Vector3.one * DiscScale * (1 - k * .75f); if (k >= 1 && p.To >= 0 && _an[p.To].Joy < 1) { _an[p.To].Joy = 1; _an[p.To].Kick(9); Fx.Glitter(_an[p.To].Root.position + Vector3.up * 1.6f, 10, Hud.Gold); } if (k >= 1) p.T.localScale = Vector3.zero;
            }
            for (int i = 0; i < _an.Count; i++) { var a = _an[i]; if (!a.Root.gameObject.activeSelf) continue; var p = a.Root.localPosition; p.y = a.Joy > .5f ? Mathf.Abs(Mathf.Sin(_t * 10 + i)) * .4f : 0; a.Root.localPosition = p; }
        }
        private void TickBoss(float dt)
        {
            var s = Sim; _boss.Tick(dt); _boss.Root.localRotation = Art.Q(0, Mathf.Sin(_t * 1.3f) * .12f, 0); float hot = s.BossHp <= s.BossMax / 2 ? 1 + Mathf.Abs(Mathf.Sin(_t * 6)) * .04f : 1; _boss.Root.localScale = Vector3.one * 2.05f * hot; var live = new HashSet<int>();
            foreach (var x in s.Shots)
            {
                live.Add(x.Id); if (!_shot.TryGetValue(x.Id, out var t)) { if (x.Bomb) { t = Art.Node("bomba", _set[4]); Art.Put(t, _bombM, Art.Lit); } else { t = Art.Node("atis", _set[4]); for (int i = 0; i < 2; i++) { var h = Art.Node("yarim", t); Art.Put(h, Half[i], FoodLook.All[x.Food].Material); } } _shot[x.Id] = t; }
                t.position = ShotAt(x); float z = x.Bomb ? .62f : .56f; t.localScale = Vector3.one * z; t.localRotation = x.Bomb ? Art.Q(0, Mathf.Sin(_t * 5) * .4f, Mathf.Sin(_t * 9) * .15f) : Art.Q(_t * (x.Back ? -14 : 4) + x.Id, 0, x.Back ? _t * 9 : .4f); if (!x.Bomb) for (int i = 0; i < 2; i++) t.GetChild(i).localPosition = new Vector3((i * 2 - 1) * (x.Back ? .55f : 0), 0, 0);
            }
            foreach (int id in new List<int>(_shot.Keys)) if (!live.Contains(id)) { Object.Destroy(_shot[id].gameObject); _shot.Remove(id); }
        }
    }
}
