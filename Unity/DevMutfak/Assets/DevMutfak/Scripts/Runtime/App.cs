using System;
using System.Collections.Generic;
using System.IO;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DevMutfak.Game
{
    /// <summary>Oyunun kendisi: açılış, kayıt, döngü ve dokunma. Sahne boştur; her şey buradan kurulur.</summary>
    public sealed partial class App : MonoBehaviour
    {
        private Progress _p; private DaySim _sim; private Stage _stage; private Kitchen _k; private Island _isl; private int _phase; private float _growT; private Hud _h; private Sfx _s; private bool _paused, _night; private float _nightT, _comboT, _msgT = -9, _idle, _wantT, _flow, _flowT, _stirSnd; private string _want; private int _flowAt = -1, _flowSaid; private bool _offer; private readonly Dictionary<string, int> _did = new Dictionary<string, int>(); private int _combo, _w, _hgt; private DayResult _res;
        public DaySim Sim => _sim; public Progress Progress => _p; public Hud Hud => _h; public Kitchen Kitchen => _k; public static App I { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() { if (I) return; var g = new GameObject("DevMutfak"); DontDestroyOnLoad(g); g.AddComponent<App>(); }

        private void Awake()
        {
            I = this; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; QualitySettings.antiAliasing = 4; QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 40; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 1; QualitySettings.pixelLightCount = 1; Screen.sleepTimeout = SleepTimeout.NeverSleep; Input.multiTouchEnabled = true; L.Use(L.Phone());
            _p = Load(); _stage = new Stage(); _k = new Kitchen(_stage); _isl = new Island(_stage); _ar = new Arena(_stage, _k); _h = new Hud(transform); _s = new Sfx(gameObject);
            _h.OnFeast = () => { if (_night || _paused || _offer) return; if (!_sim.UseFeast()) PointGuests(); else Haptics.Tap(2); }; _h.OnToggle = Toggle; _h.OnRate = RatePage; _h.OnPrivacy = PrivacyPage; Toggles(); _h.OnRage = () => Use(Tool.Rage); _h.OnBell = () => Use(Tool.Bell); _h.OnPick = f => { if (_night || _paused || _offer) return; if (_sim.CallFood(f)) { Learn("pick"); if (_mixT > 0) { _mixT = 0; for (int i = 1; i < 4; i++) if (_p.Taught.Add("mh" + i)) break; } _s.Pop(); Haptics.Tap(1); } }; _h.OnPause = () => { if (_night && !Playing || _offer) return; Toggles(); _paused = !_paused; _h.ShowPause(_paused); };
            _h.OnBuy = s => { int bt = Cards.Tier(_p.Level(Station.Knife)); if (!_p.Buy(s)) return; Track.Ev("upgrade", ("what", s.ToString()), ("to", _p.Level(s)), ("level", _p.TopDay)); if (Cards.Tier(_p.Level(Station.Knife)) > bt) _p.NewBlade = true; _s.Chord(2, 5); Save(); _stage.SetLevels(_p.Level(Station.Cook), _p.Level(Station.Serve)); _growT = Mathf.Max(_growT, 1.4f); ShowEvening(); _h.Upgraded(s, _p.Level(s)); }; _h.OnUp = () => { _s.Note(3); Haptics.Tap(0); ShowEvening(); }; _h.OnShelf = () => { _s.Pop(); _h.Shelf(_p.ItemsShown, _p.StoryShown, _h.StoryCard); }; _h.OnGo = Next; _h.OnRetry = () => StartDay(_res.Day);
            KnifeLook(); _h.OnKnife = () => { _p.NextKnife(); KnifeLook(); Save(); _s.Hone(1); OpenShop(); }; Cards.Dress = _p.Dress; _h.OnDress = () => { Wear((_p.Dress + 1) % 4); OpenShop(); }; _h.OnDeal = Deal; _h.OnBoth = () => Reward(AdPlace.Both, L.T("İki gücü birden al", "Take both powers"), () => { var (a, b) = Config.PerksOf(_sim.Day, _p.FailsOn(_sim.Day)); _sim.Perk2 = b; Picked(a); if (!_sim.Staged) _h.PerkIcon(Cards.Of(a).icon, Cards.Of(b).icon); }); _h.OnShop = OpenShop;
            if (_p.Age == null) { LiveStart(); _h.AskAge(a => { _p.SetAge(a); Save(); AgeKnown(); Track.Ev("age_set"); Begin(); }); StartDay(_p.NextDay ?? _p.TopDay); } else { LiveStart(); Begin(); }
        }

        /// <summary>Açılış: sırada özel gün varsa onunla başlar.</summary>
        public void Begin() { if (NeedUpdate(Begin)) return; DayTick(); if (BackGift(Begin)) return; if (ShowWeek(Begin)) return; if (_route != null && GoRoute()) return; if (_p.EggReady(Today)) { StartHatch(Begin); return; } if (_p.DailyReady(Today)) { StartSpecial(_p.DailyGame, false, true); return; } if (CupWaits()) return; if (_p.SpecialDue) StartSpecial(_p.Specials, false); else StartDay(_p.NextDay ?? _p.TopDay); }

        // ---------- reklam ve mağaza ----------
        private static int _dayShift; /* test: ertesi gün */ public static void TestNextDay() => _dayShift++; private static string Today => DateTime.Now.AddDays(_dayShift).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); private bool _doubled, _sawTonight, _offered; private int _nights; private bool CanUpgrade { get { for (int i = 0; i < 3; i++) if (_p.Lock((Station)i) == LockState.Open && _p.CanAfford((Station)i)) return true; return false; } } private int _toolAdDay; private int _coinAds;
        /// <summary>Akşamın tek reklam düğmesi: önce 2 kat, sonra az kaldıysa eksik jeton.</summary>
        private string DealText() { if (!_res.Won && _sawTonight) return null; /* kaybedince üst üste reklam yok */ if (!AdOk) return null; if (!_doubled && _res.Total > 0) return L.T("2 kat kazanç: +", "Double it: +") + Hud.Num(_res.Total); int m = _coinAds < 1 ? _p.CoinGap() : 0; return m > 0 ? L.T("Eksik jetonu al: +", "Get missing coins: +") + Hud.Num(m) : null; }
        private void Deal()
        {
            if (_res == null) return; if (!_doubled) { int n = _res.Total; Reward(AdPlace.Double, L.T("2 kat kazanç", "Double earnings"), () => { _doubled = true; _p.Coins += n; _s.Chord(2, 4, 5, 7); ShowEvening(); }); return; }
            int m = _p.CoinGap(); if (m > 0 && _coinAds < 1) Reward(AdPlace.Coins, L.T("Eksik jeton", "Missing coins"), () => { _coinAds++; _p.Coins += m; _s.Chord(3, 5); ShowEvening(); });
        }
        /// <summary>13 altında önce ebeveyn kapısı. Test sürümünde ücret alınmaz; mağaza bağlanınca satın alma burada başlar.</summary>
        private void Wear(int d) { _p.Dress = Cards.Dress = d; Cards.Foe = -1; if (_night) { _isl.Dress(); _isl.HeroCheer(); } Save(); }
        private void Next() { if (NeedUpdate(Next)) return; if (ShowWeek(Next)) return; if (_p.EggReady(Today)) { StartHatch(Next); return; } if (_p.DailyReady(Today)) { StartSpecial(_p.DailyGame, false, true); return; } int d = _p.NextDay ?? _res.Day; void Go() { if (_res.Won && _p.SpecialDue) StartSpecial(_p.Specials, false); else StartDay(d); } if (_p.BetweenDue(_res, _sawTonight)) Between(Go); else Go(); }

        // ---------- kayıt: A/B iki dosya, sağlam olanın üstüne yazılmaz ----------
        private static string PathOf(string slot) => Path.Combine(Application.persistentDataPath, "save" + slot + ".txt");
        private static string Read(string slot) { try { var f = PathOf(slot); return File.Exists(f) ? File.ReadAllText(f) : ""; } catch (Exception e) { Debug.LogWarning("[DM] kayıt okunamadı: " + e.Message); return ""; } }
        private static Progress Load() => SaveCodec.Choose(Read("A"), Read("B"));
        private void Save() { try { _p.Seq++; _p.SeenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); File.WriteAllText(PathOf(SaveCodec.NextSlot(_p)), SaveCodec.Encode(_p)); } catch (Exception e) { Debug.LogWarning("[DM] kayıt yazılamadı: " + e.Message); } }
        private void OnApplicationPause(bool pause) { if (_p == null) return; if (!pause) { if (_p.Age != null) DayTick(); PushBack(); return; } Save(); Remind(); if (_busy) return; if (Playing && _spIn <= 0 || !_night && !_offer && _sim != null && _sim.DayTime > 1) /* açılıştaki sahte duraklama sayılmaz */ { _paused = true; _h.ShowPause(true); } }

        public void StartDay(int abs)
        {
            _afterPop = null; _h.EggTag(null, null); _isl.Nest(false); _nest = false; _petQ.Clear(); _foundLater = 0; _sawTonight = false; _ar.Close(); _h.CloseSpecial(); _sp = null; _cupMatch = false; _isl.Close(); _stage.Look(false); _phase = 0; _h.HidePanel(); _h.Hand(null); _night = _paused = _offer = _choose = false; _flow = 0; _flowAt = -1; _flowSaid = 0; _idle = 0; _h.ShowPause(false); _res = null; _touch.Clear(); if (_p.SceneFrom == 0) _p.SceneFrom = _p.TopDay == 1 ? 1 : _p.NextDay ?? 1; _sim = new DaySim(_p, abs, (ulong)DateTime.UtcNow.Ticks); Track.Ev("level_start", ("level", abs), ("tries", _p.FailsOn(abs))); _k.Begin(_sim, _p); var (d, f) = Config.Locate(abs);
            var (t, sub, ic) = Mission(_sim.Mission, abs); bool stg = _sim.Staged; if (stg) t = Headline(_sim.Plan); _h.Quiet = stg; Cards.Foe = (int)_sim.Foe; _h.Foe("face_" + Cards.Model[(int)_sim.Foe]); _h.PerkIcon(null); _h.BladeTint = Trail; if (abs < Config.PerkDay) { if (!stg) _h.Intro(L.T("Bölüm ", "Level ") + d, t, sub, ic); } else { _offer = _choose = true; var (a, b) = Config.PerksOf(abs, _p.FailsOn(abs)); _h.Choose(L.T("Bölüm ", "Level ") + abs, t, _sim.Foe, a, b, Picked, stg ? Hud.SceneNames(_sim.Plan) : null); _h.League(_p.Table(Today), Hud.LeagueName(_p.Tier)); if (_p.BestCup >= 0) _h.MyCup(_p.BestCup); if (_p.Specials > 0) _h.Blades(_p, PickBlade); if (abs > 3 && abs % 2 == 0 && AdOk && (_p.Owns("noads") || _p.AdRested)) { _h.BothButton(); _p.AdShown[(int)AdPlace.Both]++; } } Save();
        }
        private bool _choose; public bool Choosing => _choose;
        public void Picked(Perk k) { if (!_choose) return; _sim.Perk = k; _choose = _offer = false; _h.HidePanel(); _h.PerkIcon(_sim.Staged ? null : Cards.Of(k).icon); _s.Chord(2, 4, 7); Haptics.Tap(2); var (t, sub, ic) = Mission(_sim.Mission, _sim.Day); if (!_sim.Staged && _sim.Day <= Config.CookDay + 2) _h.Intro(L.T("Bölüm ", "Level ") + Config.Locate(_sim.Day).day, t, sub, ic == "face_rival" ? "face_" + Cards.Model[(int)_sim.Foe] : ic); }
        /// <summary>Günün başlığı: farklı sahnesi varsa o.</summary>
        private static string Headline(Scene[] p) { foreach (var s in p) if (s.Var != Variant.Plain && (s.Kind != SceneKind.Final || p.Length < 4 || p[0].Kind == SceneKind.Cut && p[1].Var == Variant.Plain && p[2].Var == Variant.Plain)) return Hud.SceneName(s) + "!"; return L.T("Yarış!", "Race!"); }
        private static (string, string, string) Mission(Mission m, int abs)
        {
            if (abs == 1) return (L.T("Rakibi geç!", "Beat the rival!"), L.T("Meyveyi parmağınla kes", "Swipe to slice fruit"), "face_rival"); if (abs == Config.ServeDay) return (L.T("Savur!", "Swoosh!"), L.T("Müşterilerin üstünden kaydır", "Swipe across the guests"), "serve"); if (abs == Config.CookDay) return (L.T("Karıştır!", "Stir!"), L.T("Parmağını kazanda döndür", "Spin your finger in the pot"), "cook");
            switch (m)
            {
                case Core.Mission.Thief: return (L.T("Hırsız var!", "Thief!"), L.T("Bardağını çalarken yakala, vur!", "Tap him before he steals!"), "face_rival"); case Core.Mission.Sprint: return (L.T("Hız yarışı!", "Speed race!"), L.T("Çizgiye ilk varan kazanır", "First to the line wins"), "rage");
                case Core.Mission.Vip: return (L.T("Taçlı misafir!", "Royal guest!"), L.T("Taçlı müşteri 3 bardak içer", "Crowned guest drinks 3 cups"), "star"); case Core.Mission.Golden: return (L.T("Pinyata günü!", "Pinata day!"), L.T("Vurdukça jeton yağar", "Hit them for coins"), "coin");
                case Core.Mission.Boss: return (L.T("Büyük düello!", "Big duel!"), L.T("Hepsi bir arada. Kazan, yeni adaya geç!", "Everything at once. Win a new island!"), "face_rival"); default: return (L.T("Yarış!", "Race!"), L.T("Rakipten çok bardak sat", "Sell more than the rival"), "face_rival");
            }
        }
        private static string Lines(bool up) { int i = UnityEngine.Random.Range(0, 3); return up ? i == 0 ? L.T("Hah! Öndeyim!", "Ha! I'm ahead!") : i == 1 ? L.T("Yavaşsın!", "Too slow!") : L.T("Hepsi bana!", "All mine!") : i == 0 ? L.T("Olamaz!", "No way!") : i == 1 ? L.T("Dur bakalım!", "Hold on!") : L.T("Eyvah!", "Oh no!"); }

        // ---------- özel gün: kendi sahnesi, tek hareket, kaybetmek yok ----------
        private Arena _ar; private SpecialSim _sp; private bool _again; private float _spIn, _spEnd; private int _spDid, _spN; private Vector2 _from, _last; private bool _downNow, _fin; private Vector2 _fa, _fb; private int _finger = -9;
        public SpecialSim Special => _sp; public Arena Arena => _ar; private bool Playing => _sp != null && !_sp.Over; private string HandKey => "sp-" + (int)_sp.Kind;
        private void PickBlade(Blade b) { _p.Blade = b; _sim.Blade = b; Save(); _h.Blades(_p, PickBlade); _s.Hone(1); Haptics.Tap(1); }
        private bool _daily; public bool Daily => _daily && _sp != null;
        public void StartSpecial(int n, bool again, bool daily = false)
        {
            _daily = daily; if (daily) Track.Ev("daily_start", ("n", _p.DailyN)); _isl.Nest(false);
            _h.EggTag(null, null); _isl.Close(); _stage.SetLevels(_p.Level(Station.Cook), _p.Level(Station.Serve)); _again = again; _night = true; _phase = 0; _paused = _offer = false; _spN = n; _sp = new SpecialSim(n, _p.Band, (ulong)DateTime.UtcNow.Ticks); int foe = SpecialSim.TierOf(n) % 4; _ar.Open(_sp, foe); _h.OpenSpecial(_sp, "face_" + _ar.Foe); _h.Intro(daily ? L.T("Günün oyunu", "Game of the day") : L.T("Özel bölüm", "Special level"), Hud.SpecialName(_sp.Kind), Hud.SpecialText(_sp.Kind), _sp.Kind == Core.Special.Boss ? "face_" + _ar.Foe : Hud.SpecialIcon(_sp.Kind)); _spIn = 2.1f; _spEnd = 0; _spDid = 0; _downNow = false; _finger = -9; _s.Chord(0, 2, 4, 7); Haptics.Tap(2); Save();
        }
        private void SpecialFrame(float dt)
        {
            if (_spIn > 0) _spIn -= dt; else if (!_sp.Over) { SpecialTouch(); _sp.Step(dt); }
            SpecialEvents(); _ar.Tick(dt); if (!_sp.Over) SpecialHand(); else if (_spEnd > 0 && (_spEnd -= dt) <= 0) FinishSpecial(); _h.TickSpecial(dt, _sp);
        }
        private void FinishSpecial()
        {
            if (_daily) { int z = _p.DailyPrize; int dc = _p.FinishDaily(_sp, Today); Save(); _s.Coin(); _s.Chord(0, 2, 4, 5, 7); Track.Ev("daily_end", ("game", _sp.Kind.ToString()), ("medal", _sp.Medal), ("n", _p.DailyN)); bool more = _p.DailyAgain(Today) && AdOk; if (more) _p.AdShown[(int)AdPlace.Daily]++; int g = _spN; _h.SpecialResult(_sp, dc, null, more, () => { MaybeAskPush(); Begin(); }, () => Reward(AdPlace.Daily, L.T("Günün oyunu bir kez daha", "Today's game once more"), () => { _p.DailyAdDay = Today; _h.HidePanel(); StartSpecial(g, true); }), z); return; }
            int c = _p.FinishSpecial(_sp, _again, out var blade); if (blade != null) _s.Chord(0, 2, 4, 5, 7); Track.Ev("special_end", ("game", _sp.Kind.ToString()), ("medal", _sp.Medal), ("again", _again ? 1 : 0)); if (blade != null) Track.Ev("blade_new", ("blade", blade.ToString())); bool can = !_again && _p.SpecialAgain(Today) && AdOk; if (can) _p.AdShown[(int)AdPlace.Special]++; Save(); _s.Coin();
            _h.SpecialResult(_sp, c, blade, can, () => StartDay(_p.NextDay ?? _p.TopDay), () => Reward(AdPlace.Special, L.T("Özel bölümü bir daha oyna", "Play the special level again"), () => { _p.SpecialAdDay = Today; _h.HidePanel(); StartSpecial(_spN, true); }));
        }
        private void SpecialHand()
        {
            var u = _h.Unit; bool learned = _spDid >= 3 || _p.Taught.Contains(HandKey) && _spDid > 0; var c = _ar.Center; float r = _ar.RadiusPx;
            if (_sp.Kind == Core.Special.Giant && !_sp.Core && _spIn <= 0) _h.GuideAt(c, (float)_sp.WeakAngle, r * 1.15f); else _h.GuideAt(c, 0, 0); if (learned || _downNow || _spIn > (_sp.Short ? 0 : 1.2f)) { if (_h.HandShown) _h.Hand(null); return; }
            switch (_sp.Kind)
            {
                case Core.Special.Giant: { var d = new Vector2(Mathf.Cos((float)_sp.WeakAngle), Mathf.Sin((float)_sp.WeakAngle)) * r * 1.2f; _h.Hand(new[] { c - d, c + d }); break; }
                case Core.Special.FewCuts: { float hx = Mathf.Min(r * 1.3f, Screen.width * .37f); _h.Hand(new[] { c + new Vector2(-hx, r * .5f), c + new Vector2(hx, -r * .3f) }); } break;
                case Core.Special.Throw: { Catcher b = null; foreach (var x in _sp.Catchers) if (!x.Rival && (b == null || x.Id < b.Id)) b = x; if (b != null) _h.Hand(new[] { _ar.HandPx, _ar.CatcherPx(b, 0) }); break; }
                case Core.Special.Dance: { float near = 9; foreach (var b in _sp.Beats) if (!b.Done) near = Mathf.Min(near, Mathf.Abs((float)(b.At - _sp.Clock))); var p = c + new Vector2(0, -20 * u); if (near < .16f) _h.Hand(new[] { p, p }); else _h.Hand(new[] { p + new Vector2(26 * u, -30 * u), p + new Vector2(26 * u, -30 * u) }); break; }
                default: { Shot b = null; foreach (var x in _sp.Shots) if (!x.Bomb && !x.Back && x.T > .3) { b = x; break; } if (b == null) _h.Hand(null); else { var p = _ar.ShotPx(b); _h.Hand(new[] { p + new Vector2(-70 * u, -30 * u), p + new Vector2(70 * u, 30 * u) }); } break; }
            }
        }
        private void SpecialTouch()
        {
            if (Input.touchCount > 0) { for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began) SpDown(t.fingerId, t.position); else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) SpMove(t.fingerId, t.position); else { SpMove(t.fingerId, t.position); SpUp(t.fingerId, t.position); } } return; }
            if (Input.GetMouseButtonDown(0)) SpDown(-1, Input.mousePosition); else if (Input.GetMouseButton(0)) SpMove(-1, Input.mousePosition); if (Input.GetMouseButtonUp(0)) SpUp(-1, Input.mousePosition);
        }
        private void SpDown(int id, Vector2 at) { var es = EventSystem.current; if (es && (id < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id))) return; if (_sp.Kind == Core.Special.Dance) { _downNow = true; _sp.Tap(); _finger = id; return; } if (_downNow && id != _finger) return; _finger = id; _downNow = true; _fin = false; _from = _last = at; if (_sp.Kind == Core.Special.Boss) Slice(at, at); }
        private void SpMove(int id, Vector2 at)
        {
            if (!_downNow || id != _finger) return; float u = _h.Unit; var d = at - _last; if (d.magnitude < 3 * u) return; var c = _ar.Center;
            if (_sp.Kind != Core.Special.Dance && _sp.Kind != Core.Special.Throw) _h.Trail(_last, at);
            switch (_sp.Kind)
            {
                case Core.Special.Giant: { var a = _last - _from; if (a.magnitude > 8 * u && Vector2.Dot(a, d) < 0) _from = _last; var v = at - _from; if (v.magnitude > 74 * u && ((at + _from) * .5f - c).magnitude < _ar.RadiusPx * 1.5f) { float an = Mathf.Atan2(v.y, v.x); var mid = (at + _from) * .5f; var ax = v * (1 / v.magnitude); bool on = Mathf.Abs((c.x - mid.x) * ax.y - (c.y - mid.y) * ax.x) < _ar.RadiusPx * .6f; _ar.HitPx = mid; if (_sp.Swipe(an, on)) _h.Slash(mid, an, v.magnitude * 1.25f, 1, 0, false); _from = at; } break; }
                case Core.Special.FewCuts: { int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / (5 * u))); for (int i = 0; i <= n; i++) { var p = _last + d * (i / (float)n); if ((p - c).magnitude > _ar.RadiusPx * 1.08f) continue; if (!_fin) { _fin = true; _fa = p; } _fb = p; } break; } /* kesik, dilime girilen ve çıkılan noktadan geçer */
                case Core.Special.Throw: _ar.Aim(Target(at)); break; case Core.Special.Boss: Slice(_last, at); break;
            }
            _last = at;
        }
        private void SpUp(int id, Vector2 at)
        {
            if (!_downNow || id != _finger) return; _downNow = false; _finger = -9; if (_sp.Kind == Core.Special.Throw) { _ar.Aim(null); var (x, z) = Target(at); if (_sp.Throw(x, z)) { _spDid++; _s.Whoosh(); Haptics.Tap(1); } }
            if (_sp.Kind == Core.Special.FewCuts) { Vector2 fa = _from, fb = at; if (_fin && (_fb - _fa).magnitude > 40 * _h.Unit) { fa = _fa; fb = _fb; } _fin = false; var v = fb - fa; if (v.magnitude > 60 * _h.Unit && _ar.SliceAt(fa, fb)) { _h.Slash((fa + fb) * .5f, Mathf.Atan2(v.y, v.x), _ar.RadiusPx * 3.2f, 1, 0, false); _spDid++; } }
        }
        /// <summary>Fırlatma yardımı: dokunulan ya da kaydırılan yöndeki misafiri, varacağı yerde hedefler.</summary>
        private (double x, double z) Target(Vector2 at)
        {
            var s = _from; float len = (at - s).magnitude; bool tap = len < 26 * _h.Unit; if ((s - _ar.HandPx).magnitude > 130 * _h.Unit && !tap) s = _ar.HandPx; var dir = at - s; Catcher best = null; float bs = 1; bool kid = _p.Band == AgeBand.Under13;
            foreach (var c in _sp.Catchers) { var p = _ar.CatcherPx(c, SpecialSim.Flight); float score; if (tap) score = (_ar.CatcherPx(c, 0) - at).magnitude / ((kid ? 85 : 62) * _h.Unit); else { var q = p - s; float an = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg)); score = an / (kid ? 17 : 11) + (p - at).magnitude / (900 * _h.Unit); } if (score < bs) { bs = score; best = c; } }
            if (best != null) return (_sp.XAt(best, SpecialSim.Flight), best.Z); return _ar.Ground(tap ? at : s + dir * (len < 160 * _h.Unit ? 1.8f : 1));
        }
        private void Slice(Vector2 a, Vector2 b)
        {
            foreach (var s in _sp.Shots.ToArray()) { if (s.Back || s.T < .22) continue; var p = _ar.ShotPx(s); var v = b - a; float l = v.sqrMagnitude, t = l < 1 ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, v) / l), r = (s.Bomb ? 30 : 40 + 26 * (float)s.T) * _h.Unit; if ((a + v * t - p).magnitude < r && _sp.Strike(s)) { _spDid++; _h.Slash(p, Mathf.Atan2(v.y, v.x), 170 * _h.Unit, 1, 0, false); } }
        }
        private void SpTag(string s, int size = 34) { var c = _ar.Center; _h.Float(new Vector2(c.x, c.y + _ar.RadiusPx * 1.1f), s, Hud.Gold, size); }
        private void SpecialEvents()
        {
            var ev = _sp.Events; if (ev.Count == 0) return; _ar.Events(); foreach (var e in ev) switch (e.Type)
            {
                case SEv.Hit: _s.Cut(0); Haptics.Tap(1); _spDid++; break; case SEv.Weak: _s.Cut(3); _s.Note(3 + e.A); Haptics.Tap(2); _spDid++; SpTag("x3", 40); break; case SEv.Layer: _s.Burst(); _s.Chord(2, 4, 5, 7); Haptics.Tap(3); SpTag(e.A >= SpecialSim.Layers ? L.T("Hazine! Vur!", "Treasure! Hit it!") : e.A + "/" + SpecialSim.Layers, 44); break; case SEv.Treasure: _s.Coin(); _s.Note(_sp.Bonus % 8); Haptics.Tap(1); break;
                case SEv.Caught: _s.Coin(); _s.Chord(3, 5, 7); Haptics.Tap(2); SpTag(_sp.Combo > 1 ? L.T($"Tam isabet x{_sp.Combo}", $"Bullseye x{_sp.Combo}") : L.T("Yakaladı!", "Caught!"), 34); break; case SEv.RivalHit: _s.Burst(); Haptics.Tap(3); SpTag(L.T("Rakibi vurdun!", "Hit the rival!"), 38); break; case SEv.Splat: _s.Thud(); break;
                case SEv.CutMade: _s.Cut(e.A); Haptics.Tap(2); SpTag(Mathf.Min(e.A, _sp.Need) + "/" + _sp.Need, 46); break; case SEv.RoundWon: _s.Chord(0, 2, 4, 7); Haptics.Tap(3); break; case SEv.RoundLost: _s.Miss(); SpTag(L.T("Herkese yetmedi!", "Not enough slices!"), 34); break; case SEv.NewRound: if (e.A > 0) _s.Whoosh(); break;
                case SEv.Beat: _s.Pot(e.A == 0 ? .1f : .55f); break; case SEv.Perfect: case SEv.Good: _s.Note(new[] { 0, 2, 4, 5, 7, 5, 4, 2 }[e.B % 8]); Haptics.Tap(e.Type == SEv.Perfect ? 2 : 1); _spDid++; if (e.Type == SEv.Perfect) SpTag(e.B > 2 ? L.T($"Mükemmel x{e.B}", $"Perfect x{e.B}") : L.T("Mükemmel!", "Perfect!"), 34); break; case SEv.Miss: _s.Dull(); break;
                case SEv.Launch: _s.Whoosh(); break; case SEv.Returned: _s.Cut(Mathf.Min(7, e.B)); Haptics.Tap(2); break; case SEv.BossHit: _s.Thud(); _s.Pop(); if (e.B > 1) SpTag(L.T("Süper vuruş!", "Super hit!"), 40); break; case SEv.Hurt: _s.Miss(); Haptics.Tap(3); break; case SEv.Boom: _s.Burst(); SpTag(L.T("Bombaya dokunma!", "Don't touch bombs!"), 32); break;
                case SEv.End: _p.Taught.Add(HandKey); _h.Hand(null); if (_sp.Short) { _s.Chord(2, 4, 7); break; } _spEnd = 2.2f; if (e.A > 0) { _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); } else _s.Dull(); break;
            }
            ev.Clear(); _sp.Read = 0;
        }

        // ---------- yumurta çatlıyor: günün ilk karşılaması ----------
        private Action _hatchThen; private int _hatchN; private float _hatchT; private bool _eggNew, _palette;
        public bool Hatching => _phase == 3; public bool Nesting => _phase == 4; public bool NightBusy => _night && _phase != 0 && (_phase == 4 || _nest || _eggNew);
        private void StartHatch(Action then)
        {
            _hatchThen = then; _hatchN = 0; _hatchT = 1; _ar.Close(); _h.CloseSpecial(); _sp = null; _night = true; _phase = 3; _paused = _offer = false; int f = _p.TopFloor; _isl.Open(_p, f, true); _isl.ShowPets(0); _isl.Solo(true); _isl.ShowEgg(_p.Egg, false); var at = _isl.EggMid; _stage.LookAt(at + new Vector3(0, 2.1f, -6.2f), at + new Vector3(0, .25f, 0), Art.Hex(f == 1 ? "#2c6f63" : f == 2 ? "#4f86ad" : "#1597b0"), Art.Hex("#ffe2b0")); _h.HatchScreen(); _s.Chord(0, 4, 7);
        }
        private readonly List<int> _petQ = new List<int>(); private float _petT;
        private void PetHelps() { int i = _petQ[0]; _petQ.RemoveAt(0); _petT = 1.25f; _k.Slow = Mathf.Max(_k.Slow, .22f); var at = _k.PetHelp(i); if (at == null) return; float w = Screen.width; _h.Float(new Vector2(Mathf.Clamp(at.Value.x, w * .3f, w * .7f), Mathf.Clamp(at.Value.y + 24 * _h.Unit, Screen.height * .2f, Screen.height * .8f)), Hud.PetName(i) + ": " + Hud.PetShort(i), Hud.Gold, 29, 1.7f); _s.Chord(4, 6); Haptics.Tap(1); }
        private void HatchFrame(float dt)
        {
            _isl.Tick(dt); _h.TickSpecial(dt, null); _hatchT -= dt; if (_hatchN >= 3) { if (_hatchN == 3 && _hatchT <= 0) { _hatchN = 4; int e = _p.Hatch(); Track.Ev("egg_hatch", ("pet", e), ("total", _p.PetTotal)); _isl.Reveal(e, 1 << e); _s.Burst(); _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); _h.HatchDone(e, _p.Pets, () => { _h.HidePanel(); _isl.Close(); _phase = 0; _night = false; _stage.Look(false); var t = _hatchThen; _hatchThen = null; t?.Invoke(); }); Save(); } return; }
            var q = _stage.Cam.WorldToScreenPoint(_isl.EggMid); var c = new Vector2(q.x, q.y); if (_hatchT < 0 && !_h.HandShown) _h.Hand(new[] { c + new Vector2(24, -30) * _h.Unit, c }); bool tap = Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0); if (!tap || _hatchT > .8f) return;
            _hatchN++; _h.Hand(null); _isl.CrackEgg(_hatchN); _s.Hone(_hatchN); _s.Pop(); Haptics.Tap(2); _hatchT = _hatchN == 3 ? .5f : .9f;
        }
        /// <summary>Günün son sahnesi: yumurta gece yuvasında parlar; yarın kimin çıkacağı merak edilir.</summary>
        private void StartNest()
        {
            _phase = 4; _h.EggTag(null, null); _isl.ShowPets(0); _isl.Solo(true); _isl.ShowEgg(_p.Egg, false); _isl.Nest(true); var at = _isl.EggMid; _stage.LookAt(at + new Vector3(0, 1.7f, -5.6f), at + new Vector3(0, .1f, 0), Art.Hex("#1a2257"), Art.Hex("#aebcff")); _s.Chord(7, 5, 4); _p.PlanDaily(); Save(); _h.NestScreen(_p.Egg, _p.Pets, _p.DailyGame, _p.DailyPrize, () => { _isl.Nest(false); _phase = 2; _growT = .8f; _stage.Look(true); _isl.Open(_p, _p.Floor, _res.Won); ShowEvening(); _s.Note(4); MaybeAskPush(); });
        }
        private bool _nest; private void EggNow() => Reward(AdPlace.Egg, L.T("Yumurtayı şimdi aç", "Open the egg now"), () => { _p.EggDay = ""; StartHatch(() => { _night = true; _phase = 2; _stage.Look(true); _isl.Open(_p, _p.Floor, _res.Won); ShowEvening(); }); });

        // ---------- akşam ----------
        private void ShowEvening()
        {
            int next = _res.Won ? _p.NextDay ?? _res.Day : _res.Day; var (t, _, _) = Mission(Config.MissionOf(next), next); if (_p.ScenesOf(next) is Scene[] sc) t = Hud.SceneNames(sc); var (nd, nf) = Config.Locate(next); if (_res.Won && _p.SpecialDue) { var k = SpecialSim.KindOf(_p.Specials); _h.Evening(_p, _res, _isl.Shown, L.T("Özel bölüm!", "Special level!"), Hud.SpecialName(k), Hud.SpecialIcon(k), DealText(), true, null); } else _h.Evening(_p, _res, _isl.Shown, nf > _p.Floor ? L.T("Yeni ada!", "New island!") : L.T("Bölüm ", "Level ") + next, t, "face_" + Cards.Model[(int)Config.FoeOf(next)], DealText(), false, null);
            _h.LeagueStrip(_p, Today, () => OpenLeague()); int past = _p.TopDay >= 3 ? _p.Overtaken(Today) : -1; if (past > 0) { _h.Toast(Hud.FaceName(past) + L.T(" seni geçti!", " passed you!")); _s.Dull(); } _h.PetsButton(_p, OpenPets); int f = _p.Floor; _isl.ShowPets(_p); _isl.ShowEgg(_eggNew ? -1 : _p.Egg, false); if (!_eggNew) _isl.Warm(_p.EggWins); if (_fresh >= 0) _h.PaletteButton(() => { _palette = !_palette; ShowEvening(); }); if (_fresh >= 0 && _palette) _h.Styles("", _p.Style(f, _fresh), _isl.Swatch(_fresh), k => { _p.SetStyle(f, _fresh, k); _isl.Paint(_fresh, k); Save(); _s.Note(3 + k); Haptics.Tap(1); ShowEvening(); });
        }
        /// <summary>Kazanma/kaybetme anı → sahil → yeni parçalar tek tek kurulur, dostlar gelir.</summary>
        private void Night(float dt)
        {
            if (_phase == 1 && _cupMatch) { if ((_nightT -= dt) <= 0) AfterCup(); return; } if (_phase == 5) { _isl.Tick(dt); return; } if (_phase == 1 && (_nightT -= dt) <= 0) { _phase = 2; _growT = .8f; _stage.Look(true); _isl.Open(_p, _p.Floor, _res.Won); _fresh = -1; _palette = false; if (_res.Won && _p.DailyDay == "") _p.DailyDay = Today; bool warm = _p.WarmEgg(_res, Today); _eggNew = _p.TryEgg(_res, Today); bool mama = _p.TryTreat(_res, Today); ShowEvening(); if (mama) { _h.Toast(L.T("Dostların için bir mama!", "A treat for your friends!")); Save(); } if (warm) { _isl.Poke(); _s.Pop(); Save(); } if (_eggNew) { Save(); Track.Ev("egg_get", ("pet", _p.Egg)); } CardGift(); }
            if (_phase == 4) { _isl.Tick(dt); if ((Input.touchCount > 0 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0)) && _isl.EggNear(Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition, _stage.Cam)) { _isl.Poke(); _s.Pop(); _s.Note(5); Haptics.Tap(1); } return; }
            if (_phase != 2) return; _h.PulseCup(); _isl.Tick(dt); if (_isl.EggShown && !_h.CardOn) { var et = _stage.Cam.WorldToScreenPoint(_isl.EggTop); _h.EggTag(new Vector2(et.x, et.y), _p.EggReady(Today) ? L.T("Hazır!", "Ready!") : L.T("Yarın çatlıyor!", "Hatches tomorrow!")); } else _h.EggTag(null, null);
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began && !EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)) { var tp = Input.GetTouch(0).position; if (_isl.EggHit(tp, _stage.Cam)) { _s.Note(5); Haptics.Tap(1); _h.EggPop(_p.Egg, _p.Band != AgeBand.Under13 && AdOk, EggNow); return; } int pt = _isl.TapPet(tp, _stage.Cam); if (pt >= 0) { var pw = _stage.Cam.WorldToScreenPoint(_isl.PetTop(pt)); _h.Float(new Vector2(pw.x, pw.y), Hud.PetName(pt) + ": " + Hud.PetPower(pt, _p.PetStage(pt)), Hud.Gold, 18, 1.8f); _s.Note(6); Haptics.Tap(1); } else if (_isl.Tap(tp, _stage.Cam)) { _s.Note(UnityEngine.Random.Range(2, 7)); Haptics.Tap(1); } }
            if ((_growT -= dt) > 0) return; int f = _p.Floor; Vector3 at; string say; if (_isl.Shown < _p.Built(f)) { _isl.GrowBuild(); _fresh = _isl.Shown - 1; _p.ShownBuilds[f] = _isl.Shown; at = _isl.LastBuilt; say = L.T(Island.Tr[_isl.Shown - 1], Island.En[_isl.Shown - 1]) + "!"; ShowEvening(); } else if (_isl.Pals < _p.FriendCount(f)) { _isl.GrowPal(); _p.ShownFriends[f] = _isl.Pals; at = _isl.LastPal; say = L.T($"{Island.FriendTr[_isl.Pals - 1]} geldi!", "New friend!"); }
            else if (_p.ItemsShown < _p.Album) { _h.ItemToast(_p.ItemsShown); _p.ItemsShown++; ShowEvening(); _growT = 2.5f; _s.Chord(2, 4, 6); Haptics.Tap(2); Save(); return; }
            else if (_p.StoryShown < Mathf.Min(4, _p.ItemsShown / 3)) { _h.StoryCard(_p.StoryShown++); ShowEvening(); _growT = .6f; _s.Chord(0, 3, 5, 7); Haptics.Tap(3); Save(); return; }
            else if (_eggNew) { _eggNew = false; _isl.ShowEgg(_p.Egg, true); _growT = 1.5f; _nest = true; _s.Whoosh(); _s.Chord(4, 5, 7); Haptics.Tap(2); return; }
            else if (_nest) { _nest = false; StartNest(); return; }
            else { if (!_offered && LeagueNews()) { _offered = true; return; } if (!_offered && _nights > 1 && !CanUpgrade) { _offered = true; if (_p.OfferFor(_res, Today) is Item of) { Track.Ev("offer_show", ("item", Progress.Key(of)), ("level", _res.Day)); _h.Offer(of, _p, i => BuyItem(i, null, "offer")); Save(); } else if (_p.AskRate(_res, Today)) { Save(); Track.Ev("rate_ask"); Rating.Ask?.Invoke(); } } return; }
            _growT = 1.3f; var w = _stage.Cam.WorldToScreenPoint(at); _h.Float(new Vector2(Mathf.Clamp(w.x, Screen.width * .36f, Screen.width * .64f), Mathf.Min(w.y + 46 * _h.Unit, Screen.height - 190 * _h.Unit)), say, Hud.Gold, 30, 2.2f); _s.Burst(); Haptics.Tap(3); Save();
        }

        // ---------- ayarlar (kayıttaki işaret kümesinde durur) ----------
        private static readonly string[] Off = { "off-sound", "off-music", "off-haptic", "" };
        private void Toggle(int i) { if (i == 3) { if (_p.PushOn == 1) { _p.PushOn = 2; Track.Ev("push_off"); Toggles(); Save(); Remind(); } else PushOn(); return; } if (!_p.Taught.Remove(Off[i])) _p.Taught.Add(Off[i]); Toggles(); Save(); Haptics.Tap(1); }
        private void Toggles() { bool On(int i) => !_p.Taught.Contains(Off[i]); _s.Mute = !On(0); _s.MuteMusic = !On(1); Haptics.Off = !On(2); _h.ShowToggles(On(0), On(1), On(2), _p.PushOn == 1, !TestBuild ? "" : $"Test · 2 kat {_p.AdSeen[0]}/{_p.AdShown[0]} · iki güç {_p.AdSeen[1]}/{_p.AdShown[1]} · +15 {_p.AdSeen[2]}/{_p.AdShown[2]} · jeton {_p.AdSeen[3]} · geçiş {_p.AdSeen[4]}"); }

        // ---------- akış serisi: kes → pişir → servis sırası katman açar; durunca söner, bir şey kaybettirmez ----------
        private void Flow(int step)
        {
            _flowT = 6; if (step == _flowAt) return; _flow = step == (_flowAt + 1) % 3 ? Mathf.Min(6, _flow + 1) : Mathf.Max(1, _flow - .5f); _flowAt = step; int lv = (int)_flow / 3; if (lv > _flowSaid && !_sim.Staged) { _s.Chord(2, 4, 5, 7); Haptics.Tap(3); var g = _k.PotOnScreen(); _h.Float(new Vector2(g.x, g.y + g.z * 2.7f), lv > 1 ? L.T("Süper akış!", "Super flow!") : L.T("Akış!", "Flow!"), Hud.Gold, 40); _k.Fx.Glitter(_k.PotWorld + Vector3.up, 40, Hud.Gold); } _flowSaid = Mathf.Max(_flowSaid, lv);
        }

        // ---------- yazısız öğretim: el, yapılacak hareketi gösterir ----------
        private void Learn(string k) { if (_p.Taught.Contains(k)) return; _did.TryGetValue(k, out int n); _did[k] = ++n; if (n >= 3) { _p.Taught.Add(k); _h.Hand(null); } }
        private void PointGuests() { foreach (var c in _sim.Customers) if (_sim.CanFill(c)) _h.Ring(_k.GuestOnScreen(c)); }
        private void Guide(float dt)
        {
            _idle = _touch.Count > 0 ? 0 : _idle + dt; var s = _sim; int ready = 0; Vector2 g0 = default, g1 = default; if (s.CanServe) foreach (var c in s.Customers) if (s.CanFill(c)) { var p = _k.GuestOnScreen(c); if (ready == 0) g0 = g1 = p; if (p.x < g0.x) g0 = p; if (p.x > g1.x) g1 = p; ready++; }
            if (_mixT > 0) { _mixT -= dt; Customer mc = null; foreach (var c in s.Customers) if (c.Mix && c.AtCounter) mc = c; if (mc != null && !s.CanFill(mc) && _h.PickPx(mc.Want) is Vector2 mp) { if ((_mixR -= dt) <= 0) { _mixR = .8f; _h.Ring(mp); } if (!_h.HandShown || _want != "mix") { _want = "mix"; _wantT = 0; } _h.Hand(new[] { mp + new Vector2(20, -20) * _h.Unit, mp }); return; } }
            if (s.Monkey > .2 && s.Monkey < 1) { var mp = _k.MonkeyPx; if (!_p.Taught.Contains("maymun")) { _want = "maymun"; _h.Hand(new[] { mp + new Vector2(-70, -50) * _h.Unit, mp + new Vector2(-26, -14) * _h.Unit }); return; } } if (s.Twist == Twist.Ice && s.Landed && !_p.Taught.Contains("buz") && _touch.Count == 0) { var ic = _k.FruitOnScreen(); var iv = new Vector2(ic.z * .85f, ic.z * .2f); var io = new Vector2(ic.x, ic.y); _want = "buz"; _h.Hand(new[] { io - iv, io + iv, io - iv, io + iv, io - iv }); return; } int miss = -1; if (!s.Staged && s.Day >= Config.PickDay && !_p.Taught.Contains("pick") && s.FoodOn && s.Landed) foreach (var c in s.Customers) if (c.AtCounter && c.Want != s.JuiceKind && c.Want != s.NextFood && !s.CanFill(c)) { miss = c.Want; break; }
            bool Can(string k) => s.Staged && (s.Swapping || !(k == "serve" ? s.ServeNow : k == "stir" ? s.CookNowOk : s.CutNow)) ? false : k == "pick" ? miss >= 0 && _h.PickPx(miss) != null : k == "stone" ? s.StoneOn && s.StoneIn <= 0 : k == "serve" ? ready > 0 : k == "stir" ? s.CanCook && s.CookBatch > (s.On == SceneKind.Cook ? 0 : 1) && !s.Stirring : s.FoodOn && s.Landed && s.Twist != Twist.Bomb; string w = null; foreach (var k in Order) if (Can(k) && !_p.Taught.Contains(k)) { w = k; break; } bool fresh = w != null; if (w == null && _idle > (s.Staged && s.On != SceneKind.Final ? 2.5f : s.Day > 4 ? 9 : 4)) foreach (var k in Order) if (Can(k)) { w = k; break; }
            if (w != _want) { _want = w; _wantT = 0; } _wantT += dt; if (w == null || _touch.Count > 0 || (fresh && _wantT < .7f) || s.Over) { if (_h.HandShown) _h.Hand(null); return; }
            if (w == "pick") { var q = _h.PickPx(miss).Value; _h.Hand(new[] { q + new Vector2(20, -20) * _h.Unit, q }); return; } float u = _h.Unit; if (w == "stir") { var c = _k.PotOnScreen(); var a = new Vector2[17]; for (int i = 0; i < 17; i++) { float q = i / 16f * Mathf.PI * 2; a[i] = new Vector2(c.x + Mathf.Cos(q) * c.z * .55f, c.y + Mathf.Sin(q) * c.z * .4f); } _h.Hand(a); }
            else if (w == "serve") _h.Hand(new[] { new Vector2(g1.x + 60 * u, g1.y), new Vector2(g0.x - 40 * u, g0.y) }); else { var c = _k.FruitOnScreen(); float an = w == "cut" && s.GuideAngle != null ? -(float)s.GuideAngle.Value : .5f; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * c.z * 1.4f; var m = new Vector2(c.x, c.y - (w == "stone" ? c.z * .35f : 0)); _h.Hand(s.Twist == Twist.Ice ? new[] { m - d, m + d, m - d, m + d } : new[] { m - d, m + d }); }
        }
        private int _fresh = -1; private float _mixT, _mixR;
        private static readonly string[] Order = { "stone", "serve", "pick", "stir", "cut" };

        /// <summary>Gücü biten 13+ oyuncu günde bir kez reklamla güç alır.</summary>
        private bool ToolAd => _p.Band != AgeBand.Under13 && !_p.Taught.Contains("toolad-" + Today) && AdOk;
        private void Use(Tool t)
        {
            if (_night || _paused || _offer) return; if (_p.Tools[(int)t] <= 0 && ToolAd) { _p.AdShown[(int)AdPlace.Tool]++; Reward(AdPlace.Tool, L.T("1 güç hakkı", "1 free power"), () => { _p.Taught.RemoveWhere(x => x.StartsWith("toolad-")); _p.Taught.Add("toolad-" + Today); _p.Tools[(int)t]++; Use(t); }); return; }
            if (_sim.UseTool(t)) { Track.Ev("tool_use", ("tool", t.ToString()), ("left", _p.Tools[(int)t])); _s.Chord(3, 5, 7); Haptics.Tap(2); Drain(); }
        }

        private void Update()
        {
            float raw = Mathf.Min(.05f, Time.unscaledDeltaTime); if (_h.AdOpen) { _h.TickAd(raw); return; } if (_pushT > 0 && _h.PopOpen) PushTick(raw); if (_busy || _h.PopOpen) { _h.TickPop(raw); return; } if (Screen.width != _w || Screen.height != _hgt) { _w = Screen.width; _hgt = Screen.height; _stage.Fit(); } PushTick(raw); if (_h.PopOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) _h.OnPause(); _s.Flow(_flow / 6, _paused || _night || _offer, raw); if (_paused) return; if (_phase == 3) { HatchFrame(raw); return; } if (_sp != null && _night && _phase == 0) { SpecialFrame(raw); return; } _h.ToolAd = ToolAd; float dt = raw; if (_k.Slow > 0) { _k.Slow -= raw; dt *= .3f; } _comboT -= dt; _potT -= dt;
            if (_choose) { _k.Tick(dt, raw); _h.Tick(raw, _sim, _p, _k); return; }
            if (_offer) { _h.Tick(raw, _sim, _p, _k); return; }
            if (!_night) { if (_sim.Mini != null) MiniFrame(raw); else { Pointers(); bool hold = false; foreach (var fg in _touch.Values) hold |= fg.Pts.Count > 0; _sim.Holding = _k.Hold = hold; _sim.Step(dt); if (_petQ.Count > 0 && (_petT -= dt) <= 0) PetHelps(); } if (_foundLater > 0 && !_sim.CutNow && !_sim.Swapping && _sim.Mini == null && (_foundT -= dt) <= 0) { _h.Found(_foundLater - 1); _foundLater = 0; } /* eşya kartı kesimi örtmesin */ if (_sim.OfferExtra) Offer(); Drain(); if (_sim.Over) End(); else if (_sim.Mini == null) Guide(raw); if ((_flowT -= dt) < 0) _flow = Mathf.Max(0, _flow - dt * .8f); } else Night(raw);
            if (_sim.Mini == null || _night) _k.Tick(dt, raw); _h.Tick(raw, _sim, _p, _k);
        }
        // ---------- sahneli gün ----------
        /// <summary>Günün içindeki kısa özel sahne; kuralı DaySim ilerletir, burada dokunma ve çizim var.</summary>
        private void MiniFrame(float dt) { _spIn = (float)_sim.SwapLeft; if (_spIn <= 0) SpecialTouch(); _sim.Step(dt); SpecialEvents(); _ar.Tick(dt); if (!_sp.Over) SpecialHand(); }
        private void OpenScene(int i)
        {
            var s = _sim.Plan[i]; if (s.Var == Variant.Night) _stage.SetMood(4); else if (i > 0 && _sim.Plan[i - 1].Var == Variant.Night) _k.Mood(); _touch.Clear(); _h.Hand(null); _want = null; _idle = 0; if (_sp != null) { _ar.Close(); _sp = null; _stage.SetLevels(_p.Level(Station.Cook), _p.Level(Station.Serve)); _stage.Look(false); _k.Mood(); _h.GuideAt(default, 0, 0); _stage.Focus(s.Kind, true); }
            _h.Quiet = s.Kind != SceneKind.Final; _h.SceneBand(s); _s.Whoosh(); _s.Chord(i, i + 2, i + 4); Haptics.Tap(2); if (s.Mini) { _sp = _sim.Mini; _ar.Open(_sp, (int)_sim.Foe); _spDid = 0; _downNow = false; _finger = -9; } else _stage.Focus(s.Kind); if (s.Kind == SceneKind.Final) { _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); _k.Fx.Confetti(); }
        }
        private void Offer()
        {
            if (!AdOk) { _sim.AnswerExtra(false); return; } _offer = true; _touch.Clear(); _h.Hand(null); _p.ExtraShown++; _p.AdShown[(int)AdPlace.Extra]++; _s.Chord(2, 5); Haptics.Tap(1);
            _h.Offer(_sim.Rival - _sim.Score + 1, (int)Config.ExtraSeconds, () => Reward(AdPlace.Extra, L.T("+15 saniye", "+15 seconds"), () => { _p.ExtraTaken++; Close(true); }), () => Close(false)); void Close(bool yes) { if (!_offer) return; _offer = false; _h.HidePanel(); _sim.AnswerExtra(yes); if (yes) _s.Chord(3, 5, 7); }
        }
        private void End() { if (_cupMatch) { EndCup(); return; } _night = true; _nights++; _p.PlayedAt(DateTime.Now.Hour); _h.Hand(null); _touch.Clear(); _res = _sim.Result; _p.Finish(_res); Track.Ev(_res.Won ? "level_win" : "level_lose", ("level", _res.Day), ("stars", _res.Stars), ("score", _res.Score), ("rival", _res.Rival), ("tries", _p.FailsOn(_res.Day)), ("coins", _res.Total), ("knife", _p.Level(Station.Knife)), ("pot", _p.Level(Station.Cook))); _doubled = _offered = false; _coinAds = 0; _p.AdShown[(int)AdPlace.Double]++; if (_p.Owns("starter") && !_p.Taught.Contains("gift-" + Today)) { _p.Taught.RemoveWhere(x => x.StartsWith("gift-")); _p.Taught.Add("gift-" + Today); for (int i = 0; i < 2; i++) _p.Tools[i]++; } Save(); _nightT = 3; _phase = 1; _k.Finish(_res.Won); _h.Result(_res, _sim.Mission == Core.Mission.Sprint, _sim.Staged); Haptics.Tap(_res.Won ? 3 : 2); if (_res.Won) { _k.Fx.Confetti(); _s.Chord(0, 2, 3, 5); } else _s.Miss(); }

        private void Drain()
        {
            for (int i = 0; i < _sim.Events.Count; i++) // olay işlenirken yenisi eklenebilir
            {
                var e = _sim.Events[i]; _k.On(e); switch (e.Type)
                {
                    case Ev.FoodLanded: _s.Thud(); break; case Ev.StoneLanded: _s.Thud(); Haptics.Tap(2); break; case Ev.Dulled: _s.Dull(); break;
                    case Ev.HoneStroke: _s.Hone(e.A); Haptics.Tap(1); Learn("stone"); break; case Ev.Honed: _k.Slow = .3f; FruitTag(L.T("Keskin!", "Sharp!"), 40); Haptics.Tap(3); break; case Ev.FrenzyStart: _s.Chord(0, 2, 3, 5, 7); break; case Ev.StoneGone: _s.Note(4); break;
                    case Ev.Cut: Flow(0); Learn("cut"); break; case Ev.Style: { _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); FruitTag((e.A == 1 ? L.T("X kesim! x", "X cut! x") : e.A == 2 ? L.T("Z kesim! x", "Z cut! x") : L.T("Yıldız kesim! x", "Star cut! x")) + (e.A == 1 ? L.T("1,5", "1.5") : e.A == 2 ? L.T("1,75", "1.75") : "2"), 34 + 5 * e.A); break; } case Ev.PerfectCut: _s.Chord(3, 5, 7); { string mul = _sim.Staged ? _sim.PerfectNow.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace(".", L.Comma) : L.T("1,5", "1.5"); FruitTag(L.T("Tam kesim! x", "Perfect! x") + mul, _sim.PerfectNow >= 2 ? 40 : 32); } Haptics.Tap(2); break; case Ev.ChunkBurst: _s.Pop(); break;
                    case Ev.SecretFound: _s.Chord(3, 5, 7); Haptics.Tap(3); if (e.A == 1) { if (_sim.Staged && _sim.CutNow) { _foundLater = e.B; _foundT = .5f; } else _h.Found(e.B - 1); } else FruitTag("+" + e.B, 40); break;
                    case Ev.PotTap: _s.Pot((float)_sim.CookProgress); Haptics.Tap(0); if (++_taps % 5 == 0) Learn("stir"); break; case Ev.FoamUp: _s.Foam(); Haptics.Tap(1); break;
                    case Ev.Cooked: if (_k.Stage.Swirl > .2f) { _s.Burst(); Haptics.Tap(2); Learn("stir"); Flow(1); } else { _s.Cooked(); if (_potT > 0) Flow(1); } break;
                    case Ev.GoldGlass: if (Calm) { _s.Chord(4, 5, 7); break; } { var g = _k.PotOnScreen(); _h.Float(new Vector2(g.x, g.y + g.z), L.T("Altın bardak! x2", "Golden cup! x2"), Hud.Gold, 30); _s.Chord(4, 5, 7); break; }
                    case Ev.GlassFilled: { double f = 0; foreach (var c in _sim.Customers) if (c.Id == e.A) f = c.Fill; _s.Pour(f <= 0 ? 1 : (float)f, e.B == 1); if (e.B == 1) { Haptics.Tap(0); Flow(2); if (++_taps % 4 == 0) Learn("serve"); } break; }
                    case Ev.FoodDropped: if (_sim.Twist == Twist.Ice) Once("buz", L.T("Donmuş! Ovala, erisin!", "Frozen! Rub it to melt!")); if (_sim.Twist == Twist.Bomb) { _h.Warn(L.T("Bomba! Dokunma!", "Bomb! Don't touch!"), 1.9f); _s.Dull(); Haptics.Tap(2); } else if (_sim.Twist == Twist.Armor) Once("armor", L.T("Zırhlı! İki kez vur!", "Armored! Hit twice!")); else if (_sim.Twist == Twist.Pinata) { Once("pin", L.T("Pinyata! Vur, vur, vur!", "Pinata! Hit, hit, hit!")); _s.Chord(2, 4, 6); } break;
                    case Ev.IceRub: _s.Hone(1 + e.A / 40); Haptics.Tap(0); _k.IceChip(); break; case Ev.IceOpen: Learn("buz"); _s.Burst(); _s.Chord(4, 6, 7); Haptics.Tap(3); FruitTag(L.T("Eridi! x1,35 su", "Melted! x1.35 juice"), 32); break; case Ev.MonkeyCame: _s.Dull(); Haptics.Tap(1); Once("maymun", L.T("Maymun! Vur kaçsın!", "Monkey! Swat it away!")); break; case Ev.MonkeyStole: _s.Miss(); Haptics.Tap(2); FruitTag(L.T("Meyveyi kaptı!", "It grabbed the fruit!"), 32); break; case Ev.MonkeyHit: Learn("maymun"); _s.Burst(); _s.Coin(); Haptics.Tap(3); { var mq = _k.MonkeyPx; _h.Float(mq, L.T("Kaçtı! +", "Gone! +") + (e.B == 1 ? 3 : 2), Hud.Gold, 36); } break;
                    case Ev.ShellHit: _s.Hone(1); Haptics.Tap(2); break; case Ev.ShellOpen: _s.Burst(); Haptics.Tap(3); FruitTag(L.T("Kırıldı!", "Cracked!"), 36); break;
                    case Ev.Boom: _s.Thud(); _s.Miss(); Haptics.Tap(3); _combo = 0; FruitTag(e.A > 0 ? L.T($"Bum! -{e.A} bardak", $"Boom! -{e.A} cups") : L.T("Bum!", "Boom!"), 44); _h.Taunt(L.T("Ha ha ha!", "Ha ha ha!")); break; case Ev.BombGone: _s.Chord(3, 5); FruitTag(L.T("Akıllıca! +", "Smart! +") + e.A, 32); break;
                    case Ev.PinataHit: _s.Pop(); _s.Coin(); Haptics.Tap(1); break; case Ev.PinataBurst: _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); FruitTag("+" + e.A + "!", 52); break;
                    case Ev.Surge: _h.Mad(_p.Tools[0] > 0 && _p.TopDay >= Config.RageDay || _p.Tools[1] > 0 && _p.TopDay >= Config.BellDay ? L.T("Rakip coştu! Güç kullan!", "He's on fire! Use a power!") : L.T("Rakip coştu! Hızlan!", "He's on fire! Hurry!")); _s.Dull(); _s.Thud(); Haptics.Tap(2); break; case Ev.Spell: _h.Taunt(L.T("Abra kadabra!", "Abracadabra!")); _h.Say(L.T("Büyü! Meyve zırhlandı", "A spell! Armored fruit")); _s.Chord(6, 3, 1); Haptics.Tap(2); break; case Ev.BombSent: _h.Taunt(L.T("Al bakalım!", "Catch this!")); _s.Whoosh(); Haptics.Tap(1); break; case Ev.MixCame: _s.Chord(2, 5); if (!_p.Taught.Contains("mh3")) _mixT = 9; Once("mix", L.T("Karışık istiyor! Meyveyi sen seç", "Wants a mix! You pick the fruit")); break; case Ev.MixDone: { _s.Chord(2, 4, 5, 7); Haptics.Tap(3); var g = _k.Stage.Cam.WorldToScreenPoint(_k.LastServed + Vector3.up * 3); _h.Float(new Vector2(g.x, g.y), L.T("Tarif tamam! +", "Recipe done! +") + e.B, Hud.Gold, 32); break; } case Ev.BoomerangCut: _s.Whoosh(); _s.Cut(4); Haptics.Tap(1); break; case Ev.ChainCut: { var g = _k.FruitOnScreen(); _h.Slash(new Vector2(g.x, g.y), UnityEngine.Random.Range(0f, 3.1f), g.z * 2.4f, 1, 0, false); _s.Hone(2); break; } case Ev.Shock: _h.Taunt(L.T("Neee?!", "Whaaat?!")); _s.Chord(2, 4, 7); break;
                    case Ev.SceneOpen: OpenScene(e.A); break; case Ev.Pet: _petQ.Add(e.A); _petT = Mathf.Max(_petT, _sim.Swapping ? 1.1f : .05f); break; case Ev.Attack: _h.Attack(L.T("Rakip atağa kalktı!", "The rival is charging!")); _s.Dull(); Haptics.Tap(1); break; case Ev.Early: { var g = _k.PotOnScreen(); _h.Float(new Vector2(Screen.width / 2f, g.y + g.z), L.T("Hızlısın! +", "Speedy! +") + e.A, Hud.Gold, 34); break; } case Ev.Juiced: if (e.A > 0) { _s.Note(2 + _sim.Cups % 6); if (_sim.Mini == null) { var g = _k.PotOnScreen(); _h.Float(new Vector2(g.x + g.z * .5f * Mathf.Sin(_sim.Cups * 2.4f), g.y + g.z * .6f), "+" + e.A, Color.white, 26); } } break; case Ev.Final: if (!_sim.Staged) _h.Say(_sim.Perk == Perk.Final ? L.T("Son 20 saniye!", "Last 20 seconds!") : L.T("Son 10 saniye!", "Last 10 seconds!"), 1.4f); _s.Chord(0, 4, 7); Haptics.Tap(2); break;
                    case Ev.Swept: _s.Whoosh(); Haptics.Tap(1); Learn("serve"); break;
                    case Ev.Chain: { var w = _k.Stage.Cam.WorldToScreenPoint(_k.LastServed + Vector3.up * 3.9f); _h.Float(new Vector2(w.x, w.y), "x" + e.A + "  +" + e.B, Hud.Gold, e.A == 3 ? 46 : 32); if (e.A == 3) { _s.Chord(0, 2, 4, 5, 7); Haptics.Tap(3); } else _s.Chord(3, 5); break; }
                    case Ev.Served: _s.Coin(); if (!_sim.Staged) { var w = _k.Stage.Cam.WorldToScreenPoint(_k.LastServed + Vector3.up * 3.1f); _h.Float(new Vector2(w.x, w.y), "+" + e.B, Hud.Gold); } break; case Ev.SeriesBonus: _s.Chord(5, 7); break;
                    case Ev.Missed: _s.Miss(); break; case Ev.Lead: _h.Taunt(Lines(e.A == 0)); if (e.A == 1) { _s.Chord(2, 4, 6); Haptics.Tap(1); } else _s.Dull(); break; case Ev.ThiefCame: _h.Taunt(L.T("Hi hi hi…", "Hee hee…")); _s.Dull(); break; case Ev.ThiefStole: _s.Miss(); break; case Ev.ThiefHit: { var g = _k.Stage.Cam.WorldToScreenPoint(_k.RivalHead); _h.Float(new Vector2(g.x, g.y), L.T("Yakaladın! +", "Gotcha! +") + e.A, Hud.Gold, 34); if (!_sim.Staged) _h.Taunt(L.T("Aaah!", "Ouch!")); _s.Burst(); Haptics.Tap(2); break; } case Ev.ThiefGone: _h.Taunt(e.A == 1 ? L.T("Benim oldu!", "Mine now!") : L.T("Hıh!", "Hmph!")); break; case Ev.VipCame: _s.Chord(0, 4, 7); break; case Ev.VipSip: _s.Coin(); if (!_sim.Staged) { var w = _k.Stage.Cam.WorldToScreenPoint(_k.LastServed + new Vector3(1.1f, 1.3f, 0)); _h.Float(new Vector2(w.x, w.y), "+" + e.B, Hud.Gold, 28); } break; case Ev.RushStart: _h.Say(L.T("Kalabalık geliyor!", "Rush hour!")); break; case Ev.FeastReady: _s.Chord(2, 5); break; case Ev.GiantCame: if (!_sim.Staged) _h.Say(L.T("Dev misafir!", "Giant guest!")); _s.Thud(); Haptics.Tap(2); break; case Ev.GiantAte: _s.Coin(); break; case Ev.GoalReached: _s.Chord(0, 3, 5); Haptics.Tap(3); break;
                }
            }
            _sim.Events.Clear();
        }
        private void Once(string k, string s) { _did.TryGetValue("say-" + k, out int n); if (n > 1) return; _did["say-" + k] = n + 1; _h.Say(s, 1.6f); }
        /// <summary>Finalde yazı kalabalığı olmaz: yalnız zincir görünür.</summary>
        private bool Calm => false;
        private void FruitTag(string s, int size) { if (Calm) return; var m = _k.FruitOnScreen(); _h.Float(new Vector2(m.x, m.y - m.z * (_sim.Staged ? 1.75f : .35f)), s, Hud.Gold, size); }
        private float _potT; private int _taps; // dokunarak oynayana el işareti sürekli çıkmasın

        // ---------- dokunma: kesme, kazan ve müşteri aynı anda, farklı parmaklarla ----------
        private enum Mode { Cut, Pot, Serve }
        private sealed class Finger { public readonly List<Vector2> Pts = new List<Vector2>(); public int Id; public Vector2 Start, Last; public Vector2? In; public bool Hit, Swept; public Mode M; public Customer First, On; }
        private readonly Dictionary<int, Finger> _touch = new Dictionary<int, Finger>();

        private void Pointers()
        {
            if (Input.touchCount > 0) { for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began) Down(t.fingerId, t.position); else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) Move(t.fingerId, t.position); else { Move(t.fingerId, t.position); Up(t.fingerId); } } return; }
            if (Input.GetMouseButtonDown(0)) Down(-1, Input.mousePosition); else if (Input.GetMouseButton(0)) Move(-1, Input.mousePosition); if (Input.GetMouseButtonUp(0)) Up(-1);
        }
        private void Down(int id, Vector2 at)
        {
            var es = EventSystem.current; bool pick = _h.OverPick(at); if (!pick && es && (id < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id))) return; var f = new Finger { Start = at, Last = at }; _touch[id] = f; _h.Hand(null); if (pick) return;
            if (_k.MonkeyAt(at, _h.Unit) && _sim.HitMonkey()) { Drain(); return; } if (_k.ThiefAt(at, _h.Unit)) { f.M = Mode.Serve; _sim.HitThief(); return; }
            if (_sim.On == SceneKind.Cut) return; if (_sim.On == SceneKind.Cook) { f.M = Mode.Pot; if (_sim.TapPot()) _potT = .6f; return; }
            if (_sim.CanCook && _sim.On != SceneKind.Serve && _sim.On != SceneKind.Final && _k.PotAt(at)) { f.M = Mode.Pot; if (_sim.TapPot()) _potT = .6f; else PotEmpty(); return; }
            if (!_sim.CanServe) return; var c = _k.GuestAt(at, _h.Unit); if (c == null && at.y > _k.ServeLine && _sim.On != SceneKind.Serve) return; f.M = Mode.Serve; _sim.BeginSweep(); f.First = f.On = c; if (c != null) TapGuest(c);
        }
        private void TapGuest(Customer c)
        {
            bool cooked = _sim.Day >= Config.CookDay && _sim.Pot[Mathf.Max(0, Array.IndexOf(_sim.Foods, c.Want))] >= Config.PerGlass, fill = _sim.CanFill(c); if (!_sim.TapCustomer(c) || fill) return;
            if (cooked) { var p = _k.PotOnScreen(); _h.Ring(new Vector2(p.x, p.y)); } else { var m = _k.FruitOnScreen(); _h.Ring(new Vector2(m.x, m.y)); }
        }
        /// <summary>Kazanda pişecek bir şey yok: bardak varsa müşteriler, yoksa meyve parlar.</summary>
        private void PotEmpty() { _k.Stage.PotKick += 2; if (_k.Time - _msgT < .8f) return; _msgT = _k.Time; if (_sim.Glasses.Count > 0) PointGuests(); else { var m = _k.FruitOnScreen(); _h.Ring(new Vector2(m.x, m.y)); } }

        private void Stir(Finger f, Vector2 to)
        {
            var c = _k.PotOnScreen(); float len = (to - f.Last).magnitude; f.Last = to; if (len < .5f || _sim.On != SceneKind.Cook && (to - new Vector2(c.x, c.y)).magnitude > c.z * 2.4f) return; float turns = Mathf.Min(len / (6.283f * c.z * .5f), Time.unscaledDeltaTime * 3); // daire de olur, sağa sola da
            if (!_sim.StirPot(turns)) { if (_sim.On != SceneKind.Cook) PotEmpty(); return; } _k.Stage.Swirl = Mathf.Min(1, _k.Stage.Swirl + turns * 1.1f); _stirSnd += turns; if (_stirSnd > .3f) { _stirSnd = 0; if (_sim.Foam <= 0) { _s.Stir((float)_sim.CookProgress); Haptics.Tap(0); } }
        }
        private void Sweep(Finger f, Vector2 to)
        {
            Vector2 d = to - f.Last; int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / (10 * _h.Unit))); for (int i = 1; i <= n; i++)
            {
                var c = _k.GuestAt(f.Last + d * (i / (float)n), _h.Unit); if (!f.Swept && f.First != null && (c != f.First || (to - f.Start).magnitude > 34 * _h.Unit)) { f.Swept = true; _sim.Sweep(f.First); } // savurma ilk dokunulanı da kapsar
                if (_sim.Thief > 0 && _k.ThiefAt(f.Last + d * (i / (float)n), _h.Unit)) _sim.HitThief(); if (c == f.On) continue; f.On = c; if (c != null) { f.Swept = true; _sim.Sweep(c); }
            }
            _h.Trail(f.Last, to); f.Last = to;
        }

        private void Move(int id, Vector2 to)
        {
            if (!_touch.TryGetValue(id, out var f)) return; if (f.M == Mode.Pot) { Stir(f, to); return; } if (f.M == Mode.Serve) { Sweep(f, to); return; }
            var m = _k.FruitOnScreen(); var c = new Vector2(m.x, m.y); float r = m.z; Vector2 from = f.Last, d = to - from; float len = d.magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / (8 * _h.Unit)));
            for (int i = 1; i <= n; i++)
            {
                var p = from + d * (i / (float)n); if (_k.MonkeyAt(p, _h.Unit) && _sim.HitMonkey()) { f.In = null; f.Last = p; Drain(); continue; } if (_sim.Twist == Twist.Ice) { if ((p - c).magnitude < r * 1.5f) { _sim.Rub(len / n / r); if (_sim.Twist != Twist.Ice) { f.In = null; Drain(); } } f.Last = p; continue; } if (Fine) { f.In = null; Draw(f, p, c, r); f.Last = p; continue; } f.Pts.Clear(); if (f.In != null) { var v = f.Last - f.In.Value; float l = v.magnitude; if (l > 10 * _h.Unit && (v.x * d.x + v.y * d.y) / (l * Mathf.Max(1, len)) < .25f) { f.In = f.Last; f.Hit = false; } } // yön dönünce yeni darbe
                if ((p - c).magnitude < r * 1.45f) { if (f.In == null) { f.In = p; f.Hit = false; } if (!f.Hit && (p - f.In.Value).magnitude > r * .95f) { f.Hit = true; Cut(f.In.Value, p, c, r); } } else f.In = null; f.Last = p;
            }
        }
        private void Up(int id) { if (_touch.TryGetValue(id, out var f)) { if (f.M == Mode.Pot) _sim.EndStir(); else if (f.M == Mode.Cut) EndDraw(f, _k.FruitOnScreen().z); } _touch.Remove(id); }

        private void Cut(Vector2 a, Vector2 b, Vector2 c, float r)
        {
            if (_sim.StoneOn) { if (_sim.Hone()) { var v0 = b - a; _h.Slash(new Vector2(c.x, c.y - r * .35f), Mathf.Atan2(v0.y, v0.x), r * 3, 1, 0, false); Drain(); } return; }
            if (!_sim.FoodOn || !_sim.Landed) return; if (_sim.Twist == Twist.Bomb || _sim.Shell > 0) { var v1 = b - a; int sh = _sim.Shell; var tw = _sim.Twist; _sim.Cut(new Vec3(0, 1, 0), 0); if (_sim.Shell != sh || _sim.Twist != tw) { _h.Slash(c, Mathf.Atan2(v1.y, v1.x), r * 3, 1, 0, false); Drain(); } return; } _k.CutPlane(a, b, out var n, out var d); var v = b - a; float l = Mathf.Max(1, v.magnitude), ang = Mathf.Atan2(v.y, v.x), off = Mathf.Abs((c.x - a.x) * v.y - (c.y - a.y) * v.x) / l;
            bool perfect = _sim.GuideAngle != null && Slicer.IsPerfect(-ang, _sim.GuideAngle.Value, off / r); int cuts = _sim.Cuts; bool ok = _sim.Cut(n, d, perfect); int blades = 1; foreach (var e in _sim.Events) if (e.Type == Ev.Cut) blades = e.A;
            if (!ok) return; Haptics.Tap(1); if (ok && _sim.Cuts > cuts) { _combo = _comboT > 0 ? _combo + 1 : 0; _comboT = .8f; _s.Cut(_combo); }
            _k.Strike(n, d, blades); var u = v * (1 / l); var mid = a + u * Vector2.Dot(c - a, u); _h.Slash(mid, ang, r * 3.4f, blades, r * .42f, false); Drain();
        }
    }
}
