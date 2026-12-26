using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Bir günün hareketli görüntüsü. DaySim'in durumunu okur, olaylarını çizer; kural yazmaz.</summary>
    public sealed class Kitchen
    {
        public const float FruitZ = 6.25f, R = (float)Slicer.Radius;
        private sealed class ChunkView { public Transform T; public Mesh M; public float Age; }
        private sealed class Guest { public Animal A; public Customer C; public Transform Glass, Juice; public Transform Crown; public float Leave = -1, Wait; public bool Happy; }
        private sealed class GlassView { public Transform T; public Vector3 From; public float Fly0, Arc; }
        private sealed class Flying { public Transform T; public Vector3 From; public Guest G; public float Age; }

        public readonly Stage Stage; public readonly Sparks Fx; public readonly Slices Slices; public DaySim Sim; public float Time;
        public readonly Transform Fruit; public float Slow, ShakeAmount; public Vector3 LastServed { get; private set; } private float _stop, _sq, _sv, _x, _up, _roll, _t0;
        private readonly Dictionary<int, ChunkView> _chunks = new Dictionary<int, ChunkView>(); private readonly Dictionary<int, Guest> _guests = new Dictionary<int, Guest>(); private readonly List<Guest> _leaving = new List<Guest>(); private readonly Dictionary<Glass, GlassView> _glasses = new Dictionary<Glass, GlassView>();
        private readonly List<Animal>[] _pool = new List<Animal>[Animal.Kinds]; private readonly Transform[] _mob = new Transform[30]; private readonly List<Transform> _knives = new List<Transform>(); private readonly float[] _kt = new float[8], _ks = new float[8]; private readonly Vector3[] _kp = new Vector3[8], _ke = new Vector3[8]; private int _ki;
        private readonly List<Flying> _fly = new List<Flying>(); public Actor Rival { get; private set; } private readonly Actor[] _foes = new Actor[4]; private int _blade; private Vector3 _rv = Stage.RivalAt; private float _cheerT; private bool _down; private readonly Transform _loot; private readonly Mesh _crownM; private readonly Transform[] _rcup = new Transform[9]; private readonly Transform _stone; private float _stSq, _stV, _cheer; private readonly Mesh _gold; private readonly Transform _seed, _item; private Animal _giant; private float _gt; private int _kind, _crate; private readonly Mesh _cup, _juice, _straw; private readonly Material _cupM; private readonly Material[] _juiceM = new Material[FoodLook.All.Length]; private readonly List<int> _gone = new List<int>(); private readonly List<Glass> _goneG = new List<Glass>();
        public Material KnifeSharp; private readonly Transform _armor, _armor2, _bomb, _spark, _pin; private float _puff;

        public Kitchen(Stage st)
        {
            Stage = st; Fx = new Sparks(st.Root, st.Cam.transform); Slices = new Slices(st); st.SetHeap(Slices.Sample, Art.Lit); Slices.OnPot = f => { st.PotKick += .35f; if (Random.value < .12f) Fx.Splash(st.Belt.TransformPoint(Art.V(st.PotMouth.x, st.PotMouth.y, st.PotMouth.z)), 2, 1.4f, FoodLook.All[f].F2, FoodLook.All[f].F1); };
            Fruit = Art.Node("Meyve", st.Belt, 0, R, FruitZ); var gold = Art.Hex("#f8c044"); _seed = Art.Model("cekirdek", Fruit, new MeshMaker().Ball(gold, .95f, 0, 0, 0, .2f, .3f, .14f).Ball(Art.Hex("#fff7c2"), .5f, -.06f, .11f, .1f, .05f, seg: 8)); _item = Art.Model("esya", Fruit, new MeshMaker().Ball(Art.Hex("#ff6fb5"), .9f, 0, 0, 0, .26f, .26f, .12f).Ball(Color.white, .3f, -.07f, .07f, .11f, .035f, seg: 8).Ball(Color.white, .3f, .07f, .07f, .11f, .035f, seg: 8).Ball(Color.white, .3f, -.07f, -.07f, .11f, .035f, seg: 8).Ball(Color.white, .3f, .07f, -.07f, .11f, .035f, seg: 8));
            KnifeSharp = Art.NewLit(false); KnifeSharp.color = Art.Hex("#f4f9ff").linear; var bm = new MeshMaker().Box(Color.white, 1, 0, .31f, 0, 2.7f, .62f, .05f, .02f).Build("bicak"); var hm = new MeshMaker().Box(Art.Hex("#e4473c"), .4f, 1.75f, .5f, 0, .85f, .3f, .16f, .06f).Build("sap");
            for (int i = 0; i < 8; i++) { var k = Art.Node("bicak", Fruit); var b = Art.Node("celik", k); Art.Put(b, bm, KnifeSharp, false); Art.Put(Art.Node("sap", k), hm, Art.Lit, false); k.gameObject.SetActive(false); _knives.Add(k); _kt[i] = 9; }
            for (int i = 0; i < _pool.Length; i++) _pool[i] = new List<Animal>();
            // huylu meyveler: zırh (iki darbe), bomba (dokunma), pinyata (vurdukça jeton)
            Color st1 = Art.Hex("#8fa3c4"), st2 = Art.Hex("#5d6f96"), dark = Art.Hex("#2a2440"), sun = Art.Hex("#ffc93c"); MeshMaker Shell() { var q = new MeshMaker().Ball(st1, .95f, 0, 0, 0, 1.06f, seg: 26); foreach (float a in new[] { 0f, Mathf.PI / 2 }) q.Ring(st2, .9f, 0, 0, 0, 1.06f, .1f, Art.Rot(0, a, 0), 1, 34); q.Ring(sun, 1, 0, 0, 0, 1.07f, .11f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 34); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; q.Ball(st2, 1, Mathf.Cos(a) * 1.17f, 0, Mathf.Sin(a) * 1.17f, .075f, seg: 8); } foreach (int s in new[] { -1, 1 }) q.Ball(Color.white, .9f, s * .36f, .42f, .9f, .2f, .22f, .1f, seg: 12).Ball(dark, 1, s * .33f, .4f, .99f, .1f, .12f, .05f, seg: 10).Box(dark, .3f, s * .36f, .66f, .92f, .42f, .1f, .1f, .03f, Art.Rot(-.5f, 0, s * .4f)); return q; }
            _armor = Art.Model("zirh", Fruit, Shell()); var ck = Shell(); for (int s = 0; s < 3; s++) for (int i = 0; i < 5; i++) { float a = s * 2.1f + 1.2f + i * .16f, b = .75f - i * .32f + s * .1f, c = Mathf.Cos(b); ck.Box(dark, .1f, Mathf.Cos(a) * c * 1.09f, Mathf.Sin(b) * 1.09f, Mathf.Sin(a) * c * 1.09f, .09f, .42f, .09f, .02f, Art.Rot(0, Mathf.PI / 2 - a, i % 2 == 0 ? .6f : -.6f)); } _armor2 = Art.Model("zirh-catlak", Fruit, ck);
            var bo = new MeshMaker().Ball(Art.Hex("#3a3550"), 1, 0, 0, 0, .95f, seg: 26).Rod(Art.Hex("#6d678c"), .9f, 0, .93f, 0, .24f, .28f, .26f, null, 16).Rod(Art.Hex("#e0b45e"), .2f, .09f, 1.2f, 0, .05f, .05f, .42f, Art.Rot(0, 0, -.45f), 8); foreach (int s in new[] { -1, 1 }) bo.Ball(Color.white, .9f, s * .33f, .2f, .84f, .2f, .23f, .1f, seg: 12).Ball(Art.Hex("#e4473c"), 1, s * .3f, .18f, .92f, .11f, .13f, .06f, seg: 10).Box(Art.Hex("#e4473c"), .5f, s * .33f, .48f, .83f, .44f, .11f, .1f, .03f, Art.Rot(-.4f, 0, s * .45f)); for (int i = 0; i < 6; i++) bo.Box(Color.white, .6f, -.3f + i * .12f, -.28f + (i % 2) * .06f, .92f, .11f, .15f, .06f, .02f); _bomb = Art.Model("bomba", Fruit, bo); _spark = Art.Model("kivilcim", _bomb, new MeshMaker().Ball(Art.Hex("#ffe27a"), 1, 0, 0, 0, .16f, seg: 8).Ball(Art.Hex("#ff7a2a"), 1, 0, 0, 0, .1f, .26f, .1f, seg: 8).Ball(Art.Hex("#ff7a2a"), 1, 0, 0, 0, .26f, .1f, .1f, seg: 8), .2f, 1.42f, 0);
            var pi = new MeshMaker(); string[] pc = { "#ff4f9e", "#ffd24a", "#3ec6ff", "#7ee05a", "#ff8a3a" }; pi.Ball(Art.Hex("#ff4f9e"), .3f, 0, 0, 0, .96f, seg: 26); for (int i = 0; i < 5; i++) { float y0 = -.62f + i * .31f; pi.Ring(Art.Hex(pc[i]), .25f, 0, y0, 0, Mathf.Sqrt(.88f - y0 * y0), .1f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 34); } var dirs = new[] { new Vector3(1, .15f, .2f), new Vector3(-1, .15f, .2f), new Vector3(.62f, .85f, 0), new Vector3(-.62f, .85f, 0) }; for (int i = 0; i < 4; i++) { var u = dirs[i].normalized; pi.Rod(Art.Hex(pc[i]), .2f, u.x * 1.2f, u.y * 1.2f, u.z * 1.2f, 0, .28f, .75f, Art.Rot(0, 0, -Mathf.Atan2(u.x, u.y)), 14).Ball(sun, .9f, u.x * 1.6f, u.y * 1.6f, u.z * 1.6f, .12f, seg: 8); } foreach (int s in new[] { -1, 1 }) pi.Ball(Color.white, .9f, s * .3f, .2f, .92f, .19f, .22f, .1f, seg: 12).Ball(dark, 1, s * .28f, .2f, 1.01f, .1f, .13f, .05f, seg: 10); pi.Ball(Art.Hex("#c2183a"), .5f, 0, -.2f, .95f, .22f, .15f, .08f, seg: 12); _pin = Art.Model("pinyata", Fruit, pi);
            // bileme taşı: uykulu yüzlü, üstünden kaydırılır
            var ink = Art.Hex("#2a2440"); var sm = new MeshMaker().Box(Art.Hex("#7f93bd"), .25f, 0, 0, 0, 2.7f, 1f, 1.5f, .24f).Box(Art.Hex("#c3d1ee"), .7f, 0, .5f, 0, 2.4f, .12f, 1.2f, .05f); foreach (int s in new[] { -1, 1 }) sm.Ball(Color.white, .7f, s * .42f, .05f, .74f, .17f, .19f, .07f).Ball(ink, .9f, s * .4f, .03f, .8f, .09f, .11f, .04f).Ball(Art.Hex("#ffa9c4"), .1f, s * .75f, -.14f, .74f, .12f, .07f, .04f, seg: 10); sm.Ring(ink, .5f, 0, -.12f, .77f, .13f, .03f, Art.Rot(0, 0, Mathf.PI), .5f, 12);
            _stone = Art.Model("bilemetasi", st.Belt, sm, 0, .75f, FruitZ); _stone.gameObject.SetActive(false); _gold = new MeshMaker().Ring(Art.Hex("#ffc93c"), 1, 0, .53f, 0, .215f, .035f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 22).Ring(Art.Hex("#ffc93c"), 1, 0, .07f, 0, .165f, .03f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 22).Ball(Art.Hex("#ffe27a"), 1, 0, .3f, .19f, .1f, .1f, .03f, seg: 10).Build("altinhalka");
            _cup = new MeshMaker().Turn(Color.white, 1, new[] { new Vector2(.155f, .02f), new Vector2(.165f, .1f), new Vector2(.2f, .5f), new Vector2(.212f, .53f) }, 20).Build("bardak"); _juice = new MeshMaker().Rod(Color.white, .8f, 0, .19f, 0, .182f, .142f, .38f, null, 18).Build("su"); _straw = new MeshMaker().Rod(Art.Hex("#3ec6ff"), .5f, .06f, .62f, 0, .025f, .025f, .46f, Art.Rot(0, 0, -.25f), 8).Ring(Color.white, .9f, 0, .53f, 0, .205f, .014f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 20).Build("pipet"); _cupM = Art.NewGlow(null, new Color(1, 1, 1, .24f));
            Rival = _foes[0] = new Actor("rival", st.Root, .92f); _loot = NewGlass(0, Rival.Root, out _); _loot.localPosition = Art.V(.1f, 1.15f, .75f); _loot.localScale = Vector3.one * 1.4f; for (int i = 0; i < 9; i++) { _rcup[i] = NewGlass(8, st.Root, out _); _rcup[i].localPosition = Art.V(Stage.RivalAt.x - .5f + i % 3 * .5f, .89f + i / 3 * .3f, Stage.RivalAt.z + 1.05f); }
            var cr = new MeshMaker().Rod(Art.Hex("#ffc93c"), 1, 0, 0, 0, .34f, .3f, .2f, null, 18); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; cr.Rod(Art.Hex("#ffc93c"), 1, Mathf.Cos(a) * .3f, .2f, Mathf.Sin(a) * .3f, 0, .1f, .26f, null, 8).Ball(Art.Hex(i % 2 == 0 ? "#e4473c" : "#3ec6ff"), 1, Mathf.Cos(a) * .33f, 0, Mathf.Sin(a) * .33f, .055f, seg: 8); } _crownM = cr.Build("tac");
            for (int i = 0; i < _mob.Length; i++) { int k = i * 5 % Animal.Kinds; var m = new MeshMaker(); Color a = Art.Hex(Animal.Main[k]); m.Ball(a, .06f, 0, .38f, 0, .36f, .4f, .33f, seg: 12).Ball(a, .06f, 0, .88f, 0, .4f, .36f, .36f, seg: 12); foreach (int s in new[] { -1, 1 }) m.Ball(k == 4 ? Art.Hex("#35304a") : a, .06f, s * .24f, 1.22f, 0, .11f, k == 0 ? .26f : .14f, .08f, seg: 8).Ball(Art.Hex("#1d1216"), .9f, s * .15f, .92f, .33f, .055f, .07f, .05f, seg: 8); var t = i < 17 ? i < 3 ? new Vector2(-2.75f + .15f * i, 2.5f - i * .62f) : new Vector2(-2.3f - .5f * Mathf.Sin(i * .9f), -5.2f - (i - 3) * .55f) : new Vector2(2.75f + .35f * Mathf.Sin(i * 1.1f), -2.9f - (i - 17) * .5f); _mob[i] = Art.Model("kuyruk", st.Root, m, t.x, 0, t.y); _mob[i].localRotation = Art.Q(0, i < 17 ? .5f : -.4f, 0); }
        }

        public void Begin(DaySim sim, Progress p)
        {
            foreach (var c in _chunks.Values) Drop(c); _chunks.Clear(); foreach (var x in _toss) Drop(x.C); _toss.Clear(); foreach (var g in _guests.Values) Free(g); _guests.Clear(); foreach (var g in _leaving) Free(g); _leaving.Clear(); foreach (var g in _glasses.Values) Object.Destroy(g.T.gameObject); _glasses.Clear(); foreach (var f in _fly) Object.Destroy(f.T.gameObject); _fly.Clear(); _cheer = 0; Stage.Swirl = Stage.Foam = 0; Slices.Clear(); if (_giant != null) { Back(_giant); _giant = null; }
            int fo = (int)sim.Foe; if (_foes[fo] == null) _foes[fo] = new Actor(Cards.Model[fo], Stage.Root, .92f); Rival = _foes[fo]; for (int i = 0; i < 4; i++) if (_foes[i] != null) On(_foes[i].Root, i == fo); _loot.SetParent(Rival.Root, false); _blade = p.Level(Station.Knife); KnifeSharp.color = Color.Lerp(Cards.BladeColor(_blade), Color.white, .55f).linear;
            Helpers(sim.Staged ? p.Pets : 0, p); _mky = 0; _mkOut = 9; if (_monkey != null) _monkey.Root.gameObject.SetActive(false); Sim = sim; Slow = 0; _rv = Stage.RivalAt; _down = false; _cheerT = 0; Rival.Play("Interact"); _crate = 0; Mood(); Stage.SetBuilt(p.Built(Config.Locate(sim.Day).floor)); Stage.Focus(sim.Staged ? sim.Plan[0].Kind : (SceneKind?)null, true); Stage.SetLevels(p.Level(Station.Cook), p.Level(Station.Serve)); Stage.ShowCrate(0); foreach (var k in _knives) k.gameObject.SetActive(false);
        }
        /// <summary>Günün gökyüzü; kısa özel sahneden dönünce yeniden kurulur.</summary>
        public void Mood() { int vn = Config.VenueOf(Sim.Day); Stage.SetFloor(vn); var (dd, ff) = Config.Locate(Sim.Day); if (vn == ff % 3) Stage.SetMood(new[] { 3, 0, 0, 0, 1, 0, 2, 1, 3, 0 }[dd % 10]); }
        private void Drop(ChunkView c) { Object.Destroy(c.M); Object.Destroy(c.T.gameObject); }
        private Animal Take(int kind) { var l = _pool[kind]; Animal a; if (l.Count > 0) { a = l[l.Count - 1]; l.RemoveAt(l.Count - 1); a.Root.gameObject.SetActive(true); } else a = new Animal(kind, Stage.Root); a.Sad = a.Joy = a.Squash = a.SquashV = 0; a.Root.localScale = Vector3.one; return a; }
        private void Back(Animal a) { a.Root.gameObject.SetActive(false); _pool[a.Kind].Add(a); }
        private void Free(Guest g) { if (g.Crown) Object.Destroy(g.Crown.gameObject); g.Crown = null; if (g.Glass) Object.Destroy(g.Glass.gameObject); g.Glass = null; Back(g.A); }
        public Transform NewGlass(int food, Transform parent, out Transform juice, bool gold = false)
        {
            var t = Art.Node("bardak", parent); if (!_juiceM[food]) { _juiceM[food] = Art.NewLit(false); _juiceM[food].color = FoodLook.All[food].Drink.linear; } juice = Art.Node("su", t, 0, .04f, 0); Art.Put(juice, _juice, _juiceM[food]); Art.Put(Art.Node("pipet", t), _straw, Art.Lit, false); Art.Put(Art.Node("cam", t), _cup, _cupM, false); if (gold) Art.Put(Art.Node("altin", t), _gold, Art.Lit, false); return t;
        }

        // ---------- olaylar ----------
        public Vector3 FruitWorld => Stage.Belt.TransformPoint(Art.V(_x, R + _up, FruitZ));
        public Vector3 GuestWorld(Customer c) => _guests.TryGetValue(c.Id, out var g) ? g.A.Root.position : Vector3.zero;
        public Vector3 PotWorld => Stage.Pot.position + Vector3.up * 1.05f;
        public Transform ChunkView_(int id) => _chunks.TryGetValue(id, out var c) ? c.T : null;

        public void On(GameEvent e)
        {
            var look = FoodLook.All[Sim.FoodKind];
            switch (e.Type)
            {
                case Ev.FoodDropped: _t0 = Time; _x = _up = 0; _roll = Random.Range(-.3f, .3f); break;
                case Ev.FoodLanded: _sv = -9; ShakeAmount = .16f; Fx.Splash(FruitWorld - Vector3.up * R, 6, 2, Art.Hex("#fff3d6"), Art.Hex("#e9cf9f")); break;
                case Ev.IceOpen: _sv = -10; ShakeAmount = .3f; Fx.Splash(FruitWorld, 46, 6, Color.white, Art.Hex("#8fd9ff")); Fx.Steam(FruitWorld, 8, 1); break;
                case Ev.MonkeyStole: MonkeyLoot(e.A); ShakeAmount = .15f; break; case Ev.MonkeyHit: ShakeAmount = .3f; Fx.Glitter(_mkAt + Vector3.up, 60, Art.Hex("#ffd24a")); if (e.B == 1) Fx.Splash(_mkAt + Vector3.up * 1.6f, 34, 5, look.F2, look.F1); break;
                case Ev.ShellHit: _sv = -7; ShakeAmount = .2f; Fx.Glitter(FruitWorld + new Vector3(0, .5f, -.8f), 26, Art.Hex("#fff0b0")); break;
                case Ev.ShellOpen: _sv = -10; ShakeAmount = .3f; Fx.Splash(FruitWorld, 34, 5, Art.Hex("#8fa3c4"), Art.Hex("#ffc93c")); break;
                case Ev.Boom: ShakeAmount = .6f; Fx.Splash(FruitWorld, 60, 6, Art.Hex("#ff7a2a"), Art.Hex("#3a3550")); Fx.Glitter(FruitWorld, 60, Art.Hex("#ffd24a")); Fx.Steam(FruitWorld, 14, 1.4f); Rival.Play("Cheer"); _cheerT = 2; break;
                case Ev.BombGone: Fx.Steam(FruitWorld, 5, .6f); Fx.Glitter(FruitWorld, 24, Art.Hex("#7ee05a")); break;
                case Ev.PinataHit: _sv = -8; ShakeAmount = .14f; Fx.Splash(FruitWorld, 8, 4, Art.Hex("#ffd24a"), Art.Hex(e.A % 2 == 0 ? "#ff4f9e" : "#3ec6ff")); break;
                case Ev.PinataBurst: ShakeAmount = .4f; Fx.Confetti(); Fx.Splash(FruitWorld, 60, 6, Art.Hex("#ffd24a"), Art.Hex("#ff4f9e")); break;
                case Ev.Surge: Rival.Play("Cheer", "Interact"); break;
                case Ev.Spell: Rival.Play(Rival.Has("Spellcast_Raise") ? "Spellcast_Raise" : "Cheer", "Interact"); _cheerT = 0; Fx.Glitter(Rival.Root.position + Vector3.up * 2.2f, 50, Art.Hex("#b08cff")); Fx.Glitter(FruitWorld, 70, Art.Hex("#b08cff")); ShakeAmount = .15f; break;
                case Ev.BombSent: Rival.Play(Rival.Has("Throw") ? "Throw" : "Cheer", "Interact"); _cheerT = 0; Fx.Steam(Rival.Root.position + Vector3.up * 2.2f, 6, .5f); break;
                case Ev.Shock: Rival.Play("Hit_A", "Interact"); Fx.Glitter(Rival.Root.position + Vector3.up * 1.8f, 50, Art.Hex("#ffd24a")); ShakeAmount = .2f; break;
                case Ev.StoneDropped: _stSq = _stV = 0; _x = _up = 0; break;
                case Ev.StoneLanded: _stV = -7; ShakeAmount = .2f; Fx.Splash(FruitWorld - Vector3.up * R, 8, 2.2f, Art.Hex("#fff3d6"), Art.Hex("#c3d1ee")); break;
                case Ev.HoneStroke: _stV = -6; ShakeAmount = .12f; Fx.Glitter(FruitWorld - Vector3.up * .5f, 26, Art.Hex("#ffd24a")); break;
                case Ev.StoneGone: Fx.Glitter(FruitWorld - Vector3.up * .5f, 14, Color.white); break;
                case Ev.FoamUp: Stage.PotKick += 4; Fx.Glitter(PotTop, 16, Art.Hex("#ffd24a")); break;
                case Ev.GoldGlass: Fx.Glitter(PotTop + Vector3.up * .6f, 44, Art.Hex("#ffd24a")); break;
                case Ev.Swept: if (_guests.TryGetValue(e.A, out var sg)) { sg.Wait = .17f; _fly.Add(new Flying { T = NewGlass(sg.C.Want, Stage.Root, out _, sg.C.Gold), From = Stage.GlassSlot(e.B, 0), G = sg }); Stage.Give(); } break;
                case Ev.Chain: Fx.Glitter(LastServed + Vector3.up * 1.6f, e.A == 3 ? 70 : 24, Art.Hex("#f8c044")); if (e.A == 3) { _cheer = 1.6f; ShakeAmount = .12f; } break;
                case Ev.PerfectCut: Fx.Glitter(FruitWorld, 40, Art.Hex("#ffe27a")); break;
                case Ev.FrenzyStart: Fx.Glitter(FruitWorld, 30, Art.Hex("#ffcf5a")); break;
                case Ev.Spray: Slices.Burst(new Vector3(_x, R + _up, FruitZ), e.A, Sim.FoodKind, System.Array.IndexOf(Sim.Foods, Sim.JuiceKind)); break;
                case Ev.Style: ShakeAmount = .16f; Fx.Glitter(FruitWorld + new Vector3(0, .5f, -.8f), 40 + 30 * e.A, Art.Hex("#ffd24a")); Fx.Splash(FruitWorld, 24, 5, look.F2, look.F1); break;
                case Ev.ChunkBurst:
                    if (_chunks.TryGetValue(e.A, out var c)) { var b = Center(c); bool whole = Sim.Staged && Sim.Frenzy <= 0; Slices.Burst(b, whole ? Mathf.Max(1, e.B / 5) : e.B, Sim.FoodKind, System.Array.IndexOf(Sim.Foods, Sim.JuiceKind)); Fx.Splash(Stage.Belt.TransformPoint(Art.V(b.x, b.y, b.z)), 7, 2.6f, look.F2, look.F1); if (whole) Toss(c, e.B); else Drop(c); _chunks.Remove(e.A); }
                    break;
                case Ev.SecretFound: Fx.Glitter(FruitWorld, 36, e.A == 1 ? Art.Hex("#ff6fb5") : Art.Hex("#f8c044")); break;
                case Ev.PotTap: Stage.PotKick += 3.6f; Stage.Heat = Mathf.Min(1, Stage.Heat + .36f); Fx.Steam(PotTop, 1, Stage.PotSize); break;
                case Ev.Cooked: Stage.PotKick += Stage.Swirl > .2f ? 9 : 5; Fx.Steam(PotTop, 7, Stage.PotSize); if (Stage.Swirl > .2f) Fx.Splash(PotTop, 26, 4.4f, FoodLook.All[e.A].F2, FoodLook.All[e.A].F1); break;
                case Ev.GlassFilled:
                    if (_guests.TryGetValue(e.A, out var g)) { g.A.Kick(4); Stage.Give(); Fx.Splash(g.A.Hold.position + Vector3.up * .5f, e.B == 1 ? 6 : 3, 1.2f, FoodLook.All[g.C.Want].F2, FoodLook.All[g.C.Want].F1); }
                    break;
                case Ev.Served: Leave(e.A, true); break;
                case Ev.Missed: if (e.A > 0) Leave(e.A, false); break;
                case Ev.Lead: if (_down || Sim.Thief > 0) break; if (e.A == 1) Rival.Play("Hit_A", "Interact"); else { Rival.Play("Cheer"); _cheerT = 2; } break;
                case Ev.RivalSold: if (Random.value < .5f) Fx.Glitter(Art.V(Stage.RivalAt.x, 1.6f, Stage.RivalAt.z + .8f), 5, Art.Hex("#b08cff")); break;
                case Ev.ThiefCame: Rival.Play("Running_A"); break;
                case Ev.ThiefHit: _down = true; Rival.Play("Sit_Floor_Down", "Sit_Floor_Idle"); ShakeAmount = .25f; Fx.Glitter(Rival.Root.position + Vector3.up * 1.6f, 60, Art.Hex("#f8c044")); break;
                case Ev.ThiefGone: Rival.Play("Cheer"); _cheerT = 1.6f; break;
                case Ev.BoomerangCut: _boomT = 0; ShakeAmount = .1f; Fx.Splash(FruitWorld, 12, 4, FoodLook.All[Sim.FoodKind].F2, FoodLook.All[Sim.FoodKind].F1); break;
                case Ev.ChainCut: Fx.Glitter(FruitWorld + new Vector3(0, .5f, -.6f), 22, Art.Hex("#5fd8ff")); break;
                case Ev.VipSip: if (_guests.TryGetValue(e.A, out var vg)) { vg.A.Kick(9); if (vg.Glass) { Object.Destroy(vg.Glass.gameObject); vg.Glass = null; } LastServed = vg.A.Root.position; Fx.Glitter(vg.A.Root.position + Vector3.up * 2, 14, Art.Hex("#f8c044")); } break;
                case Ev.GiantCame: _giant = Take(_kind++ % Animal.Kinds); _gt = 0; break;
                case Ev.GiantAte: if (e.B > 0) Leave(e.B, true); if (_giant != null) { _giant.Kick(4); Fx.Glitter(_giant.Root.position + Vector3.up * 2.5f, 8, Art.Hex("#f8c044")); } break;
                case Ev.SceneOpen: _rv = Stage.RivalAt; if (!_down) Rival.Play("Interact"); _cheerT = 0; break; /* hırsız kaldığı yerde durmaz */
                case Ev.Attack: Rival.Play("Cheer"); _cheerT = 1.4f; break;
                case Ev.GuestOff: Leave(e.A, false, true); break;
                case Ev.GoalReached: Fx.Confetti(); break;
            }
        }
        private Vector3 PotTop => Stage.Pot.position + Vector3.up * 1.6f * Stage.PotSize;
        private void Leave(int id, bool happy, bool calm = false) { if (!_guests.TryGetValue(id, out var g)) return; _guests.Remove(id); LastServed = g.A.Root.position; g.Leave = 0; g.Happy = happy; if (happy) { if (!g.Glass) { g.Glass = NewGlass(g.C.Want, g.A.Hold, out g.Juice, g.C.Gold); g.Glass.localScale = Vector3.one * 1.3f; } if (g.Wait > 0) g.Glass.gameObject.SetActive(false); SetJuice(g, 1); g.A.Kick(6); } else if (g.Glass) { Object.Destroy(g.Glass.gameObject); g.Glass = null; } if (calm) { Free(g); return; } _leaving.Add(g); }
        private static void SetJuice(Guest g, float f) { if (g.Juice) g.Juice.localScale = new Vector3(1, Mathf.Max(.04f, f), 1); }
        private Vector3 Center(ChunkView c) { var p = Stage.Belt.InverseTransformPoint(c.T.TransformPoint(c.M.bounds.center)); return new Vector3(p.x, p.y, -p.z); }

        // ---------- kesme ----------
        /// <summary>Ekrandaki çizgiden kesim düzlemi: göz ile çizgiden geçen düzlem, meyvenin yerel (sağ el) uzayında.</summary>
        public void CutPlane(Vector2 a, Vector2 b, out Vec3 n, out double d)
        {
            Vec3 C(Vector3 w) { var l = Fruit.InverseTransformPoint(w); return new Vec3(l.x, l.y, -l.z); }
            var cam = Stage.Cam; Vec3 o = C(cam.transform.position), p = C(cam.ScreenToWorldPoint(new Vector3(a.x, a.y, 10))) - o, q = C(cam.ScreenToWorldPoint(new Vector3(b.x, b.y, 10))) - o; n = p.Cross(q).Normalized; d = n.Dot(o);
        }
        /// <summary>Parmak meyvenin üstünde: sallanma ve zıplama durur, çizgi kaymaz.</summary>
        public bool Hold; public void Nick(Vector2 at) { var c = Stage.Cam.ScreenToWorldPoint(new Vector3(at.x, at.y, 10)); var o = Stage.Cam.transform.position; var w = o + (c - o).normalized * ((FruitWorld - o).magnitude - R); Fx.Glitter(w, 5, Color.white); }
        /// <summary>Çizginin gerçekten geçtiği parçalar: çizgi, parçanın ekrandaki enini en az cover oranında aşmalı. help: çocukta az farkla kaçan çizgi en yakın parçaya kaydırılır.</summary>
        public List<int> Crossed(Vector2 a, Vector2 b, float cover, float help, out Vector2 shift)
        {
            var o = new List<int>(); shift = Vector2.zero; float len = Mathf.Max(1, (b - a).magnitude); Vector2 u = (b - a) * (1 / len), w = new Vector2(-u.y, u.x); float near = help; var cam = Stage.Cam;
            foreach (var c in Sim.Chunks)
            {
                if (c.DieIn > 0 || !_chunks.ContainsKey(c.Id)) continue; var off = Art.V(c.Offset); /* açılma salınımı sayılmaz: seçilen parça, kesilen düzlemle aynı yerde */ var V = c.Body.V; int n = V.Count; if (_sx.Length < n) { _sx = new float[n * 2]; _sy = new float[n * 2]; } float lo = 1e9f, hi = -1e9f, ymin = 1e9f, ymax = -1e9f, cx = 0;
                for (int i = 0; i < n; i++) { var s = cam.WorldToScreenPoint(Fruit.TransformPoint(Art.V(V[i].P) + off)); float x = (s.x - a.x) * u.x + (s.y - a.y) * u.y, y = (s.x - a.x) * w.x + (s.y - a.y) * w.y; _sx[i] = x; _sy[i] = y; cx += x / n; if (y < ymin) ymin = y; if (y > ymax) ymax = y; }
                for (int i = 0; i < n; i++) { int j = i % 3 == 2 ? i - 2 : i + 1; if (_sy[i] < 0 == _sy[j] < 0) continue; float x = _sx[i] + (_sx[j] - _sx[i]) * _sy[i] / (_sy[i] - _sy[j]); if (x < lo) lo = x; if (x > hi) hi = x; }
                if (hi > lo) { if (Mathf.Min(hi, len) - Mathf.Max(lo, 0) >= (hi - lo) * cover) o.Add(c.Id); continue; }
                float gap = ymin > 0 ? ymin : ymax; if (cx > 0 && cx < len && Mathf.Abs(gap) < near) { near = Mathf.Abs(gap); shift = w * (gap + Mathf.Sign(gap) * (ymax - ymin) * .3f); }
            }
            if (o.Count > 0 || shift.sqrMagnitude < .01f) { shift = Vector2.zero; return o; } return Crossed(a + shift, b + shift, cover, 0, out _);
        }
        private float[] _sx = new float[512], _sy = new float[512];
        public Vector2 ChunkOnScreen(Chunk c) { var s = Stage.Cam.WorldToScreenPoint(Fruit.TransformPoint(Art.V(c.Center) + Art.V(c.Offset))); return new Vector2(s.x, s.y); }
        /// <summary>Kesik kabul edildikten sonra bıçaklar iner, su sıçrar.</summary>
        private sealed class Tossed { public ChunkView C; public Vector3 A, Mid, Axis; public Quaternion Q; public float T, Life; public int N, Food; } private readonly List<Tossed> _toss = new List<Tossed>();
        /// <summary>Kesilen parça kestiğin biçimiyle kazana uçar; ancak kazanda dağılır.</summary>
        private void Toss(ChunkView c, int n)
        {
            float z = FoodLook.All[Sim.FoodKind].Z; var m = c.M.bounds.center; var w = Stage.Root.InverseTransformPoint(c.T.TransformPoint(m)); var q = c.T.rotation; c.T.SetParent(Stage.Root, false);
            var x = new Tossed { C = c, A = w, Mid = new Vector3(m.x, m.y, m.z * z), Q = q, N = n, Food = Sim.FoodKind, Life = .5f + Mathf.Min(.2f, n * .006f), Axis = new Vector3(Random.Range(-1f, 1f), Random.Range(-.4f, .4f), Random.Range(-1f, 1f)) }; _toss.Add(x); TossAt(x);
        }
        private void TossAt(Tossed x)
        {
            float t = Mathf.Min(1, x.T), s = 1 - .45f * t * t; var p = Vector3.Lerp(x.A, Stage.Root.InverseTransformPoint(PotWorld), t); p.y += Mathf.Sin(t * Mathf.PI) * 1.3f; var r = Quaternion.AngleAxis(t * 150, x.Axis) * x.Q;
            x.C.T.localScale = new Vector3(s, s, s * FoodLook.All[x.Food].Z); x.C.T.localRotation = r; x.C.T.localPosition = p - r * (x.Mid * s);
        }
        private void TickToss(float dt)
        {
            for (int i = _toss.Count - 1; i >= 0; i--) { var x = _toss[i]; x.T += dt / x.Life; if (x.T < 1) { TossAt(x); continue; } var k = FoodLook.All[x.Food]; Fx.Splash(PotWorld, 6 + x.N / 2, 3.2f, k.F2, k.F1); Stage.PotKick += .25f + x.N * .02f; Drop(x.C); _toss.RemoveAt(i); }
        }
        private float _open = 9;
        /// <summary>Kesik çizgisi boyunca su fışkırır.</summary>
        public void Juice(Vector2 a, Vector2 b) { var look = FoodLook.All[Sim.FoodKind]; var o = Stage.Cam.transform.position; for (int i = 0; i < 7; i++) { var q = a + (b - a) * ((i + .5f) / 7); var w = o + (Stage.Cam.ScreenToWorldPoint(new Vector3(q.x, q.y, 10)) - o).normalized * ((FruitWorld - o).magnitude - R); Fx.Splash(w, 5, 2.6f, look.F2, look.F1); } }
        public void Strike(Vec3 n, double d, int blades, Vector2? mid = null, float size = 1)
        {
            _open = 0; if (mid != null) for (int i = 0; i < 8; i++) { _kt[i] = 9; _knives[i].gameObject.SetActive(false); }
            var N = Art.V(n); var eye = Fruit.InverseTransformPoint(Stage.Cam.transform.position); var e = (eye - N * Vector3.Dot(N, eye)).normalized; var rot = Quaternion.LookRotation(N, e);
            var side = Vector3.zero; if (mid != null) { var o = Stage.Cam.transform.position; var ray = (Stage.Cam.ScreenToWorldPoint(new Vector3(mid.Value.x, mid.Value.y, 10)) - o).normalized; var l = Fruit.InverseTransformPoint(o + ray * ((FruitWorld - o).magnitude - R)); var al = Vector3.Cross(e, N); side = al * Vector3.Dot(l, al); } /* bıçak çizginin ortasına iner */
            for (int q = 0; q < Mathf.Min(blades, 8); q++) { int i = _ki++ % 8; _kt[i] = 0; _kp[i] = N * (float)(d + (q - (blades - 1) / 2.0) * Config.BladeGap) + side; _ks[i] = size; _ke[i] = e; _knives[i].localRotation = rot; _knives[i].gameObject.SetActive(true); }
            if (Cards.CupKnife) { Fx.Splash(FruitWorld + new Vector3(0, .3f, -.4f), 20, 5.5f, Art.Hex("#ffe27a"), Art.Hex("#b58bff")); Fx.Glitter(FruitWorld, 46, Art.Hex("#ffd23f")); ShakeAmount = .18f; } else if (Cards.Skin) { Fx.Splash(FruitWorld + new Vector3(0, .3f, -.4f), 26, 5.5f, Art.Hex("#ff7a2a"), Art.Hex("#ffd24a")); Fx.Glitter(FruitWorld, 30, Art.Hex("#ff5a2a")); ShakeAmount = .2f; } else if (Cards.Tier(_blade) > 0) Fx.Glitter(FruitWorld + new Vector3(0, .4f, -.6f), 12, Cards.BladeColor(_blade)); _stop = .05f; ShakeAmount = Mathf.Max(ShakeAmount, Sim.Staged ? .025f : .1f); var look = FoodLook.All[Sim.FoodKind]; var along = Vector3.Cross(e, N); Fx.Slash(Fruit.TransformPoint(N * (float)d + e * .7f), Fruit.TransformVector(along).normalized, Fruit.TransformVector(N).normalized, look.F2, look.F1);
        }

        /// <summary>Kesilen gövdeyi çizilecek ağa çevirir.</summary>
        public static Mesh ToMesh(Body b)
        {
            int n = b.V.Count; var m = new Mesh { name = "parca", indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; var v = new Vector3[n]; var nn = new Vector3[n]; var t = new int[n];
            for (int i = 0; i < n; i++) { v[i] = Art.V(b.V[i].P); nn[i] = Art.V(b.V[i].N); }
            for (int i = 0; i < n; i += 3) { bool f = Vector3.Dot(Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]), nn[i] + nn[i + 1] + nn[i + 2]) >= 0; t[i] = i; t[i + 1] = f ? i + 1 : i + 2; t[i + 2] = f ? i + 2 : i + 1; }
            m.vertices = v; m.normals = nn; m.triangles = t; m.RecalculateBounds(); return m;
        }
        private Transform _boom, _mag; private float _boomT = 9;
        /// <summary>Bumerang meyvenin üstünden dönerek geçer; mıknatıs kazanın yanında durur.</summary>
        private void TickBlade(float dt)
        {
            if (Sim.Blade == Blade.Magnet && !_mag) { var g = new MeshMaker().Ring(Art.Hex("#e4473c"), .7f, 0, 0, 0, .42f, .15f, Art.Rot(0, 0, Mathf.PI), .5f, 18); foreach (int s in new[] { -1, 1 }) g.Rod(Art.Hex("#e4473c"), .7f, s * .42f, .2f, 0, .15f, .15f, .4f, null, 12).Rod(Art.Hex("#eef4ff"), .9f, s * .42f, .5f, 0, .155f, .155f, .24f, null, 12); _mag = Art.Model("miknatis", Stage.Root, g); }
            if (_mag) { On(_mag, Sim.Blade == Blade.Magnet); _mag.localPosition = Art.V(Stage.PotAt.x + 1.62f, 1.75f + Mathf.Sin(Time * 3) * .1f, Stage.PotAt.z - .5f); _mag.localRotation = Art.Q(-.5f, 0, .5f + Mathf.Sin(Time * 5) * .1f); }
            if (Sim.Blade != Blade.Boomerang && !_boom) return; if (!_boom) { var g = new MeshMaker(); foreach (int s in new[] { -1, 1 }) g.Box(Art.Hex("#f8c044"), .5f, s * .42f, 0, .1f, 1.05f, .12f, .34f, .06f, Art.Rot(0, s * -.5f, 0)).Box(Art.Hex("#e4473c"), .5f, s * .72f, .01f, .27f, .16f, .14f, .36f, .05f, Art.Rot(0, s * -.5f, 0)); _boom = Art.Model("bumerang", Stage.Root, g); }
            _boomT += dt / .5f; bool on = _boomT < 1; On(_boom, on); if (on) { float a = (_boomT * 2 - 1) * 2.6f; _boom.position = FruitWorld + new Vector3(Mathf.Sin(a) * 2.4f, .9f + Mathf.Cos(a) * .4f, -Mathf.Cos(a) * .9f); _boom.localRotation = Art.Q(.5f, Time * 24, 0); }
        }

        // ---------- kare ----------
        public void Tick(float dt, float raw)
        {
            Time += dt; float real = dt; ShakeAmount = Mathf.Max(0, ShakeAmount - raw * .8f); Stage.Shake(ShakeAmount * .5f, Time); if (Sim == null) { Stage.Tick(dt, Time); return; }
            TickFruit(dt); TickStone(dt); TickGuests(dt); TickGlasses(dt); TickGiant(dt); TickRival(dt); var s = Sim; Slices.Tick(dt, j => j >= 0 && s.Pot[Mathf.Clamp(j, 0, 2)] >= s.PotCap - 1);
            if (s.CrateCount != _crate) { if (s.CrateCount < _crate) Slices.FromCrate(Mathf.Min(6, _crate - s.CrateCount), s.Foods[Mathf.Max(0, s.CookSlot)], Mathf.Max(0, s.CookSlot)); _crate = s.CrateCount; Stage.ShowCrate(_crate); }
            _cheer -= dt; Stage.Foam = s.Stirring || s.Foam > 0 ? (float)s.CookProgress : 0; Stage.FoamReady = s.Foam > 0;
            Stage.Heat = Mathf.Max(s.CookSlot >= 0 && s.CookBatch > 0 ? .28f : 0, Stage.Heat - real * .7f); int j2 = s.CookSlot; if (j2 < 0) { j2 = 0; for (int i = 1; i < s.Foods.Length; i++) if (s.Pot[i] > s.Pot[j2]) j2 = i; } Stage.JuiceFood = s.Pot[j2] > .5 ? s.Foods[j2] : -1; Stage.JuiceLevel = Mathf.Lerp(Stage.JuiceLevel, Mathf.Min(1, (float)(s.Pot[j2] / (s.Staged ? 320 : Config.PotCapacity))), Mathf.Min(1, dt * 6));
            int left = s.Over ? 0 : Mathf.Max(s.Queue.Count, Mathf.Min(_mob.Length, s.Demand - s.Result.Served - s.Result.Missed - s.Customers.Count)); for (int i = 0; i < _mob.Length; i++) { bool on = i < left; if (_mob[i].gameObject.activeSelf != on) _mob[i].gameObject.SetActive(on); if (on) { var p = _mob[i].localPosition; p.y = Mathf.Abs(Mathf.Sin(Time * (_cheer > 0 ? 11 : 3) + i * 1.3f)) * (_cheer > 0 ? .5f : .07f); _mob[i].localPosition = p; } }
            TickHelpers(dt); TickMonkey(dt); TickIce(dt); TickBlade(dt); Fx.Tick(dt); Stage.Tick(dt, Time);
        }
        // ---------- yumurtadan çıkan dostlar kazanın yanında durur, sırası gelen zıplayıp yardım eder ----------
        private readonly Animal[] _pet = new Animal[Progress.PetCount]; private readonly float[] _petHop = new float[Progress.PetCount]; private static readonly Vector3[] PetAt = { new Vector3(-1.95f, 0, 1.75f), new Vector3(-2.75f, 0, 1.35f), new Vector3(-2f, 0, .75f) };
        private Progress _pr; private readonly float[] _leap = new float[Progress.PetCount]; private readonly Vector3[] _home = new Vector3[Progress.PetCount];
        private void Helpers(int mask, Progress p) { _pr = p; int n = 0; for (int i = Progress.PetCount - 1; i >= 0; i--) { bool on = (mask & 1 << i) != 0 && n < PetAt.Length; if (on && _pet[i] == null) { _pet[i] = new Animal(0, Stage.Root, i); _pet[i].Root.localScale = Vector3.one * .72f; } if (_pet[i] == null) continue; _pet[i].Root.gameObject.SetActive(on); _petHop[i] = 0; _leap[i] = 9; if (on) { _pet[i].Dress(p.PetStage(i), p.Wears[i]); var q = PetAt[n++]; _home[i] = q; _pet[i].Root.localPosition = Art.V(q.x, 0, q.z); _pet[i].Root.localRotation = Art.Q(0, .25f, 0); } } }
        /// <summary>Dostun işini yaptığı yer: her güç kendi durağına iner.</summary>
        private Vector3 LeapTo(int i) { switch (i) { case 0: case 6: case 7: return Stage.Root.TransformPoint(Art.V(-.3f, .25f, 6.3f)); case 4: return Stage.Pot.position + new Vector3(0, 1.75f * Stage.PotSize, 0); case 5: return Rival.Root.position + new Vector3(.2f, 2.1f, 0); default: return FruitWorld + new Vector3(-.15f, -.75f, -1.9f); } }
        /// <summary>Dost gücü: takla atarak sahneye dalar, büyür, işini yapar ve yerine döner. Ekrandaki yerini döndürür (yoksa null).</summary>
        public Vector2? PetHelp(int i) { if (_pet[i] == null || !_pet[i].Root.gameObject.activeSelf) return null; _leap[i] = 0; _pet[i].Kick(9); var w = LeapTo(i) + Vector3.up * 3.4f; Fx.Glitter(_pet[i].Root.position + Vector3.up, 24, Art.Hex("#ffd24a")); var s = Stage.Cam.WorldToScreenPoint(w); return new Vector2(s.x, s.y); }
        private const float LeapGo = .38f, LeapStay = .85f, LeapBack = 1.25f;
        private void TickHelpers(float dt)
        {
            for (int i = 0; i < _pet.Length; i++)
            {
                var a = _pet[i]; if (a == null || !a.Root.gameObject.activeSelf) continue; float g = .92f * Animal.Grown(_pr.PetStage(i)), was = _leap[i], t = _leap[i] = Mathf.Min(9, was + dt); var home = Art.V(_home[i].x, 0, _home[i].z); a.Wide = t < LeapBack; a.Joy = t < LeapBack || _cheer > 0 ? 1 : 0;
                if (t >= LeapBack) { home.y = Mathf.Abs(Mathf.Sin(Time * 3 + i)) * .05f; a.Root.localPosition = home; a.Root.localRotation = Art.Q(0, .25f, 0); a.Root.localScale = Vector3.one * g; a.Tick(dt, Time, false); continue; }
                var to = LeapTo(i); if (t < LeapGo) { float u = t / LeapGo; a.Root.position = to + Vector3.up * 7 * (1 - u * u); /* hep kadrajda: gökten düşer */ a.Root.localRotation = Art.Q(0, (1 - u) * 7, 0); a.Root.localScale = Vector3.one * g * Mathf.Lerp(1, 1.75f, u); }
                else if (t < LeapStay) { if (was < LeapGo) Land(i, to); float u = (t - LeapGo) / (LeapStay - LeapGo); a.Root.position = to + Vector3.up * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2)) * .35f; a.Root.localRotation = Art.Q(0, Mathf.Sin(u * 12) * .3f, 0); a.Root.localScale = Vector3.one * g * 1.75f; }
                else { float u = (t - LeapStay) / (LeapBack - LeapStay); a.Root.position = to + Vector3.up * 8 * u * u; a.Root.localRotation = Art.Q(0, u * 7, 0); a.Root.localScale = Vector3.one * g * Mathf.Lerp(1.75f, 1, u); } a.Tick(dt, Time, false);
            }
        }
        private void Land(int i, Vector3 at)
        {
            var c = Art.Hex(Animal.PetMain[i]); _pet[i].Kick(-10); ShakeAmount = .3f; Fx.Splash(at, 34, 5, c, Art.Hex("#ffd24a")); Fx.Glitter(at + Vector3.up * .8f, _pr.PetStage(i) == 3 ? 110 : 60, Art.Hex("#ffd24a"));
            if (i == 0) Fx.Glitter(Stage.GlassSlot(1, 1), 50, Art.Hex("#ffd24a")); if (i == 3) Fx.Steam(at, 14, 1.2f); if (i == 4) { Stage.PotKick += 9; Fx.Splash(PotTop, 30, 5, Art.Hex("#ffe27a"), Art.Hex("#ffc93c")); } if (i == 5) { Rival.Play("Hit_A", "Interact"); _cheerT = 0; } if (i == 7) Fx.Splash(at + Vector3.up * 2, 40, 5, Art.Hex("#ffc93c"), Art.Hex("#ffe27a")); if (i == 6) _cheer = 1.6f;
        }

        // ---------- maymun ve buz ----------
        private Animal _monkey; private Transform _loot2; private int _loot2Kind = -1; private double _mky; private float _mkOut = 9; private Vector3 _mkAt; private Transform _ice; private Material _iceM; private float _iceK;
        public Vector2 MonkeyPx { get { if (_monkey == null) return new Vector2(Screen.width / 2f, Screen.height / 2f); var p = Stage.Cam.WorldToScreenPoint(_mkAt + Vector3.up * .9f); return new Vector2(Mathf.Clamp(p.x, Screen.width * .2f, Screen.width * .8f), p.y); } }
        public bool MonkeyAt(Vector2 s, float unit) { if (Sim.Monkey <= .12 || _monkey == null) return false; var p = Stage.Cam.WorldToScreenPoint(_mkAt + Vector3.up * .9f); return Mathf.Abs(s.x - p.x) < 50 * unit && Mathf.Abs(s.y - p.y) < 62 * unit; }
        public void IceChip() { _iceK = 1; ShakeAmount = Mathf.Max(ShakeAmount, .07f); Fx.Splash(FruitWorld + new Vector3(0, .4f, -.7f), 7, 3.4f, Color.white, Art.Hex("#bfe9ff")); }
        private void TickMonkey(float dt)
        {
            var s = Sim; double m = s.Monkey; bool on = m > 0; if (on && _monkey == null) { _monkey = new Animal(Animal.Monkey, Stage.Root); } if (_monkey == null) return; if (!on && _mky > 0 && _mky < 1.95) _mkOut = 0; _mky = m; _mkOut += dt; bool fly = _mkOut < .7f; On(_monkey.Root, on || fly); if (_loot2) On(_loot2, on && s.MonkeyHolds); if (!on && !fly) return;
            var f = Stage.Belt.TransformPoint(Art.V(0, 0, FruitZ)); Vector3 a = f + new Vector3(2.7f, .2f, -1.1f), b = f + new Vector3(.3f, .5f, -1.8f); /* meyvenin önüne, tam boy */
            if (on) { float u = (float)m; bool run = u >= 1; float q = run ? u - 1 : 1 - (1 - u) * (1 - u) * .999f; _mkAt = run ? Vector3.Lerp(b, a + new Vector3(1.5f, 0, 0), q * q) : Vector3.Lerp(a, b, q); _mkAt.y += Mathf.Abs(Mathf.Sin(Time * (run ? 15 : 8))) * (run ? .35f : .16f); _monkey.Root.position = _mkAt; _monkey.Root.localRotation = Art.Q(0, run ? 1.5f : -.75f, Mathf.Sin(Time * 8) * .08f); _monkey.Joy = run ? 1 : 0; _monkey.Tick(dt, Time, !run && u > .75f); }
            else { float u = _mkOut / .7f; _monkey.Root.position = _mkAt + new Vector3(u * 4.2f, Mathf.Sin(u * Mathf.PI) * 2.2f, 0); _monkey.Root.localRotation = Art.Q(0, 0, -u * 11); _monkey.Sad = 1; _monkey.Tick(dt, Time, false); if (u > .95f) _monkey.Sad = 0; } _monkey.Root.localScale = Vector3.one * 1.05f;
        }
        private void MonkeyLoot(int food) { if (_loot2Kind != food) { if (_loot2) Object.Destroy(_loot2.gameObject); _loot2Kind = food; _loot2 = Art.Node("ganimet", _monkey.Root, 0, 2.15f, 0); _loot2.localScale = Vector3.one * .62f; Art.Put(_loot2, ToMesh(Slicer.Fruit()), FoodLook.All[food].Material); } On(_loot2, true); }
        private void TickIce(float dt)
        {
            bool on = Sim.Twist == Twist.Ice && Sim.FoodOn; if (on && !_ice) { _iceM = Art.NewGlow(null, new Color(.72f, .92f, 1, .5f)); _ice = Art.Node("buz", Fruit); var m = new MeshMaker().Box(Color.white, 1, 0, 0, 0, 2.5f, 2.35f, 2.4f, .34f); Art.Put(Art.Node("kup", _ice), m.Build("buz"), _iceM, false); var e = new MeshMaker(); for (int i = 0; i < 9; i++) { float a = i * 2.4f; e.Box(Color.white, 1, Mathf.Cos(a) * .85f, 1.16f, Mathf.Sin(a) * .8f, .34f, .1f, .28f, .04f, Art.Rot(0, a, 0)); } foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) e.Rod(Color.white, 1, s * (.5f + .3f * i), -1.2f - .1f * (i % 2), 1.1f, .09f, 0, .4f, null, 7); e.Box(Color.white, 1, -.6f, .55f, 1.21f, .16f, .7f, .03f, .015f, Art.Rot(0, 0, -.5f)).Box(Color.white, 1, -.25f, .7f, 1.21f, .08f, .42f, .03f, .015f, Art.Rot(0, 0, -.5f)); Art.Put(Art.Node("kir", _ice), e.Build("kir"), Art.Lit, false); }
            if (!_ice) return; On(_ice, on); if (!on) return; _iceK = Mathf.Max(0, _iceK - dt * 7); float q = (float)Sim.Ice; _iceM.color = new Color(.72f, .92f, 1, .22f + .34f * q); float z = .84f + .16f * q + _iceK * .03f; _ice.localScale = new Vector3(z, z, z / FoodLook.All[Sim.FoodKind].Z); _ice.localRotation = Art.Q(-.35f, .3f, Mathf.Sin(Time * 60) * .035f * _iceK);
        }

        private void TickFruit(float dt)
        {
            var s = Sim; TickToss(dt); Fruit.gameObject.SetActive(s.FoodOn); _gone.Clear(); foreach (var k in _chunks.Keys) { bool live = false; foreach (var c in s.Chunks) if (c.Id == k) { live = true; break; } if (!live) _gone.Add(k); } foreach (int k in _gone) { Drop(_chunks[k]); _chunks.Remove(k); }
            if (!s.FoodOn) return; var look = FoodLook.All[s.FoodKind];
            foreach (var c in s.Chunks)
            {
                if (_chunks.ContainsKey(c.Id)) continue; var m = ToMesh(c.Body); var o = Art.Node("parca", Fruit); Art.Put(o, m, look.Material); _chunks[c.Id] = new ChunkView { T = o, M = m };
            }
            _sv += (-260 * _sq - 13 * _sv) * dt; _sq += _sv * dt; float q = Mathf.Clamp(_sq, -.3f, .3f), k2 = s.Landed ? 1 / (1 + s.Cuts * .5f) : 0, tt = Time - _t0; if (!Hold) _x = Mathf.Lerp(_x, look.Move == "sway" ? Mathf.Sin(tt * 2.4f) * .75f * k2 : 0, Mathf.Min(1, dt * 8)); if (!Hold) _up = look.Move == "hop" ? Mathf.Abs(Mathf.Sin(tt * 3.4f)) * .7f * k2 : look.Move == "float" ? (.35f + Mathf.Sin(tt * 2) * .25f) * k2 : 0;
            float drop = 0; if (!s.Landed) { float u = 1 - (float)s.DropIn / .63f; drop = u < 0 ? 6 : 6 * (1 - u * u); } if (Hold) { } else if (look.Move == "roll" && s.Cuts == 0 && s.Landed && s.Twist == Twist.None) _roll += dt * 2.2f; else if (s.Landed) _roll = Mathf.Lerp(_roll, s.Cuts > 0 ? 0 : Mathf.Sin(Time * 1.6f) * .05f, Mathf.Min(1, dt * 6));
            Fruit.localPosition = Art.V(_x, (R + .02f) * (1 + q) + drop + _up, FruitZ); Fruit.localScale = new Vector3(1 - q * .6f, 1 + q, (1 - q * .4f) * look.Z); Fruit.localRotation = Art.Q(0, 0, _roll);
            _stop -= dt; _open += dt; float fan = s.Cuts > 0 && s.Staged ? 7 + 13 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_open / .5f)) : 0; var eye = Fruit.InverseTransformPoint(Stage.Cam.transform.position).normalized; /* kesik çiçek gibi açılır, içi görünür, sonra yerine oturur */
            foreach (var c in s.Chunks) { var w = _chunks[c.Id]; w.Age += dt; var off = Art.V(c.Offset); var mid = Art.V(c.Center); var side = mid - eye * Vector3.Dot(mid, eye); float far = side.magnitude; var turn = fan > 0 && far > .02f ? Quaternion.AngleAxis(fan * Mathf.Min(1.3f, .3f + far), Vector3.Cross(eye, side * (1 / far))) : Quaternion.identity; w.T.localRotation = turn; off += mid - turn * mid + (far > .02f ? side * (1 / far) * (fan * .006f) : Vector3.zero); off.y += Mathf.Sin(Mathf.Min(1, w.Age / .28f) * Mathf.PI) * (s.Cuts > 0 ? .16f : 0); w.T.localPosition = off; bool show = s.Twist != Twist.Bomb && s.Twist != Twist.Pinata && s.Shell == 0; if (w.T.gameObject.activeSelf != show) w.T.gameObject.SetActive(show); }
            On(_armor, s.Twist == Twist.Armor && s.Shell > 1); On(_armor2, s.Twist == Twist.Armor && s.Shell == 1); On(_bomb, s.Twist == Twist.Bomb); On(_pin, s.Twist == Twist.Pinata); if (s.Twist != Twist.None) { float iz = 1 / look.Z, bg = 1.24f, pl = s.Twist == Twist.Bomb ? 1 + .07f * Mathf.Abs(Mathf.Sin(tt * 7)) : 1; _armor.localScale = _armor2.localScale = new Vector3(bg, bg, bg * iz); _armor.localRotation = _armor2.localRotation = _bomb.localRotation = Art.Q(-.55f, 0, s.Twist == Twist.Bomb ? Mathf.Sin(tt * 9) * .06f : 0); _bomb.localScale = _pin.localScale = new Vector3(pl, pl, pl * iz) * bg; _spark.localScale = Vector3.one * (1 + .4f * Mathf.Sin(tt * 31)); _pin.localRotation = Art.Q(-.5f, Mathf.Sin(tt * 3) * .35f, Mathf.Sin(tt * 5) * .12f); }
            bool sec = s.SecretPos != null; _seed.gameObject.SetActive(sec && !s.SecretIsItem); _item.gameObject.SetActive(sec && s.SecretIsItem); if (sec) { var g = s.SecretIsItem ? _item : _seed; g.localPosition = Art.V(s.SecretPos.Value); g.localRotation = Art.Q(-.9f, Time * 2, 0); }
            for (int i = 0; i < 8; i++) { if (_kt[i] >= 1) continue; _kt[i] += dt / (Sim.Staged ? .2f : .28f); float a = Mathf.Min(1, _kt[i] / .3f), o2 = Mathf.Clamp01((_kt[i] - .75f) / .25f), h = Mathf.Lerp(2.3f, -.35f, 1 - (1 - a) * (1 - a)) + o2 * 2.2f; _knives[i].localPosition = _kp[i] + _ke[i] * (1.25f + h); _knives[i].localScale = Vector3.one * (1 - o2 * .6f) * _ks[i]; if (_kt[i] >= 1) _knives[i].gameObject.SetActive(false); }
        }

        private static void On(Transform t, bool v) { if (t.gameObject.activeSelf != v) t.gameObject.SetActive(v); }
        private void TickStone(float dt)
        {
            bool on = Sim.StoneOn; if (_stone.gameObject.activeSelf != on) _stone.gameObject.SetActive(on); if (!on) return; _stV += (-260 * _stSq - 12 * _stV) * dt; _stSq += _stV * dt; float q = Mathf.Clamp(_stSq, -.3f, .3f), u = Mathf.Clamp01((float)(Sim.StoneIn / Config.StoneDrop));
            _stone.localPosition = Art.V(0, .8f + 6 * (1 - (1 - u) * (1 - u)) * (u > 0 ? 1 : 0), FruitZ); _stone.localScale = new Vector3(1 - q * .5f, 1 + q, 1 - q * .5f) * 1.12f; _stone.localRotation = Art.Q(-.75f, Mathf.Sin(Time * 2.2f) * .08f, Mathf.Sin(Time * 9) * .02f);
        }

        private void TickGuests(float dt)
        {
            for (int i = _fly.Count - 1; i >= 0; i--) { var f = _fly[i]; f.Age += dt / .17f; float t = Mathf.Min(1, f.Age); var to = f.G.A.Hold.position; var p = Vector3.Lerp(f.From, to, t); p.y += Mathf.Sin(t * Mathf.PI) * 1.1f; f.T.position = p; f.T.localRotation = Art.Q(0, 0, t * 6.28f); f.T.localScale = Vector3.one * 1.3f; if (t >= 1) { Object.Destroy(f.T.gameObject); _fly.RemoveAt(i); } }
            var s = Sim; foreach (var c in s.Customers)
            {
                if (!_guests.TryGetValue(c.Id, out var g)) { _guests[c.Id] = g = new Guest { C = c, A = Take(_kind++ % Animal.Kinds) }; g.A.Root.localRotation = Art.Q(0, .35f, 0); if (c.Crown) { g.A.Root.localScale = Vector3.one * 1.22f; g.Crown = Art.Node("tac", g.A.Body, 0, 1.7f, 0); g.Crown.localScale = Vector3.one * 1.2f; Art.Put(g.Crown, _crownM, Art.Lit, false); } }
                float w = Mathf.Clamp01((float)c.WalkIn / .47f), x = Mathf.Lerp(Stage.SpotX[c.Spot], -6.2f, w); g.A.Root.localPosition = Art.V(x, .18f + (w > 0 ? Mathf.Abs(Mathf.Sin(Time * 14)) * .22f : 0), 4.55f); g.A.Sad = Mathf.Lerp(g.A.Sad, c.Patience < Config.Patience * .4 ? 1 : 0, Mathf.Min(1, dt * 8));
                if (c.Fill > 0 && !g.Glass) { g.Glass = NewGlass(c.Want, g.A.Hold, out g.Juice, c.Gold); g.Glass.localScale = Vector3.one * 1.3f; } if (g.Glass) SetJuice(g, (float)c.Fill); g.A.Tick(dt, Time, g.Glass);
            }
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var g = _leaving[i]; if (g.Wait > 0) { g.A.Joy = 1; g.A.Tick(dt, Time, false); if ((g.Wait -= dt) > 0) continue; if (g.Glass) g.Glass.gameObject.SetActive(true); g.A.Kick(8); Fx.Splash(g.A.Hold.position + Vector3.up * .5f, 9, 1.8f, FoodLook.All[g.C.Want].F2, FoodLook.All[g.C.Want].F1); } g.Leave += dt; var p = g.A.Root.localPosition; g.A.Joy = g.Happy ? 1 : 0; g.A.Sad = g.Happy ? 0 : 1; if (g.Leave < .35f && g.Happy) p.y = .18f + Mathf.Sin(g.Leave / .35f * Mathf.PI) * .7f; else { if (g.Happy) { p.x += dt * 7; p.z -= dt * 3.4f; } else if (p.x > -2.9f) p.x -= dt * 6.5f; else p.z += dt * 6; // küsen, rakibe gider
                     p.y = .18f + Mathf.Abs(Mathf.Sin(Time * (g.Happy ? 13 : 8))) * (g.Happy ? .3f : .1f); } g.A.Root.localPosition = p; g.A.Tick(dt, Time, g.Glass && g.Leave < .35f); if (g.Leave > 1.6f) { Free(g); _leaving.RemoveAt(i); }
            }
        }

        private void TickGlasses(float dt)
        {
            var s = Sim; _goneG.Clear(); foreach (var g in _glasses.Keys) if (!s.Glasses.Contains(g)) _goneG.Add(g); foreach (var g in _goneG) { Object.Destroy(_glasses[g].T.gameObject); _glasses.Remove(g); }
            var n = new int[3]; foreach (var g in s.Glasses)
            {
                if (!_glasses.TryGetValue(g, out var v)) _glasses[g] = v = new GlassView { T = NewGlass(s.Foods[g.Food], Stage.Root, out _, g.Gold), From = PotTop, Arc = Stage.Swirl > .2f ? 3.2f : 1.4f, Fly0 = Mathf.Max(.1f, (float)g.FlyIn) };
                var to = Stage.GlassSlot(g.Food, n[g.Food]++); float t = Mathf.Clamp01(1 - (float)g.FlyIn / v.Fly0); if (t < 1) { var p = Vector3.Lerp(v.From, to, t); p.y += Mathf.Sin(t * Mathf.PI) * v.Arc; v.T.position = p; } else v.T.position = Vector3.Lerp(v.T.position, to, Mathf.Min(1, dt * 12));
            }
        }

        /// <summary>Gün bitti: kaybeden yere oturur, kazanan sevinir.</summary>
        public void Finish(bool won) { _down = won; _cheerT = won ? 0 : 99; if (won) Rival.Play("Sit_Floor_Down", "Sit_Floor_Idle"); else Rival.Play("Cheer"); if (won) foreach (var g in _guests.Values) g.A.Kick(8); _cheer = won ? 3 : 0; }
        public Vector3 RivalHead => Rival.Root.position + Vector3.up * 2.6f;
        public bool ThiefAt(Vector2 s, float unit) { if (Sim.Thief <= 0) return false; var p = Stage.Cam.WorldToScreenPoint(Rival.Root.position + Vector3.up * 1.1f); return Mathf.Abs(s.x - p.x) < 52 * unit && Mathf.Abs(s.y - p.y) < 78 * unit; }
        private void TickRival(float dt)
        {
            var s = Sim; Vector3 h = Stage.RivalAt, a = new Vector3(-2.75f, 0, 3.15f), b = new Vector3(1.35f, 0, 3.3f), was = _rv; float yaw = .45f; bool walk = false; if (s.Thief > 0) { float u = (float)(s.Thief <= 1 ? s.Thief : 2 - s.Thief); _rv = u < .55f ? Vector3.Lerp(h, a, u / .55f) : Vector3.Lerp(a, b, (u - .55f) / .45f); walk = true; }
            else if (_down) { if (s.RivalStun <= 0 && !s.Over) { _down = false; Rival.Play("Running_A"); } } else if ((_rv - h).magnitude > .1f) { var to = _rv.x > -2.6f ? new Vector3(-2.75f, 0, 3.15f) : h; var dv = to - _rv; float ln = dv.magnitude; _rv += ln > dt * 5 ? dv * (dt * 5 / ln) : dv; walk = true; if ((_rv - h).magnitude <= .1f && _cheerT <= 0) Rival.Play("Interact"); }
            if (walk && (_rv - was).sqrMagnitude > 1e-7f) yaw = Mathf.Atan2(_rv.x - was.x, _rv.z - was.z); Rival.Root.localPosition = Art.V(_rv.x, 0, _rv.z); Rival.Root.localRotation = Quaternion.Slerp(Rival.Root.localRotation, Art.Q(0, yaw, 0), Mathf.Min(1, dt * 12)); if (_cheerT > 0 && (_cheerT -= dt) <= 0 && !walk) Rival.Play("Interact"); bool mad = s.Surging && s.Thief <= 0 && !s.Over; Rival.Root.localScale = Vector3.one * (.92f * (mad ? 1.22f + .06f * Mathf.Sin(Time * 16) : 1)); if (mad && (_puff -= dt) <= 0) { _puff = .12f; Fx.Steam(Rival.Root.position + Vector3.up * 2.4f, 2, .5f); Fx.Glitter(Rival.Root.position + Vector3.up * 1.4f, 3, Art.Hex("#b08cff")); } Rival.Tick(mad ? dt * 2.4f : dt); _loot.gameObject.SetActive(s.Thief > 0 && s.ThiefHolds); for (int i = 0; i < 9; i++) _rcup[i].gameObject.SetActive(i < s.Rival % 10); // tezgâhındaki bardaklar
        }

        private void TickGiant(float dt)
        {
            if (_giant == null) return; _gt += dt; float a = Mathf.Min(1, _gt / .4f), o = Mathf.Clamp01((_gt - 6) / .8f); if (a >= 1 && _gt - dt < .4f) { ShakeAmount = .3f; _giant.Kick(-8); }
            _giant.Root.localScale = Vector3.one * (2.15f * a); _giant.Root.localPosition = Art.V(2.1f + o * o * 5, .1f + Mathf.Sin(a * Mathf.PI) * 3 + Mathf.Abs(Mathf.Sin(o * 9)) * .8f, -.6f); _giant.Root.localRotation = Art.Q(0, -.4f, 0); _giant.Joy = 1; _giant.Tick(dt, Time, false); if (o >= 1) { Back(_giant); _giant = null; }
        }

        /// <summary>Dokunulan müşteri (ekran noktası). Kutu, parmak payı bırakır.</summary>
        public Customer GuestAt(Vector2 s, float unit)
        {
            Customer best = null; float bd = 1; foreach (var g in _guests.Values) { var p = Stage.Cam.WorldToScreenPoint(g.A.Root.position + Vector3.up * 1.1f); float dy = s.y - p.y, d = Mathf.Max(Mathf.Abs(s.x - p.x) / (46 * unit), Mathf.Abs(dy) / ((dy > 0 ? 96 : 62) * unit)); if (d < bd) { bd = d; best = g.C; } } return best;
        }
        public Vector2 GuestOnScreen(Customer c) { var p = Stage.Cam.WorldToScreenPoint(GuestWorld(c) + Vector3.up * .9f); return new Vector2(p.x, p.y); }
        /// <summary>Kazanın ağzı: ekran merkezi ve yarıçapı.</summary>
        public Vector3 PotOnScreen() { var c = PotTop; Vector3 a = Stage.Cam.WorldToScreenPoint(c), b = Stage.Cam.WorldToScreenPoint(c + Vector3.right * Stage.PotSize); return new Vector3(a.x, a.y, Mathf.Max(20, Mathf.Abs(b.x - a.x))); }
        /// <summary>Bu çizginin altı servis alanıdır: savurma tezgâhtan ya da boş tahtadan da başlayabilir.</summary>
        public float ServeLine => Stage.Cam.WorldToScreenPoint(Stage.GlassSlot(1, 1) + Vector3.up * .3f).y;
        public bool PotAt(Vector2 s)
        {
            var c = PotWorld; Vector3 a = Stage.Cam.WorldToScreenPoint(c), b = Stage.Cam.WorldToScreenPoint(c + Vector3.right * 1.4f * Stage.PotSize); float r = Mathf.Max(1, Mathf.Abs(b.x - a.x)), dx = (s.x - a.x) / r, dy = (s.y - a.y) / (r * 1.05f); return dx * dx + dy * dy < 1;
        }
        /// <summary>Meyvenin ekrandaki merkezi ve yarıçapı (piksel).</summary>
        public Vector3 FruitOnScreen() { var c = FruitWorld; Vector3 a = Stage.Cam.WorldToScreenPoint(c), b = Stage.Cam.WorldToScreenPoint(c + Vector3.right * R); return new Vector3(a.x, a.y, Mathf.Max(Screen.width * .1f, Mathf.Abs(b.x - a.x))); }
    }
}
