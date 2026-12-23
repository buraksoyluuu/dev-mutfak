// Oyunu gerçek dokunuşlarla oynatır, her karede istisna/NaN/tutarsızlık arar, istenen anların sahnesini JSON olarak yazar (render.py çizer).
// dotnet run --project Tools/UnityShim -c Release -- [çıktı klasörü] [oynanacak gün sayısı]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DevMutfak.Core;
using DevMutfak.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Input = UnityEngine.Input;
using Object = UnityEngine.Object;

public static class Program
{
    private static string _out; private static int _shot; private static float _t; private static readonly System.Random R = new System.Random(11);
    private static readonly Dictionary<int, Vector2> Down = new Dictionary<int, Vector2>();

    public static int Main(string[] a)
    {
        _vid = a.Length > 2 && a[2] == "video"; if (a.Length > 3) _slow = double.Parse(a[3], CultureInfo.InvariantCulture); CultureInfo.CurrentCulture = new CultureInfo("tr-TR"); _out = a.Length > 0 && a[0] != "-" ? a[0] : null; int days = a.Length > 1 ? int.Parse(a[1]) : 6; if (_out != null) Directory.CreateDirectory(_out);
        var dir = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(dir, "Unity"))) dir = Path.GetDirectoryName(dir); Resources.Root = Path.Combine(dir, "Unity/DevMutfak/Assets/DevMutfak/Resources");
        Application.Dir = Path.Combine(Path.GetTempPath(), "dm-shim-" + Guid.NewGuid()); Directory.CreateDirectory(Application.Dir);
        int age = a.Length > 4 ? int.Parse(a[4]) : 10; if (a.Length > 5) return Langs(a[5]); new GameObject("DevMutfak").AddComponent<App>(); var app = App.I; EventSystem.current.Hit = p => Hit(p) != null; Wait(60); if (_out != null && !_vid) Shot("yas"); Click(age < 18 ? age.ToString() : "18+", 2); Frame(); if (app.Hud.PopOpen) throw new Exception("yaş seçilmedi"); EventSystem.current.Hit = p => Hit(p) != null; var seen = new Dictionary<Ev, int>(); int won = 0;
        for (int d = 0; d < days; d++) { Play(app, d + 1); if (app.Sim.Result.Won) won++; Console.WriteLine($"gün {app.Sim.Day}: {app.Sim.Result.Score}-{app.Sim.Rival} {app.Sim.Mission} yıldız {app.Sim.Result.Stars} jeton {app.Progress.Coins} nesne {Object.All.Count} saniye {_vf / 60}"); Evening(app); }
        if (_vid) { Console.WriteLine($"VİDEO: {days} gün, {won} kazanıldı · özel{_spLog} · reklam {Ads}, seçim {_picks}"); return 0; } // sonraki denetimler oyuncuya gösterilmez
        // ek süre teklifi ve ara ekranı
        {
            app.Progress.SceneFrom = -1; app.StartDay(app.Sim.Day); /* eski akış da çalışmaya devam eder */ if (app.Choosing) app.Picked(Perk.Sharp); for (int i = 0; i < 40; i++) Frame(); var q = app.Sim; q.Result.Score = Math.Max(0, q.Rival - 1); q.DayTime = Config.DaySeconds - .01; for (int i = 0; i < 4 && !q.OfferExtra; i++) Frame(); if (!q.OfferExtra || !app.Hud.PanelOpen) throw new Exception("ek süre teklifi açılmadı"); if (_out != null && !_vid) Shot("teklif"); int sh = app.Progress.ExtraShown, tk = app.Progress.ExtraTaken; Watch(app, "+15 saniye"); Frame(); if (q.OfferExtra || q.Over || app.Hud.PanelOpen || app.Progress.ExtraTaken != tk + 1 || sh < 1) throw new Exception("teklif kabul edilmedi");
            app.Hud.OnPause(); if (_out != null && !_vid) Shot("ara"); app.Hud.OnToggle(1); if (!app.Progress.Taught.Contains("off-music")) throw new Exception("müzik ayarı yazılmadı"); app.Hud.OnToggle(1); app.Hud.OnPause(); Frame();
        }
        { var pr = app.Progress; var keep = pr.Specials; pr.Specials = 0; app.Begin(); if (app.Special == null) throw new Exception("açılışta özel gün yok"); Specials = 9; SpecialDay(app); pr.Specials = Math.Max(keep, pr.Specials); }
        // kayıt yeniden açılışta aynı mı
        var again = SaveCodec.Choose(Txt("A"), Txt("B")); if (again.Coins != app.Progress.Coins || again.StarSum(0) != app.Progress.StarSum(0)) throw new Exception("kayıt tutmadı");
        if (_out != null && !_vid) foreach (var (day, name) in new[] { (12, "orman"), (32, "kar") }) { foreach (int f in new[] { 0, 1 }) for (int i = 0; i < Config.Floors[f].Days; i++) app.Progress.Stars[f][i] = 3; app.Progress.Levels[0] = app.Progress.Levels[1] = app.Progress.Levels[2] = new[] { 5, 5, 5 }; app.StartDay(day); app.Picked(Perk.Big); for (int i = 0; i < 540; i++) { Bot(app, i); Frame(); } Shot(name); }
        Console.WriteLine($"TAMAM: {days} gün, {won} kazanıldı · savurma {Sweeps}, altın kare {Golds}, taş kare {Stones}, teklif {Offers}, hırsız {Thiefs}, reklam {Ads}, geçiş {Between}, teklif {Offered} · özel{_spLog} · seçim {_picks}, tarif karesi {_mix}, dost {_hatched}, hikâye {_stories}"); if (days >= 8 && (Sweeps == 0 || Golds == 0)) throw new Exception("yeni hareketler çalışmadı"); Directory.Delete(Application.Dir, true); return _vid || won >= days - 1 ? 0 : 1;
    }
    /// <summary>Bir dilde ana ekranları açar, çevrilmemiş ya da kutusuna sığmayan metni söyler.</summary>
    private static int Langs(string lang)
    {
        Application.systemLanguage = Enum.Parse<SystemLanguage>(lang); new GameObject("DevMutfak").AddComponent<App>(); var app = App.I; EventSystem.current.Hit = p => Hit(p) != null; string c = L.Code; Frame(); app.Hud.ClosePop(); app.Progress.SetAge(30); for (int i = 0; i < 6; i++) app.Progress.Stars[0][i] = 3; app.Progress.Coins = 900; app.Progress.Piggy = 1200;
        app.StartDay(7); Wait(30); Shot(c + "_1sec"); app.Picked(Perk.Calm); Wait(60); Shot(c + "_2gun"); for (int q = 0; q < 6; q++) foreach (var sc in Scenes.For(11 + q, q == 5 ? 11 : 11) ?? new Scene[0]) { Hud.SceneName(sc); app.Hud.SceneBand(sc); } for (int i = 0; i < 6000 && !app.Sim.Over; i++) { Bot(app, i); Frame(); if (app.Sim.OfferExtra) { Click(L.T("Bölümü bitir", "End the level"), 2); Frame(); } } Wait(70); Shot(c + "_3sonuc"); Wait(420); app.Hud.ClosePop(); Frame(); Shot(c + "_4aksam"); app.Hud.OnShop(); Frame(); Shot(c + "_5magaza"); app.Hud.Offer(Item.Starter, 0, null); Frame(); Shot(c + "_6teklif"); app.Hud.ClosePop(); for (int i = 0; i < 12; i++) { L.T(Hud.ItemTr[i], Hud.ItemEn[i]); app.Hud.ItemToast(i); } for (int i = 0; i < 8; i++) { Hud.PetName(i); Hud.PetPower(i); app.Hud.EggPop(i, true, null); } Frame(); Shot(c + "_9yumurta"); for (int i = 0; i < 4; i++) app.Hud.StoryCard(i); Frame(); Shot(c + "_9hikaye"); app.Hud.Shelf(7, 2, null); Frame(); Shot(c + "_9raf"); app.Hud.ClosePop(); app.Hud.NestScreen(5, 3, 17, 3, null); Frame(); Shot(c + "_9yuva"); app.Hud.HidePanel(); for (int i = 0; i < 4; i++) Hud.PrizeName(i); for (int i = 0; i < 8; i++) Hud.PetShort(i); foreach (Perk pk in Enum.GetValues(typeof(Perk))) Cards.For(pk, true); for (int k = 0; k < 5; k++) { app.StartSpecial(k, false); Wait(50); if (k > 0) Shot(c + "_7oz" + k); app.Hud.SpecialResult(app.Special, 230, (Blade)(1 + k % 3), true, null, null); Wait(2); if (k < 3) Shot(c + "_8son" + k); app.Hud.HidePanel(); } if (L.Missing.Count > 0) { Console.WriteLine(c + " eksik: " + string.Join(" | ", L.Missing)); return 1; } return 0;
    }
    private static void Wait(int n) { for (int i = 0; i < n; i++) { Frame(); if (_vid) Vid(); } }
    /// <summary>Reklam akışı: 13 altında önce soru, sonra 5 saniyelik temsili reklam.</summary>
    private static bool Watch(App app, string label, string shot = null) { var t = Object.All.OfType<Text>().FirstOrDefault(x => x.text.StartsWith(label) && x.gameObject.activeInHierarchy); if (t == null) return false; Click(t.text, 2); Frame(); if (app.Hud.PopOpen) { Wait(70); if (shot != null && _out != null && !_vid) Shot(shot + "_soru"); Click("İzle", 2); Frame(); } if (!app.Hud.AdOpen) throw new Exception("reklam açılmadı: " + label); int g = 0; while (app.Hud.AdOpen) { if (++g == 60 && shot != null && _out != null && !_vid) Shot(shot); Wait(1); if (g > 600) throw new Exception("reklam kapanmadı"); } Ads++; return true; }
    private static int Ads, Between, Offered;
    private static string Txt(string s) { var f = Path.Combine(Application.Dir, "save" + s + ".txt"); return File.Exists(f) ? File.ReadAllText(f) : ""; }

    private static void Frame()
    {
        const float dt = 1 / 60f; _t += dt; typeof(UnityEngine.Time).GetProperty("unscaledTime").SetValue(null, _t); typeof(UnityEngine.Time).GetProperty("unscaledDeltaTime").SetValue(null, dt);
        typeof(App).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(App.I, null); Input.T.Clear();
        var gs = (System.Collections.IDictionary)typeof(Kitchen).GetField("_guests", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(App.I.Kitchen); if (App.I.Special == null) foreach (int id in gs.Keys) if (!App.I.Sim.Over && !App.I.Sim.Customers.Any(c => c.Id == id)) throw new Exception("hayalet müşteri: " + id);
        if (Object.All.Count > 9000) throw new Exception("nesne sızıntısı: " + Object.All.Count);
    }
    private static void Touch(int id, Vector2 p, TouchPhase ph) { Input.T.Add(new UnityEngine.Touch { fingerId = id, position = p, phase = ph }); if (ph == TouchPhase.Began) Down[id] = p; if (ph == TouchPhase.Ended) { var b = Hit(p); if (b && b.interactable && Down.ContainsKey(id) && Hit(Down[id]) == b) b.onClick.Invoke(); Down.Remove(id); } }

    // ---- oyuncu ----
    private static Vector2 _a, _b; private static int _sw = -1;
    private static void Bot(App app, int i)
    {
        var s = app.Sim; var k = app.Kitchen; if (s.Mini != null) { _sw = _sv = _st = -1; MiniBot(app, i); return; } _ms = -1; if (s.Staged && s.Swapping) { if (_st >= 0) Touch(3, k.PotOnScreen(), TouchPhase.Ended); _sw = _sv = _st = -1; return; } if (_slow > 0 && _sw < 0 && _sv < 0 && _st < 0 && i % 10 == 0 && R.NextDouble() < _slow) { _lazy = i + 22; } if (i < _lazy && _sw < 0 && _sv < 0 && _st < 0) return; if (s.Surging && s.Day != 5 && i % 60 == 11) { if (_dodge++ % 2 == 0) Click("Çılgın", 5); else Click("Dev zili", 5); } if (s.CutNow && _sw < 0 && (s.Twist != Twist.Bomb || _boom++ > 25 && s.Day == 5) && ((s.FoodOn && s.Landed) || (s.StoneOn && s.StoneIn <= 0)) && (i > 150 || s.Staged) && i % 14 == 0) { var c = k.FruitOnScreen(); float an = s.GuideAngle != null ? -(float)s.GuideAngle.Value : (float)R.NextDouble() * 3.14f; var u = new Vector2(MathF.Cos(an), MathF.Sin(an)) * (c.z * 1.35f); var o = new Vector2(c.x, c.y); _a = o - u; _b = o + u; if (Free(app, _a)) _sw = 0; }
        if (_sw >= 0) { float t = _sw / 6f; Touch(1, _a + (_b - _a) * t, _sw == 0 ? TouchPhase.Began : _sw == 6 ? TouchPhase.Ended : TouchPhase.Moved); if (++_sw > 6) _sw = -1; }
        // savur: hazır müşterilerin üstünden tek kaydırma (boş tahtadan başlar)
        if (s.ServeNow && _sv < 0 && _st < 0 && i % 20 == 0) { var w = s.Customers.Where(s.CanFill).Select(c => k.GuestOnScreen(c)).ToList(); if (w.Count > 0 && s.CanServe) { _va = new Vector2(w.Max(q => q.x) + 60 * app.Hud.Unit, w[0].y - 10); _vb = new Vector2(w.Min(q => q.x) - 50 * app.Hud.Unit, w[0].y); if (Hit(_va) == null) _sv = 0; } }
        if (_sv >= 0) { Touch(4, _va + (_vb - _va) * (_sv / 8f), _sv == 0 ? TouchPhase.Began : _sv == 8 ? TouchPhase.Ended : TouchPhase.Moved); if (++_sv > 8) { _sv = -1; Sweeps++; } }
        // karıştır: kazanda daire, köpük altın olunca bırak
        var pc = k.PotOnScreen(); Vector2 On(int t) => new Vector2(pc.x + MathF.Cos(t * .22f) * pc.z * .55f, pc.y + MathF.Sin(t * .22f) * pc.z * .4f);
        if (s.CookNowOk && _st < 0 && _sv < 0 && s.CanCook && s.CookBatch > (s.On == SceneKind.Cook ? 0 : 1) && i % 20 == 10) { _st = 0; Touch(3, On(0), TouchPhase.Began); }
        else if (_st >= 0) { _st++; bool go = s.Foam > 0 && s.Foam < .8 || _st > 200; Touch(3, On(_st), go ? TouchPhase.Ended : TouchPhase.Moved); if (go) _st = -1; }
        if (s.Thief > .7 && s.Thief < 1.9 && _tf != s.Day * 100 + (int)s.DayTime / 4) { _tf = s.Day * 100 + (int)s.DayTime / 4; if (R.NextDouble() < .75) { var tp = k.Stage.Cam.WorldToScreenPoint(k.Rival.Root.position + Vector3.up * 1.1f); if (Hit(tp) == null && !Down.ContainsKey(7)) { Touch(7, tp, TouchPhase.Began); Touch(7, tp, TouchPhase.Ended); Thiefs++; } } }
        if (!s.Staged && s.Day >= Config.PickDay && i % 45 == 20 && s.Foods.Length > 1) { var w = s.Customers.OrderByDescending(c => c.Mix).FirstOrDefault(c => !s.Glasses.Any(g => s.Foods[g.Food] == c.Want)); if (w != null && s.NextFood != w.Want) { var bt = Object.All.OfType<RawImage>().FirstOrDefault(x => x.gameObject.activeInHierarchy && x.texture.name.EndsWith("food" + w.Want) && x.transform.parent.parent.GetComponent<Button>() != null); if (bt != null) { var p = Center(bt.rectTransform); Touch(8, p, TouchPhase.Began); Touch(8, p, TouchPhase.Ended); if (s.NextFood == w.Want) _picks++; } } }
        if (s.Glasses.Any(g => g.Gold)) Golds++; if (s.StoneOn) Stones++;
        if (s.FeastReady && i % 30 == 7) Click("Ziyafet", 4);
    }
    private static int _ms = -1, _mw; private static Vector2 _ma, _mb;
    /// <summary>Günün içindeki kısa özel sahneyi gerçek dokunuşla oynar.</summary>
    private static void MiniBot(App app, int i)
    {
        var s = app.Sim.Mini; if (_ms >= 0) { float t = _ms / 6f; Touch(1, _ma + (_mb - _ma) * t, _ms == 0 ? TouchPhase.Began : _ms == 6 ? TouchPhase.Ended : TouchPhase.Moved); if (++_ms > 6) _ms = -1; return; } if (app.Sim.Swapping || --_mw > 0) return; int G(double sec) => (int)(sec * 60 * (1 + _slow));
        switch (s.Kind)
        {
            case Special.Giant: { float an = (float)s.WeakAngle + (R.NextDouble() < _slow ? .8f : 0); var d = new Vector2(MathF.Cos(an), MathF.Sin(an)) * app.Arena.RadiusPx * 1.1f; _ma = app.Arena.Center - d; _mb = app.Arena.Center + d; _ms = 0; _mw = G(.35); break; }
            case Special.Throw: { var c = s.Catchers.OrderBy(x => R.Next()).FirstOrDefault(x => x.WalkIn <= 0); if (!s.CanThrow || c == null) return; _ma = app.Arena.HandPx; _mb = app.Arena.CatcherPx(c, SpecialSim.Flight) + new Vector2((float)(R.NextDouble() - .5) * 300 * (float)_slow, 0); _ms = 0; _mw = G(.6); break; }
            case Special.Boss: { var x = s.Shots.FirstOrDefault(q => !q.Bomb && !q.Back && q.T > .55); if (x == null) return; var p = app.Arena.ShotPx(x); _ma = p + new Vector2(-150, -40); _mb = p + new Vector2(150, 40); _ms = 0; _mw = G(.2); break; }
            default: foreach (var x in s.Beats) if (!x.Done && s.Clock >= x.At - .03 + (x.Id % 5) * _slow * .06 && x.At - s.Clock > -.2) { if (R.NextDouble() < _slow * .3) break; Touch(1, app.Arena.Center, TouchPhase.Began); Touch(1, app.Arena.Center, TouchPhase.Ended); break; } break;
        }
    }
    private static int _dodge, _boom; private static double _slow; private static int _lazy; private static bool _lost; private static int _sv = -1, _st = -1, Sweeps, Golds, Stones, Offers, Thiefs, _tf; private static Vector2 _va, _vb;
    private static bool Free(App app, Vector2 p) => app.Kitchen.GuestAt(p, app.Hud.Unit) == null && !app.Kitchen.PotAt(p) && (Hit(p) == null || app.Hud.OverPick(p));
    private static void Click(string label, int id) { var t = Object.All.OfType<Text>().FirstOrDefault(x => x.text == label && x.gameObject.activeInHierarchy); if (t == null) return; var p = Center(t.rectTransform); Touch(id, p, TouchPhase.Began); Touch(id, p, TouchPhase.Ended); }
    private static void Play(App app, int n)
    {
        int day = app.Sim.Day; bool cut = false, serve = false, blunt = false, pot = false, stir = false, foam = false, fly = false; _sw = _sv = _st = -1; _lazy = 0; if (app.Choosing) { for (int i = 0; i < 150; i++) { Frame(); if (_vid) Vid(); } if (_out != null && !_vid) Shot($"g{day}_sec"); var (a, b) = Config.PerksOf(day, app.Progress.FailsOn(day)); if (day >= 4 && !_both && Watch(app, "İkisini de al", "ikisi")) { _both = true; if (app.Choosing || app.Sim.Perk2 == Perk.None) throw new Exception("iki güç verilmedi"); } else { var bt = Object.All.OfType<Text>().First(x => x.text == Cards.For(day % 2 == 0 ? a : b, app.Sim.Staged).name && x.gameObject.activeInHierarchy); Touch(9, Center(bt.rectTransform), TouchPhase.Began); Touch(9, Center(bt.rectTransform), TouchPhase.Ended); Frame(); if (app.Choosing) throw new Exception("güç seçilmedi"); } } for (int i = 0; i < 60 * 80 && !app.Sim.Over; i++)
        {
            if (app.Sim.OfferExtra) { if (!app.Hud.PanelOpen) throw new Exception("ek süre ekranı yok"); if (_out != null) Shot($"g{day}_teklif"); Offers++; if (Offers % 2 == 1) Watch(app, "+15 saniye"); else { Click("Bölümü bitir", 2); Frame(); } if (app.Sim.OfferExtra || app.Hud.PanelOpen && !app.Sim.Over) throw new Exception("teklif kapanmadı"); continue; }
            Bot(app, i); Frame(); if (_vid) { Vid(); continue; } if (_out == null) continue; Once(app, day); if (app.Sim.Staged) { if (_scN != day * 10 + app.Sim.SceneAt) { _scN = day * 10 + app.Sim.SceneAt; _scT = 0; } _scT++; if (_scT == 30) Shot($"g{day}_s{app.Sim.SceneAt}a"); if (_scT == 230) Shot($"g{day}_s{app.Sim.SceneAt}b"); if (_scT == 560) Shot($"g{day}_s{app.Sim.SceneAt}c"); } if (!stir && app.Kitchen.Stage.Swirl > .6f && app.Sim.CookProgress > .5) { stir = true; Shot($"g{day}_karistir"); } if (_mix < 3 && app.Sim.Customers.Any(c => c.Mix && c.AtCounter && c.Need == 3 - _mix)) { _mix++; Shot($"tarif{_mix}"); } if (!foam && app.Sim.Foam > 0 && app.Sim.Foam < .9) { foam = true; Shot($"g{day}_kopuk"); } if (!fly && _sv == 7 && app.Sim.Day >= 3) { fly = true; Shot($"g{day}_savur"); } if (i == 100) Shot($"g{day}_basla"); if (!cut && app.Sim.Cuts >= 2 && _sw < 0) { cut = true; Shot($"g{day}_kesik"); } if (!serve && app.Sim.Customers.Any(c => c.Fill > 0) && i > 900) { serve = true; Shot($"g{day}_servis"); } if (!blunt && app.Sim.StoneOn && app.Sim.HoneCount == 1) { blunt = true; Shot($"g{day}_kor"); } if (!pot && app.Sim.GiantHere && day >= 3 && i % 60 == 0) { pot = true; Shot($"g{day}_dev"); }
        }
        if (!app.Sim.Over) throw new Exception("gün bitmedi");
    }
    private static readonly HashSet<string> _once = new HashSet<string>(); private static string _was = ""; private static int _wasN;
    private static void Once(App app, int day) { var s = app.Sim; string k = s.Twist != Twist.None && s.Landed ? s.Twist + "" + (s.Twist == Twist.Armor ? s.Shell : 0) : s.FinalRush ? "son" : s.Surging ? "cosku" : ""; _wasN = k == _was ? _wasN + 1 : 0; _was = k; if (k != "" && _wasN == 6 && _once.Add(k)) Shot($"g{day}_{k}"); }
    private static bool _both, _shop; private static int _scN = -1, _scT;
    private static void Evening(App app)
    {
        bool won = app.Sim.Result.Won; if (!won) _lost = true; int day = app.Sim.Day; for (int i = 0; i < (_vid ? 600 : 960) || app.NightBusy; i++) { if (app.Hud.PopOpen) { var sc = Object.All.OfType<Text>().FirstOrDefault(x => x.text == "Merak ettim!" || x.text == "Merhaba Minik!"); if (sc != null) { _stories++; if (_out != null && !_vid) Shot($"g{day}_hikaye"); Wait(90); Click(sc.text, 2); } } if (app.Nesting && _nestN++ > (_vid ? 260 : 170)) { _nestN = 0; Nests++; if (_out != null && !_vid) Shot($"g{day}_yuva"); Click("Tamam", 2); if (app.Nesting) throw new Exception("yuva kapanmadı"); } Frame(); if (_vid) Vid(); else if (_out != null && (i == 70 || i == 215 || i == 300 || i == 959 || i == 460)) Shot($"g{day}_aksam{i}"); } if (!app.Hud.PanelOpen || !app.Kitchen.Stage.Away) throw new Exception("akşam ekranı açılmadı"); if (day % 2 == 0 && Object.All.OfType<Text>().Any(x => x.text == "Renk" && x.gameObject.activeInHierarchy)) { Click("Renk", 2); Frame(); if (_out != null && !_vid) Shot($"g{day}_renk"); Click("Renk", 2); Frame(); } int f = app.Progress.Floor; if (app.Progress.ShownBuilds[f] == 0 && app.Progress.Built(f) > 0) throw new Exception("sahil kurulmadı");
        if (app.Hud.PopOpen) { Offered++; Wait(120); if (_out != null && !_vid) Shot($"g{day}_teklif_satis"); var cs = Object.All.OfType<Text>().FirstOrDefault(x => x.text == "Rakip kostümleri" && x.gameObject.activeInHierarchy); if (cs != null && app.Progress.Band != AgeBand.Under13) { Click(Store.Price(Item.Costume), 2); Wait(100); if (!app.Progress.Has(Item.Costume)) throw new Exception("kostüm verilmedi"); if (_out != null && !_vid) Shot($"g{day}_kostum"); } else app.Hud.ClosePop(); Frame(); } if (day % 2 == 0 || !won) { int c0 = app.Progress.Coins, f0 = app.Progress.Floor; if (Watch(app, "2 kat kazanç", day == 1 ? "ikikat" : null) && app.Progress.Floor == f0 && app.Progress.Coins <= c0) throw new Exception("2 kat ödenmedi"); Wait(40); }
        if (day == 7 && won && !_shop && !app.Hud.PopOpen && !_vid) { _shop = true; app.Hud.OnShop(); Wait(150); if (_out != null && !_vid) Shot("magaza"); Click(Store.Price(Item.Costume), 2); Frame(); Wait(60); if (_out != null && !_vid) Shot("magaza2"); app.Hud.ClosePop(); Frame(); }
        if (app.Hud.PopOpen) { Offered++; Wait(120); if (_out != null && !_vid) Shot($"g{day}_teklif_satis"); var cs = Object.All.OfType<Text>().FirstOrDefault(x => x.text == "Rakip kostümleri" && x.gameObject.activeInHierarchy); if (cs != null && app.Progress.Band != AgeBand.Under13) { Click(Store.Price(Item.Costume), 2); Wait(100); if (!app.Progress.Has(Item.Costume)) throw new Exception("kostüm verilmedi"); if (_out != null && !_vid) Shot($"g{day}_kostum"); } else app.Hud.ClosePop(); Frame(); }
        for (int g = 0; g < 6; g++) { var rec = app.Progress.Recommended; if (rec == null || !app.Progress.CanAfford(rec.Value)) break; int l = app.Progress.Level(rec.Value); Click("Geliştir", 2); if (_out != null && !_vid && g == 0) { Frame(); Frame(); Shot($"g{day}_alindi"); } for (int i = 0; i < 20; i++) { Frame(); if (_vid) Vid(); } if (app.Progress.Level(rec.Value) != l + 1) throw new Exception("satın alma düğmesi çalışmadı"); }
        var go = Object.All.OfType<Text>().First(x => x.gameObject.activeInHierarchy && (x.text == "Rövanş!" || x.text == "Yeni ada!" || x.text == "Özel bölüm!" || x.text.StartsWith("Bölüm ") && x.fontSize == 25)); bool sp = go.text == "Özel bölüm!"; if (day == 1 && won && !_vid) { if (app.Progress.Egg < 0) throw new Exception("yumurta gelmedi"); var ep = app.Kitchen.Stage.Cam.WorldToScreenPoint(((Island)typeof(App).GetField("_isl", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(app)).EggMid); Touch(3, ep, TouchPhase.Began); Frame(); if (!app.Hud.PopOpen) throw new Exception("yumurtaya dokunulmadı"); if (_out != null) Shot("yumurta_soru"); app.Hud.ClosePop(); app.Hud.OnShelf(); Frame(); if (_out != null) Shot("raf"); app.Hud.ClosePop(); Frame(); } if (day % 3 == 0 && app.Progress.Egg >= 0) App.TestNextDay(); Click(go.text, 2); Frame(); if (app.Hatching) HatchBot(app); if (app.Daily) { Dailies++; int n1 = app.Progress.DailyN; SpecialDay(app); if (app.Progress.DailyN != n1 + 1) throw new Exception("günün oyunu bitmedi"); sp = app.Special != null; } if (sp) { SpecialDay(app); if (app.Special != null) throw new Exception("özel gün kapanmadı"); } else if (app.Hud.AdOpen) { Between++; if (app.Progress.Band == AgeBand.Under13 || !won) throw new Exception("geçiş reklamı kuralı"); while (app.Hud.AdOpen) Wait(1); Frame(); } if (app.Hud.PanelOpen && !app.Choosing || app.Kitchen.Stage.Away) throw new Exception("panel kapanmadı"); if (won && app.Sim.Day == day && day < 60) throw new Exception("gün ilerlemedi");
    }
    private static int Dailies, dl; private static int _stories, _hatched, _nestN, Nests;
    /// <summary>Ertesi gün: yumurta üç dokunuşta çatlar, dost çıkar.</summary>
    private static void HatchBot(App app)
    {
        int n0 = app.Progress.PetTotal; Wait(80); if (_out != null && !_vid) Shot("yumurta1"); var c = new Vector2(Screen.width / 2f, Screen.height * .5f); for (int i = 0; i < 3; i++) { Touch(1, c, TouchPhase.Began); Frame(); Touch(1, c, TouchPhase.Ended); Wait(35); if (i == 1 && _out != null && !_vid) Shot("yumurta2"); } Wait(70); if (app.Progress.PetTotal != n0 + 1) throw new Exception("yumurta çatlamadı"); if (_out != null && !_vid) Shot("yumurta3_" + app.Progress.PetTotal); Wait(60); _hatched++; Click("Oyna!", 2); Frame(); if (app.Hatching) throw new Exception("yumurta ekranı kapanmadı");
    }
    private static int _mix, _picks; private static int Specials; private static string _spLog = "";
    /// <summary>Özel günü gerçek dokunuşla oynar; sonuçtan sonra bir kez reklamla tekrar dener.</summary>
    private static void SpecialDay(App app)
    {
        var s = app.Special; if (s == null) throw new Exception("özel gün açılmadı"); int n = 0, busy = -1; Vector2 a = default, b = default; bool mid = false, late = false; Specials++; string k = "oz" + (int)s.Kind; double miss = _slow; if (_out != null && !_vid) { Wait(45); Shot(k + "_1giris"); }
        int G(double sec) => (int)(sec * 60 * (1 + _slow)); while (!s.Over)
        {
            if (busy >= 0) { float t = busy / 6f; Touch(1, a + (b - a) * t, busy == 0 ? TouchPhase.Began : busy == 6 ? TouchPhase.Ended : TouchPhase.Moved); if (++busy > 6) busy = -1; }
            else if (n > 130) switch (s.Kind)
            {
                case Special.Giant: if (n % G(.3) == 0) { float an = (float)s.WeakAngle + (R.NextDouble() < miss ? .8f : 0); var d = new Vector2(MathF.Cos(an), MathF.Sin(an)) * app.Arena.RadiusPx * 1.1f; a = app.Arena.Center - d; b = app.Arena.Center + d; busy = 0; } break;
                case Special.Throw: if (s.CanThrow && n % G(.7) == 0) { var c = s.Catchers.OrderBy(x => R.Next()).FirstOrDefault(x => x.WalkIn <= 0); if (c != null) { a = app.Arena.HandPx; b = app.Arena.CatcherPx(c, SpecialSim.Flight) + new Vector2((float)(R.NextDouble() - .5) * 300 * (float)miss, 0); busy = 0; } } break;
                case Special.FewCuts: if (s.Pause <= 0 && n % G(.8) == 0) { int cuts = s.Puzzle[s.Round].cuts, q = cuts - s.CutsLeft; float an = MathF.PI * q / cuts + .3f, r = app.Arena.RadiusPx; var u = new Vector2(MathF.Cos(an), MathF.Sin(an)); var o = app.Arena.Center + new Vector2(-u.y, u.x) * r * (cuts > 2 ? q % 2 == 0 ? .22f : -.18f : 0) + new Vector2(0, (float)((R.NextDouble() - .5) * miss * r)); a = o - u * r * 1.25f; b = o + u * r * 1.25f; busy = 0; } break;
                case Special.Dance: foreach (var x in s.Beats) if (!x.Done && s.Clock >= x.At - .03 + (x.Id % 5) * miss * .06 && x.At - s.Clock > -.2) { if (R.NextDouble() < miss * .3) break; Touch(1, app.Arena.Center, TouchPhase.Began); Touch(1, app.Arena.Center, TouchPhase.Ended); break; } break;
                default: { var x = s.Shots.FirstOrDefault(q => !q.Bomb && !q.Back && q.T > .55); if (x != null && n % G(.12) == 0) { var p = app.Arena.ShotPx(x); a = p + new Vector2(-150, -40); b = p + new Vector2(150, 40); busy = 0; } break; }
            }
            Frame(); if (_vid) Vid(); else if (_out != null) { if (n == 175) Shot(k + "_2el"); if (!mid && s.Clock > 6) { mid = true; Shot(k + "_3orta"); } if (!late && s.Clock > 14) { late = true; Shot(k + "_4son"); } } if (++n > 60 * 150) throw new Exception("özel gün bitmedi: " + s.Kind);
        }
        for (int i = 0; i < 9; i++) Touch(1, b, TouchPhase.Canceled); int c0 = app.Progress.Coins, f0 = app.Progress.Floor; Wait(170); if (!app.Hud.PanelOpen || app.Progress.Floor == f0 && app.Progress.Coins <= c0) throw new Exception("özel gün sonucu yok"); if (_out != null && !_vid) Shot(k + "_5sonuc"); _spLog += $" {s.Kind}:{s.Medal}"; if (!app.Daily && Specials == 1 && !_vid) { int d0 = app.Progress.Specials; if (!Watch(app, "Bir daha oyna")) throw new Exception("tekrar düğmesi yok"); if (app.Special == null || app.Special.Over || app.Progress.Specials != d0) throw new Exception("tekrar açılmadı"); SpecialDay(app); return; } Click("Devam", 2); Frame(); if (app.Special != null && Dailies == dl) throw new Exception("özel gün sonrası gün açılmadı"); dl = Dailies;
    }
    private static bool _vid; private static int _vf; private static void Vid() { if (_vf++ % 180 == 0) Shot($"v{_vf / 60:000}"); }

    // ---- arayüz yerleşimi (uGUI kuralı) ----
    private struct Rt { public Vector2 Min, Size; public float Sc; }
    private static Rt Solve(RectTransform r)
    {
        var cv = r.GetComponent<Canvas>(); if (cv != null) { float s = cv.scaleFactor; return new Rt { Min = default, Size = new Vector2(Screen.width / s, Screen.height / s), Sc = s }; }
        var p = Solve((RectTransform)r.parent); var size = new Vector2(p.Size.x * (r.anchorMax.x - r.anchorMin.x) + r.sizeDelta.x, p.Size.y * (r.anchorMax.y - r.anchorMin.y) + r.sizeDelta.y);
        float ax = p.Size.x * (r.anchorMin.x + (r.anchorMax.x - r.anchorMin.x) * r.pivot.x), ay = p.Size.y * (r.anchorMin.y + (r.anchorMax.y - r.anchorMin.y) * r.pivot.y); return new Rt { Min = p.Min + new Vector2(ax + r.anchoredPosition.x - size.x * r.pivot.x, ay + r.anchoredPosition.y - size.y * r.pivot.y), Size = size, Sc = p.Sc };
    }
    private static Vector2 Center(RectTransform r) { var q = Solve(r); return (q.Min + q.Size * .5f) * q.Sc; }
    private static Button Hit(Vector2 p) { Button best = null; foreach (var b in Object.All.OfType<Button>().ToArray()) { if (!b.gameObject.activeInHierarchy) continue; var q = Solve((RectTransform)b.transform); if (p.x >= q.Min.x * q.Sc && p.y >= q.Min.y * q.Sc && p.x <= (q.Min.x + q.Size.x) * q.Sc && p.y <= (q.Min.y + q.Size.y) * q.Sc) best = b; } return best; }

    // ---- sahne dökümü ----
    private static string F(float f) => float.IsNaN(f) ? throw new Exception("NaN") : f.ToString("0.####", CultureInfo.InvariantCulture); private static string C(Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}]";
    private static void Shot(string name)
    {
        var b = new StringBuilder("{"); var cam = Object.FindObjectOfType<Camera>(); var t = cam.transform; Vector3 p = t.position, f = t.rotation * Vector3.forward; b.Append($"\"w\":{Screen.width},\"h\":{Screen.height},\"cam\":[{F(p.x)},{F(p.y)},{F(p.z)},{F(p.x + f.x)},{F(p.y + f.y)},{F(p.z + f.z)},{F(cam.fieldOfView)}],\"bg\":{C(cam.backgroundColor)},");
        var l = Object.FindObjectOfType<Light>(); var ld = l.transform.rotation * Vector3.forward; b.Append($"\"light\":[{F(ld.x)},{F(ld.y)},{F(ld.z)}],\"lc\":{C(l.color)},\"li\":{F(l.intensity)},\"time\":{F(_t)},"); var meshes = new Dictionary<int, Mesh>(); var mats = new Dictionary<int, Material>(); b.Append("\"draw\":[");
        foreach (var r in Object.All.OfType<MeshRenderer>().ToArray()) { if (!r.gameObject.activeInHierarchy) continue; var m = r.GetComponent<MeshFilter>().sharedMesh; meshes[m.Id] = m; mats[r.sharedMaterial.Id] = r.sharedMaterial; var w = r.transform.localToWorldMatrix.M; b.Append($"[{m.Id},{r.sharedMaterial.Id},{(r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On ? 1 : 0)},{F(w.M11)},{F(w.M12)},{F(w.M13)},0,{F(w.M21)},{F(w.M22)},{F(w.M23)},0,{F(w.M31)},{F(w.M32)},{F(w.M33)},0,{F(w.M41)},{F(w.M42)},{F(w.M43)},1],"); }
        b.Length--; b.Append("],\"mesh\":{"); foreach (var m in meshes.Values) { b.Append($"\"{m.Id}\":{{\"p\":["); foreach (var v in m.vertices) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(','); b.Length--; if (m.normals != null) { b.Append("],\"n\":["); foreach (var v in m.normals) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(',').Append(F(v.z)).Append(','); b.Length--; } if (m.colors != null) { b.Append("],\"c\":["); foreach (var v in m.colors) b.Append(F(v.r)).Append(',').Append(F(v.g)).Append(',').Append(F(v.b)).Append(',').Append(F(v.a)).Append(','); b.Length--; } if (m.uv != null) { b.Append("],\"u\":["); foreach (var v in m.uv) b.Append(F(v.x)).Append(',').Append(F(v.y)).Append(','); b.Length--; } b.Append("],\"t\":[").Append(string.Join(",", m.triangles)).Append("]},"); }
        b.Length--; b.Append("},\"mat\":{"); foreach (var m in mats.Values) { b.Append($"\"{m.Id}\":{{\"s\":\"{m.shader.name}\",\"q\":{m.renderQueue},\"tex\":{(m.mainTexture ? 1 : 0)}"); foreach (var e in m.P) b.Append($",\"{e.Key}\":").Append(e.Value is Color c ? C(c) : e.Value is Vector4 v ? $"[{F(v.x)},{F(v.y)},{F(v.z)},{F(v.w)}]" : F((float)e.Value)); b.Append("},"); }
        b.Length--; b.Append("},\"ui\":["); var root = Object.All.OfType<Canvas>().First().transform; Ui(b, root); if (b[b.Length - 1] == ',') b.Length--; b.Append("]}"); File.WriteAllText(Path.Combine(_out, $"{_shot++:00}_{name}.json"), b.ToString());
    }
    private static void Ui(StringBuilder b, Transform t)
    {
        foreach (var k in Enumerable.Range(0, t.childCount).Select(t.GetChild)) { if (!k.gameObject.activeSelf) continue; var r = (RectTransform)k; var g = k.GetComponent<Graphic>(); var par = Solve((RectTransform)t); var q = Solve(r); var eul = 2 * MathF.Atan2(k.localRotation.z, k.localRotation.w); b.Append($"{{\"x\":{F(q.Min.x - par.Min.x)},\"y\":{F(par.Size.y - (q.Min.y - par.Min.y) - q.Size.y)},\"w\":{F(q.Size.x)},\"h\":{F(q.Size.y)},\"px\":{F(r.pivot.x)},\"py\":{F(1 - r.pivot.y)},\"rot\":{F(-eul)},\"sx\":{F(k.localScale.x)},\"sy\":{F(k.localScale.y)},\"z\":{F(q.Sc)}");
            if (g is Image i) b.Append($",\"c\":{C(i.color)},\"r\":{F(i.sprite ? 32 / i.pixelsPerUnitMultiplier : 0)}"); if (g is RawImage ri) b.Append($",\"img\":\"{ri.texture.name}\",\"c\":{C(ri.color)}"); if (g is Text x) b.Append($",\"t\":{System.Text.Json.JsonSerializer.Serialize(x.text)},\"fs\":{x.fontSize},\"al\":{(int)x.alignment},\"c\":{C(x.color)},\"f\":\"{x.font.name}\",\"wrap\":{(x.horizontalOverflow == HorizontalWrapMode.Wrap ? 1 : 0)},\"ol\":{(k.GetComponent<Outline>() ? 1 : 0)}"); b.Append(",\"k\":["); Ui(b, k); if (b[b.Length - 1] == ',') b.Length--; b.Append("]},"); }
    }
}
