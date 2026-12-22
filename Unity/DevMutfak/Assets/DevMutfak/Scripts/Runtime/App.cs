using System;
using System.Collections.Generic;
using System.IO;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DevMutfak.Game
{
    /// <summary>Oyunun kendisi: açılış, kayıt, döngü ve dokunma. Sahne boştur; her şey buradan kurulur.</summary>
    public sealed class App : MonoBehaviour
    {
        private Progress _p; private DaySim _sim; private Stage _stage; private Kitchen _k; private Hud _h; private Sfx _s; private bool _paused, _night; private float _nightT, _comboT, _bluntT = -9, _msgT = -9; private int _combo, _w, _hgt; private DayResult _res;
        public DaySim Sim => _sim; public Progress Progress => _p; public Hud Hud => _h; public Kitchen Kitchen => _k; public static App I { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() { if (I) return; var g = new GameObject("DevMutfak"); DontDestroyOnLoad(g); g.AddComponent<App>(); }

        private void Awake()
        {
            I = this; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; QualitySettings.antiAliasing = 4; QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 40; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 1; QualitySettings.pixelLightCount = 1; Screen.sleepTimeout = SleepTimeout.NeverSleep; Input.multiTouchEnabled = true; L.Turkish = Application.systemLanguage == SystemLanguage.Turkish;
            _p = Load(); _stage = new Stage(); _k = new Kitchen(_stage); _h = new Hud(transform); _s = new Sfx(gameObject);
            _h.OnHone = Hone; _h.OnFeast = () => { if (!_sim.UseFeast()) _h.Say(L.T("Servis yaptıkça dolar", "Fills as you serve")); }; _h.OnRage = () => Use(Tool.Rage); _h.OnBell = () => Use(Tool.Bell); _h.OnPause = () => { if (_night) return; _paused = !_paused; _h.ShowPause(_paused); };
            _h.OnBuy = s => { if (!_p.Buy(s)) return; _s.Chord(2, 5); Save(); _stage.SetLevels(_p.Level(Station.Cook), _p.Level(Station.Serve)); _h.Evening(_p, _res); }; _h.OnGo = () => StartDay(_p.NextDay ?? _res.Day); _h.OnRetry = () => StartDay(_res.Day);
            StartDay(_p.NextDay ?? _p.TopDay);
        }

        // ---------- kayıt: A/B iki dosya, sağlam olanın üstüne yazılmaz ----------
        private static string PathOf(string slot) => Path.Combine(Application.persistentDataPath, "save" + slot + ".txt");
        private static string Read(string slot) { try { var f = PathOf(slot); return File.Exists(f) ? File.ReadAllText(f) : ""; } catch (Exception e) { Debug.LogWarning("[DM] kayıt okunamadı: " + e.Message); return ""; } }
        private static Progress Load() => SaveCodec.Choose(Read("A"), Read("B"));
        private void Save() { try { _p.Seq++; _p.SeenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); File.WriteAllText(PathOf(SaveCodec.NextSlot(_p)), SaveCodec.Encode(_p)); } catch (Exception e) { Debug.LogWarning("[DM] kayıt yazılamadı: " + e.Message); } }
        private void OnApplicationPause(bool pause) { if (!pause || _p == null || _sim == null) return; Save(); if (!_night && _sim.DayTime > 1) /* açılıştaki sahte duraklama sayılmaz */ { _paused = true; _h.ShowPause(true); } }

        public void StartDay(int abs)
        {
            _h.HidePanel(); _night = _paused = false; _h.ShowPause(false); _res = null; _touch.Clear(); _sim = new DaySim(_p, abs, (ulong)DateTime.UtcNow.Ticks); _k.Begin(_sim, _p); var (d, f) = Config.Locate(abs);
            _h.Say(_sim.Kind == DayKind.Boss ? L.T("Dev günü!", "Giant day!") : _sim.Kind == DayKind.Hard ? L.T("Zor gün!", "Hard day!") : _sim.Kind == DayKind.Bonus ? L.T("Ödül günü! 1,5 kat jeton", "Bonus day! 1.5x coins") : abs == 1 ? L.T("Karpuzu parmağınla kes!", "Swipe to slice!") : abs == Config.ServeDay ? L.T("Müşteriye dokun, bardağı dolsun!", "Tap guests to fill their cup!") : abs == Config.CookDay ? L.T("Kazana dokun, pişsin!", "Tap the pot to cook!") : L.T("Gün ", "Day ") + d, abs <= 3 ? 4 : 1.8f); Save();
        }
        private void Hone() { if (_night || _paused || !_sim.Hone()) return; int n = _sim.HoneCount; _s.Hone(n == 0 ? 3 : n); Drain(); }
        private void Use(Tool t) { if (_night || _paused) return; if (_sim.UseTool(t)) { _s.Chord(3, 5, 7); if (t == Tool.Bell) _h.Say(L.T("Altın meyve geliyor: 3 kat!", "Golden fruit: 3x!")); Drain(); } }

        private void Update()
        {
            float raw = Mathf.Min(.05f, Time.unscaledDeltaTime); if (Screen.width != _w || Screen.height != _hgt) { _w = Screen.width; _hgt = Screen.height; _stage.Fit(); }
            if (Input.GetKeyDown(KeyCode.Escape)) _h.OnPause(); if (_paused) return; float dt = raw; if (_k.Slow > 0) { _k.Slow -= raw; dt *= .3f; } _comboT -= dt;
            if (!_night) { Pointers(); _sim.Step(dt); if (_sim.OfferExtra) _sim.AnswerExtra(false); /* reklamlı ek süre 4. aşamada */ Drain(); if (_sim.Over) End(); } else if (_nightT > 0 && (_nightT -= raw) <= 0) _h.Evening(_p, _res);
            _k.Tick(dt, raw); _h.Tick(raw, _sim, _p, _k);
        }
        private void End() { _night = true; _res = _sim.Result; _p.Finish(_res); Save(); _nightT = _res.Won ? 1.2f : .5f; if (_res.Won) { _k.Fx.Confetti(); _s.Chord(0, 2, 3, 5); } else _s.Miss(); }

        private void Drain()
        {
            for (int i = 0; i < _sim.Events.Count; i++) // olay işlenirken yenisi eklenebilir
            {
                var e = _sim.Events[i]; _k.On(e); switch (e.Type)
                {
                    case Ev.FoodLanded: _s.Thud(); break; case Ev.BluntStroke: _s.Blunt(); Buzz(); if (_k.Time - _bluntT > 2.2f) { _bluntT = _k.Time; _h.Warn(L.T("Bıçak kör! Bile'ye 3 kez dokun", "Dull knife! Tap Sharpen 3 times")); } break;
                    case Ev.Dulled: _s.Dull(); _bluntT = _k.Time; _h.Warn(L.T("Bıçak köreldi! Bile!", "Knife is dull! Sharpen!"), 2.4f); break; case Ev.Honed: _k.Slow = .3f; _h.Say(L.T("Bilendi!", "Sharp!")); break; case Ev.FrenzyStart: _s.Chord(0, 2, 3, 5, 7); break;
                    case Ev.PerfectCut: _s.Chord(3, 5, 7); _h.Say(L.T("Tam kesim! 1,5 kat meyve", "Perfect cut! 1.5x fruit")); break; case Ev.ChunkBurst: _s.Pop(); break; case Ev.SecretFound: _s.Chord(3, 5, 7); _h.Say(e.A == 1 ? L.T("Devin eşyasını buldun!", "You found the giant's item!") : L.T($"Altın çekirdek: +{e.B}", $"Golden seed: +{e.B}")); break;
                    case Ev.PotTap: _s.Pot((float)_sim.CookProgress); Buzz(); break; case Ev.Cooked: _s.Cooked(); break; case Ev.GlassFilled: { double f = 0; foreach (var c in _sim.Customers) if (c.Id == e.A) f = c.Fill; _s.Pour(f <= 0 ? 1 : (float)f, e.B == 1); if (e.B == 1) Buzz(); break; }
                    case Ev.Served: _s.Coin(); { var w = _k.Stage.Cam.WorldToScreenPoint(_k.LastServed + Vector3.up * 1.9f); _h.Float(new Vector2(w.x, w.y), "+" + e.B, Hud.Gold); } break; case Ev.SeriesBonus: _s.Chord(5, 7); _h.Say(L.T($"3 aynı meyve: +{e.B} jeton", $"3 in a row: +{e.B} coins")); break;
                    case Ev.Missed: _s.Miss(); break; case Ev.RushStart: _h.Say(L.T("Kalabalık geliyor!", "Rush hour!")); break; case Ev.FeastReady: _s.Chord(2, 5); break; case Ev.GiantCame: _h.Say(L.T("Dev misafir!", "Giant guest!")); _s.Thud(); break; case Ev.GiantAte: _s.Coin(); break; case Ev.GoalReached: _s.Chord(0, 3, 5); _h.Say(L.T("Hedef tamam!", "Goal reached!")); break;
                }
            }
            _sim.Events.Clear();
        }
        private static void Buzz() { /* hafif titreşim: 3. aşamada ayarlarla birlikte */ }

        // ---------- dokunma: kesme, kazan ve müşteri aynı anda, farklı parmaklarla ----------
        private sealed class Finger { public Vector2 Start, Last; public Vector2? In; public bool Hit, Station, Cut; public object On; }
        private readonly Dictionary<int, Finger> _touch = new Dictionary<int, Finger>();

        private void Pointers()
        {
            if (Input.touchCount > 0) { for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began) Down(t.fingerId, t.position); else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) Move(t.fingerId, t.position); else { Move(t.fingerId, t.position); Up(t.fingerId); } } return; }
            if (Input.GetMouseButtonDown(0)) Down(-1, Input.mousePosition); else if (Input.GetMouseButton(0)) Move(-1, Input.mousePosition); if (Input.GetMouseButtonUp(0)) Up(-1);
        }
        private void Down(int id, Vector2 at)
        {
            var es = EventSystem.current; if (es && (id < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id))) return; var f = new Finger { Start = at, Last = at }; _touch[id] = f; var on = StationAt(at); if (on != null) { f.Station = true; Touch(f, on); }
        }
        private object StationAt(Vector2 at) { if (_sim.Day >= Config.ServeDay) { var c = _k.GuestAt(at, _h.Unit); if (c != null) return c; } return _sim.Day >= Config.CookDay && _k.PotAt(at) ? (object)_stage.Pot : null; }
        private void Touch(Finger f, object on)
        {
            if (on == f.On) return; f.On = on; if (on == null) return; if (on is Customer c) { bool cooked = _sim.Pot[Mathf.Max(0, Array.IndexOf(_sim.Foods, c.Want))] >= Config.PerGlass; bool fill = _sim.CanFill(c); if (_sim.TapCustomer(c) && !fill) Hint(cooked && _sim.Day >= Config.CookDay ? L.T("Önce kazanı pişir!", "Cook it first!") : L.T("Onun meyvesi geliyor!", "Their fruit is coming!")); }
            else if (!_sim.TapPot()) { _stage.PotKick += 2; double sum = 0; foreach (var v in _sim.Pot) sum = Math.Max(sum, v); Hint(sum >= Config.PerGlass ? L.T("Bardaklar hazır, servis et!", "Cups are ready, serve!") : L.T("Önce meyve kes!", "Slice fruit first!")); }
        }
        private void Hint(string s) { if (_k.Time - _msgT < 1.6f) return; _msgT = _k.Time; _h.Say(s); }

        private void Move(int id, Vector2 to)
        {
            if (!_touch.TryGetValue(id, out var f)) return; if (f.Station) { Touch(f, StationAt(to)); f.Last = to; return; }
            var m = _k.FruitOnScreen(); var c = new Vector2(m.x, m.y); float r = m.z; Vector2 from = f.Last, d = to - from; float len = d.magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / (8 * _h.Unit)));
            for (int i = 1; i <= n; i++)
            {
                var p = from + d * (i / (float)n); if (f.In != null) { var v = f.Last - f.In.Value; float l = v.magnitude; if (l > 10 * _h.Unit && (v.x * d.x + v.y * d.y) / (l * Mathf.Max(1, len)) < .25f) { f.In = f.Last; f.Hit = false; } } // yön dönünce yeni darbe
                if ((p - c).magnitude < r * 1.45f) { if (f.In == null) { f.In = p; f.Hit = false; } if (!f.Hit && (p - f.In.Value).magnitude > r * .95f) { f.Hit = true; f.Cut = true; Cut(f.In.Value, p, c, r); } } else f.In = null; f.Last = p;
            }
        }
        private void Up(int id) => _touch.Remove(id);

        private void Cut(Vector2 a, Vector2 b, Vector2 c, float r)
        {
            if (!_sim.FoodOn || !_sim.Landed) return; _k.CutPlane(a, b, out var n, out var d); var v = b - a; float l = Mathf.Max(1, v.magnitude), ang = Mathf.Atan2(v.y, v.x), off = Mathf.Abs((c.x - a.x) * v.y - (c.y - a.y) * v.x) / l;
            bool perfect = _sim.GuideAngle != null && Slicer.IsPerfect(-ang, _sim.GuideAngle.Value, off / r), blunt = _sim.IsBlunt; int cuts = _sim.Cuts; bool ok = _sim.Cut(n, d, perfect); int blades = 1; bool stroke = false; foreach (var e in _sim.Events) { if (e.Type == Ev.Cut) blades = e.A; if (e.Type == Ev.BluntStroke) stroke = true; }
            if (!ok && !stroke) return; if (ok && _sim.Cuts > cuts) { _combo = _comboT > 0 ? _combo + 1 : 0; _comboT = .8f; _s.Cut(_combo); }
            _k.Strike(n, d, blades, blunt); var u = v * (1 / l); var mid = a + u * Vector2.Dot(c - a, u); _h.Slash(mid, ang, r * 3.4f, blades, r * .42f, blunt); Drain();
        }
    }
}
