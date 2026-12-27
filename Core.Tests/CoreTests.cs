using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevMutfak.Balance;

namespace DevMutfak.Core.Tests
{
    public static class PrototypeVectors
    {
        private static readonly Dictionary<string, object> V = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data/vectors.json")));
        private static IEnumerable<Dictionary<string, object>> L(string k) => ((List<object>)V[k]).Cast<Dictionary<string, object>>();
        private static int I(object o) => Convert.ToInt32(o); private static double D(object o) => Convert.ToDouble(o);
        private static void Near(double a, double b, double e, string m) => Assert.True(Math.Abs(a - b) <= e, $"{m}: beklenen {a}, gelen {b}");

        [Test] public static void Gunler_prototiple_ayni()
        {
            foreach (var d in L("days"))
            {
                int day = I(d["day"]); var age = (AgeBand)I(d["age"]); string m = $"gün {day} yaş {age}";
                Assert.Equal(I(d["price"]), Config.Price(day), m + " fiyat"); Assert.Equal(I(d["demand"]), Config.Demand(day, age), m + " müşteri");
                Assert.True(Config.Goal(day, age) <= I(d["goal"]), m + " hedef prototipten zor olamaz"); Assert.Equal((string)d["kind"], Config.Kind(day).ToString().ToLowerInvariant(), m + " tür");
                Assert.Equal(string.Join(",", ((List<object>)d["foods"]).Select(I)), string.Join(",", Config.DayFoods(day)), m + " meyveler");
                Assert.Equal(I(d["feast"]), Config.FeastNeed(day, age), m + " ziyafet"); Assert.Equal(I(d["eats"]), Config.FeastEats(day, age), m + " dev payı");
            }
        }
        [Test] public static void Seviyeler_prototiple_ayni()
        {
            foreach (var d in L("levels"))
            {
                int f = I(d["floor"]), l = I(d["level"]); string m = $"kat {f} seviye {l}";
                Assert.Equal(I(d["cost"]), Config.Cost(l, f), m + " fiyat"); Assert.Equal(I(d["stars"]), Config.StarsForLevel(l, f), m + " yıldız");
                Assert.Equal(I(d["blades"]), Config.Blades(l), m); Assert.Equal(I(d["cookN"]), Config.CookTaps(l), m); Assert.Equal(I(d["fillN"]), Config.FillTaps(l), m);
                Near(D(d["burst"]), Config.BurstVolume(l), 1e-5, m); Near(D(d["cook"]), Config.CookSeconds(l), 1e-5, m); Near(D(d["serve"]), Config.ServeSeconds(l), 1e-5, m);
            }
        }
        [Test] public static void Kesim_prototiple_ayni_hacmi_verir()
        {
            var fruit = Slicer.Fruit(); double v0 = fruit.Volume; Near(D(V["volume"]), v0, 1e-9, "gövde hacmi");
            foreach (List<object> seq in (List<object>)V["slices"])
            {
                var b = fruit; foreach (Dictionary<string, object> c in seq)
                {
                    var n = ((List<object>)c["n"]).Select(D).ToArray(); bool ok = Slicer.Split(b, new Vec3(n[0], n[1], n[2]), D(c["d"]), out var lo, out var hi);
                    if (c.ContainsKey("miss")) { Assert.False(ok); continue; }
                    Assert.True(ok); Near(D(c["lo"]), lo.Volume / v0, 1e-6, "alt parça"); Near(D(c["hi"]), hi.Volume / v0, 1e-6, "üst parça");
                    b = I(c["keep"]) == 0 ? lo : hi;
                }
            }
        }
    }

    public static class Rules
    {
        private static Progress P(int stars = 0, int days = 0) { var p = new Progress { Age = AgeBand.Adult }; for (int i = 0; i < days; i++) p.Stars[0][i] = stars; foreach (var k in DaySim.RuleKeys) p.Taught.Add(k); return p; }
        private static DaySim Run(DaySim d, double sec, Action each = null) { for (double t = 0; t < sec && !d.Over; t += 1 / 60.0) { d.Step(1 / 60.0); each?.Invoke(); } return d; }

        [Test] public static void Kesilen_hacim_kaybolmaz()
        {
            var r = new Rng(5); var L = new List<Body> { Slicer.Fruit() }; double v = L[0].Volume;
            for (int i = 0; i < 6; i++) { var n = new Vec3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)).Normalized; var o = new List<Body>(); foreach (var b in L) if (Slicer.Split(b, n, r.Range(-.4, .4), out var a, out var c)) { o.Add(a); o.Add(c); } else o.Add(b); L = o; }
            Assert.True(L.Count > 8); Assert.True(Math.Abs(L.Sum(b => b.Volume) - v) < 1e-6 * v, "toplam hacim değişti");
        }
        [Test] public static void Yas_sorusu_kucuk_yasi_varsayar()
        {
            var p = new Progress(); p.SetBirthYear(2013, 2026); Assert.Equal(AgeBand.Under13, p.Band); p.SetBirthYear(2012, 2026); Assert.Equal(AgeBand.Teen, p.Band);
            p.SetBirthYear(2008, 2026); Assert.Equal(AgeBand.Teen, p.Band); p.SetBirthYear(2007, 2026); Assert.Equal(AgeBand.Adult, p.Band);
        }
        // ---------- 1.1: lig, kupa, dost büyütme, yeni kurallar ----------
        [Test] public static void Lig_haftasi_acilir_biter_ve_ilk_iki_yukselir()
        {
            var p = P(1, 5); Assert.True(p.RollWeek("20260102") == null); Assert.Equal("20260109", p.WeekEnd);
            Assert.True(p.RollWeek("20260108") == null); p.League[0] = 90; int c = p.Coins; var r = p.RollWeek("20260113"); Assert.True(r != null && r.Rank == 1 && r.Promoted && p.Coins > c); Assert.Equal(1, p.Tier); Assert.Equal(1, p.Treats); Assert.Equal(0, p.League[0]); Assert.Equal("20260113", p.WeekStart);
            Assert.True(p.RollWeek("20260301") == null, "oynanmayan haftanın raporu yok"); Assert.Equal(1, p.Tier, "düşme yok"); p.League[0] = 3; r = p.RollWeek("20260309"); Assert.False(r.Promoted, "3 puan yetmez"); Assert.Equal(1, p.Tier); Assert.True(r.Coins > 0, "herkese ödül"); var e = p.WeekEnd; p.RollWeek("20260308"); Assert.Equal(e, p.WeekEnd, "saat geri alınınca hafta değişmez"); p.Tier = 4; p.League[0] = 200; r = p.RollWeek("20260401"); Assert.False(r.Promoted); Assert.Equal(4, p.Tier);
        }
        [Test] public static void Rakip_puani_gunle_artar_ve_ayni_kalir()
        {
            for (int t = 0; t < 5; t++) foreach (var a in new[] { AgeBand.Under13, AgeBand.Adult }) { var p = P(1, 5); p.Age = a; p.Tier = t; p.RollWeek("20260105"); int[] was = null; for (int d = 5; d < 12; d++) { string k = "202601" + d.ToString("00"); var q = p.Table(k); Assert.True(q.SequenceEqual(p.Table(k))); if (was != null) for (int i = 1; i < 6; i++) Assert.True(q[i] >= was[i]); was = q; } var top = was.Skip(1).OrderByDescending(x => x).ToArray(); Assert.True(Math.Abs(top[1] - Progress.LineOf(t, a)) <= 1.5, $"terfi çizgisi {top[1]}"); p.League[0] = top[1]; Assert.Equal(0, p.WinsToTop("20260111")); Assert.Equal(2, p.Rank("20260111")); p.League[0] = top[1] - 4; Assert.Equal(2, p.WinsToTop("20260111")); }
        }
        [Test] public static void Rakipler_enseden_izler_ve_gecince_haber_verir()
        {
            var p = P(1, 5); p.RollWeek("20260105"); p.NewDay("20260105"); int ahead = 0, close = 0; for (int i = 0; i < 12; i++) { p.Finish(new DayResult { Day = 3, Won = true, Stars = 1, Score = 10, Rival = 8, Sales = 50 }); if (i < 1) continue; var (w, g) = p.Nearest("20260105"); Assert.True(g >= -3 && g <= 3, $"fark {g}"); if (g > 0) ahead++; close++; Assert.True(p.Rank("20260105") <= 2, "en çok bir rakip geçer"); } Assert.True(ahead >= 3 && ahead < close);
            p.RankSeen = 0; Assert.Equal(-1, p.Overtaken("20260105")); int k = -1; for (int d = 6; d < 12 && k < 0; d++) k = p.Overtaken("202601" + d.ToString("00")); Assert.True(k > 0, "oynamayan geçilir");
        }
        [Test] public static void Sapka_ilk_kupayla_bedava_gelir() { var p = P(); Assert.Equal(1, p.WearMax); p.Cups[0] = 1; Assert.Equal(2, p.WearMax); p.Grant(Item.PetWear); Assert.Equal(Progress.WearKinds, p.WearMax); }
        [Test] public static void Ilk_gun_iki_galibiyet_kupayi_acar()
        { for (int t = 0; t < 7; t++) { var p = P(1, 5); string d = "202601" + (5 + t).ToString("00"); p.RollWeek(d); Assert.Equal(CupState.Locked, p.CupNow(d)); p.League[0] = 6; Assert.Equal(CupState.Open, p.CupNow(d), d); } var y = P(1, 2); y.RollWeek("20260105"); y.League[0] = 30; Assert.Equal(CupState.Locked, y.CupNow("20260105"), "kupa 5. günden önce açılmaz"); }
        [Test] public static void Kupa_uc_mac_kaybeden_ayni_turdan_doner()
        {
            var p = P(1, 6); string d = "20260105"; p.RollWeek(d); p.League[0] = 60; Assert.Equal(CupState.Open, p.CupNow(d)); var win = new DayResult { Won = true }; var lose = new DayResult(); Assert.False(p.FinishCup(win, d)); Assert.Equal(1, p.CupRound); p.FinishCup(lose, d); Assert.Equal(CupState.Tomorrow, p.CupNow(d)); Assert.Equal(1, p.CupRound); Assert.True(p.CupAgain(d)); p.CupRetry(d); Assert.Equal(CupState.Open, p.CupNow(d)); p.FinishCup(lose, d); Assert.False(p.CupAgain(d), "günde bir reklam"); Assert.Equal(CupState.Open, p.CupNow("20260106"));
            int c = p.Coins, t = p.Treats; p.FinishCup(win, d); Assert.True(p.FinishCup(win, d)); Assert.Equal(CupState.Won, p.CupNow(d)); Assert.Equal(1, p.Cups[0]); Assert.True(p.Coins > c && p.Treats == t + 2); var r = p.RollWeek("20260112"); Assert.True(r.Won && r.Promoted); for (int k = 0; k < 5; k++) { p.Tier = k; Assert.Equal(3, new[] { p.CupFoe(0), p.CupFoe(1), p.CupFoe(2) }.Distinct().Count()); }
        }
        [Test] public static void Kupa_maci_gunun_kaydina_dokunmaz()
        { for (int c = 0; c < 3; c++) { var p = P(1, 6); p.RollWeek("20260105"); int st = p.StarSum(0); var d = new DaySim(p, p.CupLevel, 5, c); Assert.Equal(c, d.Cup); var r = new Rng(3); Bot.PlayDay(d, Player.All[0], r, p); Assert.True(d.Over && !d.OfferExtra); Assert.Equal(st, p.StarSum(0)); Assert.True(d.Result.Score > 5 && d.Rival > 5, $"{d.Result.Score}-{d.Rival}"); } }
        [Test] public static void Lig_kaydi_geri_gelir_ve_eski_kayit_acilir()
        {
            var p = P(2, 6); p.RollWeek("20260105"); p.Tier = 3; p.League[0] = 12; p.CupIn = true; p.CupRound = 1; p.CupDay = "20260106"; p.Cups[2] = 4; p.Treats = 3; p.Pets = 5; p.Fed[0] = 4; p.Wears[2] = 2; p.Taught.Add("own-cupknife"); p.KnifeSkin = 2; var q = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.Equal(MiniJson.Serialize(p.ToJson()), MiniJson.Serialize(q.ToJson())); Assert.Equal(2, q.PetStage(0));
            var old = p.ToJson(); foreach (var k in new[] { "lgT", "lgS", "lgE", "cuR", "cups", "fed", "knf", "trt" }) old.Remove(k); old["league"] = new List<object> { 90L, 80L, 70L, 60L, 50L, 40L }; old["taught"] = new List<object> { "own-skin" }; var o = Progress.FromJson(old); Assert.Equal("", o.WeekEnd); Assert.Equal(1, o.KnifeSkin, "ejder bıçağı takılı kalır"); o.RollWeek("20260105"); Assert.Equal(0, o.League[0]);
        }
        [Test] public static void Dost_mamayla_buyur()
        { var p = P(); p.Pets = 1; Assert.False(p.Feed(0)); p.Treats = 9; Assert.False(p.Feed(3), "olmayan dost yemez"); Assert.False(p.Feed(0)); Assert.True(p.Feed(0)); Assert.Equal(2, p.PetStage(0)); p.Feed(0); p.Feed(0); Assert.True(p.Feed(0)); Assert.Equal(3, p.PetStage(0)); Assert.False(p.Feed(0)); Assert.Equal(4, p.Treats); var w = new DayResult { Won = true }; Assert.False(p.TryTreat(w, "20260105"), "yumurtalar bitmeden günlük mama yok"); p.Pets = 255; Assert.True(p.TryTreat(w, "20260105")); Assert.False(p.TryTreat(w, "20260105")); Assert.True(p.TryTreat(w, "20260106")); }
        private static (DaySim, Progress) Twisted(int day, AgeBand a = AgeBand.Adult) { var p = P(2, day - 1); p.SceneFrom = 1; p.Age = a; return (new DaySim(p, day, 7), p); }
        [Test] public static void Buz_kesilmez_ovulunca_erir()
        {
            var (d, _) = Twisted(8); Assert.True(d.Plan.Any(s => s.Var == Variant.Ice)); int seen = 0; bool open = false; for (int i = 0; i < 60 * 60 && !d.Over; i++) { d.Step(1 / 60.0); if (d.OfferExtra) break; if (d.CutNow && d.Twist == Twist.Ice && d.Landed) { seen++; int c = d.Cuts; Assert.False(d.Cut(new Vec3(0, 1, 0), 0)); Assert.Equal(c, d.Cuts); d.Rub(.3); if (d.Twist == Twist.None) { open = true; Assert.True(d.Events.Any(e => e.Type == Ev.IceOpen)); } } else if (d.CutNow && i % 20 == 0) d.Cut(new Vec3(0, 1, 0), 0); d.Events.Clear(); } Assert.True(seen > 0 && open);
        }
        [Test] public static void Maymun_yakalanmazsa_meyveyi_kapar_yakalanirsa_kacar()
        {
            var (d, _) = Twisted(7); bool stole = false; for (int i = 0; i < 60 * 14; i++) { d.Step(1 / 60.0); stole |= d.Events.Any(e => e.Type == Ev.MonkeyStole); d.Events.Clear(); } Assert.True(stole);
            (d, _) = Twisted(7); int hit = 0; stole = false; for (int i = 0; i < 60 * 14; i++) { d.Step(1 / 60.0); if (d.Monkey > .5 && d.Monkey < 1) { int s = d.Score; Assert.True(d.HitMonkey()); Assert.Equal(s + 2, d.Score); hit++; } stole |= d.Events.Any(e => e.Type == Ev.MonkeyStole); d.Events.Clear(); } Assert.True(hit >= 2 && !stole, $"{hit}");
        }
        [Test] public static void Gece_her_meyvede_cizgi_parlar_ve_doner()
        { var (d, _) = Twisted(9); int lit = 0; double a = 0; for (int i = 0; i < 60 * 80 && !d.Over; i++) { d.Step(1 / 60.0); if (d.OfferExtra) break; d.Events.Clear(); if (d.Mini == null && d.On == SceneKind.Cut && d.CutNow && d.Landed && d.FoodKind != Config.GoldenFood && d.Cuts == 0 && d.FoodOn) { Assert.True(d.GuideAngle != null); if (lit++ == 0) a = d.GuideAngle.Value; if (lit == 40) Assert.True(Math.Abs(d.GuideAngle.Value - a) > .05); } } Assert.True(lit > 40); }
        [Test] public static void Altin_getiren_dost_gercekten_getirir()
        { var p = P(2, 3); p.SceneFrom = 1; p.Pets = 2; var d = new DaySim(p, 1, 3); for (int i = 0; i < 200 && !d.FoodOn; i++) d.Step(1 / 60.0); Assert.Equal(Config.GoldenFood, d.FoodKind); }

        [Test] public static void Dev_gununu_kazanan_hep_ilerler()
        { var p = P(1, 9); Assert.Equal(10, p.NextDay.Value); Assert.False(p.FloorOpen(1)); p.Stars[0][9] = 1; Assert.True(p.FloorOpen(1)); Assert.Equal(11, p.NextDay.Value); }
        [Test] public static void Sahil_yildizla_kurulur()
        { var p = P(); Assert.Equal(0, p.Built(0)); Assert.Equal(1, p.NextBuildIn(0)); p.Stars[0][0] = 3; Assert.Equal(2, p.Built(0)); Assert.Equal(2, p.NextBuildIn(0)); Assert.Equal(1, p.FriendCount(0)); for (int i = 0; i < 10; i++) p.Stars[0][i] = 3; Assert.Equal(10, p.Built(0)); Assert.Equal(0, p.NextBuildIn(0)); Assert.Equal(6, p.FriendCount(0)); }
        [Test] public static void Rakibi_gecen_kazanir_gecemeyen_kaybeder()
        {
            var d = new DaySim(P(1, 1), 2, 5); Run(d, 80, () => { if (d.OfferExtra) d.AnswerExtra(false); }); Assert.True(d.Over && !d.Result.Won && d.Result.Rival > d.Result.Served, "hiç oynamayan kaybetmeli");
            var p = P(2, 6); int won = 0; for (ulong s = 1; s < 9; s++) { var q = new DaySim(p, 4, s); Bot.PlayDay(q, Player.All[0], new Rng(s), p); if (q.Result.Won) won++; Assert.Equal(q.Result.Won, q.Result.Score > q.Result.Rival); } Assert.True(won >= 5, "hızlı oyuncu kazanmalı: " + won);
        }
        [Test] public static void Hirsiz_calar_vurulunca_duser()
        {
            var p = P(1, 4); Assert.Equal(Mission.Thief, Config.MissionOf(4)); DaySim G(bool hit) { var d = new DaySim(P(1, 3), 4, 6); Run(d, 40, () => { d.Hone(); d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.05); if (hit && d.Thief > .5) d.HitThief(); }); return d; }
            var a = G(false); Assert.True(a.Events.Any(e => e.Type == Ev.ThiefStole)); var b = G(true); Assert.True(b.Events.Any(e => e.Type == Ev.ThiefHit)); Assert.False(b.Events.Any(e => e.Type == Ev.ThiefStole));
        }
        [Test] public static void Tacli_musteri_uc_bardak_icer()
        { Assert.Equal(Mission.Vip, Config.MissionOf(7)); var d = new DaySim(P(1, 6), 7, 6); int sip = 0; Run(d, 50, () => { d.Hone(); d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.05); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); }); sip = d.Events.Count(e => e.Type == Ev.VipSip); Assert.True(sip >= 2 && sip % 2 == 0 || sip > 2, "yudum " + sip); }
        [Test] public static void Huylu_meyveler()
        {
            var seen = new HashSet<Ev>(); var n = new Vec3(.3, 1, .2); foreach (int day in new[] { 4, 6, 7 }) { var d = new DaySim(P(1, day - 1), day, 11); Run(d, 50, () => { d.Hone(); if (d.Twist != Twist.Bomb || day != 4) d.Cut(n, 0); }); foreach (var e in d.Events) seen.Add(e.Type); }
            foreach (var e in new[] { Ev.ShellHit, Ev.ShellOpen, Ev.Boom, Ev.BombGone, Ev.PinataHit, Ev.PinataBurst }) Assert.True(seen.Contains(e), e + " olmadı");
        }
        [Test] public static void Rakip_cildirir_son_saniyeler_iki_sayar()
        { var p = P(2, 6); p = P(2, 0); var d = new DaySim(p, 2 + 0, 4); d = null; foreach (int q in new[] { 10 }) { p = P(1, q - 1); d = new DaySim(p, q, 4); } var evs = new List<Ev>(); int before = -1; Run(d, 80, () => { foreach (var e in d.Events) evs.Add(e.Type); d.Events.Clear(); if (d.OfferExtra) d.AnswerExtra(false); d.Hone(); if (d.Twist != Twist.Bomb) d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.05); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); if (d.FinalRush && before < 0) before = d.Result.Score - d.Result.Served; }); Assert.True(evs.Contains(Ev.BombSent) && evs.Contains(Ev.Spell) && evs.Contains(Ev.Final)); Assert.True(d.Result.Score > d.Result.Served); }
        [Test] public static void Guc_kartlari_ise_yarar()
        {
            for (int day = 2; day < 40; day++) for (int k = 0; k < 6; k++) { var (a, b) = Config.PerksOf(day, k); Assert.True(a != b && a != Perk.None && b != Perk.None); }
            int Score(Perk pk) { int sum = 0; for (ulong q = 1; q < 7; q++) { var d = new DaySim(P(1, 6), 7, q) { Perk = pk }; Run(d, 80, () => { if (d.OfferExtra) d.AnswerExtra(false); d.Hone(); if (d.Twist != Twist.Bomb) d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.04); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); }); sum += d.Result.Sales; } return sum; }
            int n = Score(Perk.None); foreach (var pk in new[] { Perk.Big, Perk.Gold, Perk.Giant }) Assert.True(Score(pk) > n * .97, pk + " zarar ettiriyor");
        }
        [Test] public static void Reklam_kurallari()
        {
            var w = new DayResult { Day = 8, Won = true }; var l = new DayResult { Day = 8 }; var kid = new Progress(); int kn = 0; for (int i = 0; i < 9; i++) if (kid.BetweenDue(w, false)) kn++; Assert.Equal(2, kn);
            var p = new Progress { Age = AgeBand.Adult }; int n = 0; for (int i = 0; i < 9; i++) { Assert.False(p.BetweenDue(l, false)); if (p.BetweenDue(w, false)) n++; } Assert.Equal(4, n); Assert.False(p.BetweenDue(new DayResult { Day = 3, Won = true }, false), "ilk üç bölümde yok"); p.Taught.Add("own-noads"); for (int i = 0; i < 9; i++) Assert.False(p.BetweenDue(w, false));
            for (int i = 0; i < 10; i++) { Assert.True(kid.CanAd("5")); kid.SawAd(AdPlace.Double, "5"); } Assert.False(kid.CanAd("5")); var q = SaveCodec.Decode(SaveCodec.Encode(kid)); Assert.Equal(10, q.AdSeen[0]); Assert.False(q.CanAd("5")); Assert.True(kid.CanAd("6"));
        }
        [Test] public static void Teklif_ihtiyac_aninda_ve_cocuga_yalniz_kalici_urun()
        {
            var lost = new DayResult { Day = 7 }; var win = new DayResult { Day = 7, Won = true }; var p = P(2, 6); p.Age = AgeBand.Adult; p.Tools[0] = 1; Assert.True(p.OfferFor(new DayResult { Day = 6, Won = true }) == null, "ihtiyaç yokken teklif yok"); Assert.True(p.OfferFor(win) == Item.Costume, "rakibi yenince kostümü"); p.OfferDay = 0;
            int k0 = p.Tools[0], k1 = p.Tools[1]; p.Tools[0] = p.Tools[1] = 0; Assert.True(p.OfferFor(win) == Item.Bag, "güç bitince"); p.Tools[0] = k0; p.Tools[1] = k1; Assert.True(p.OfferFor(win) == null, "iki akşam üst üste teklif çıkmaz"); p.OfferDay = 0; int t = p.Tools[0]; p.Grant(Item.Bag); Assert.Equal(t + Config.BagTools, p.Tools[0]);
            p.Piggy = Config.PiggyCap(0); p.OfferDay = 0; Assert.True(p.OfferFor(new DayResult { Day = 6, Won = true }) == Item.Piggy); int c = p.Coins; p.Grant(Item.Piggy); Assert.Equal(c + Config.PiggyCap(0), p.Coins); Assert.Equal(0, p.Piggy);
            var kid = P(2, 6); kid.Age = AgeBand.Under13; kid.FailDay = 7; kid.FailCount = 3; kid.Piggy = Config.PiggyCap(0); for (int i = 0; i < 20; i++) { kid.Tools[0] = kid.Tools[1] = i % 2; kid.NewBlade = i % 3 == 0; kid.OfferDay = 0; var o = kid.OfferFor(i % 2 == 0 ? win : lost); Assert.True(o == null || Progress.Forever(o.Value), "13 altına tüketilen ürün satılmaz"); }
        }
        [Test] public static void Ozel_gun_takvimi()
        {
            var p = new Progress(); Assert.False(p.SpecialDue); p.Stars[0][0] = 1; Assert.False(p.SpecialDue); p.Stars[0][1] = 1; Assert.True(p.SpecialDue); var s = new SpecialSim(0, AgeBand.Under13, 1); int c = p.Coins; p.FinishSpecial(s, false, out var u); Assert.True(u == Blade.Chain && p.Blade == Blade.Chain && p.Coins > c); Assert.False(p.SpecialDue); Assert.True(p.HasBlade(Blade.Chain) && !p.HasBlade(Blade.Boomerang));
            p.FinishSpecial(s, true, out u); Assert.True(u == null && p.Specials == 1); var q = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.True(q.Specials == 1 && q.Blade == Blade.Chain); for (int i = 0; i < 10; i++) Assert.True(SpecialSim.KindOf(i) == (Special)(i % 5));
        }
        private static void Go(SpecialSim s, Action act, double max = 90) { for (double t = 0; t < max && !s.Over; t += 1 / 60.0) { act(); s.Step(1 / 60.0); } Assert.True(s.Over, s.Kind + " bitmedi"); }
        [Test] public static void Ozel_gunler_iyi_oyuncuya_uc_madalya_bos_durana_sifir()
        {
            foreach (var band in new[] { AgeBand.Under13, AgeBand.Adult }) for (int n = 0; n < 10; n++)
            {
                var idle = new SpecialSim(n, band, 7); if (idle.Kind != Special.FewCuts && idle.Kind != Special.Throw) { Go(idle, () => { }); Assert.Equal(0, idle.Medal); }
                var s = new SpecialSim(n, band, 9); double wait = 0; Go(s, () =>
                {
                    wait -= 1 / 60.0; switch (s.Kind)
                    {
                        case Special.Giant: if (wait <= 0) { wait = .35; s.Swipe(s.WeakAngle); } break;
                        case Special.Throw: if (s.CanThrow) { var c = s.Catchers.FirstOrDefault(x => !x.Rival && x.WalkIn <= 0 && s.InAir.Count == 0); if (c != null) { double x = s.XAt(c, SpecialSim.Flight); s.Throw(x, c.Z); } } break;
                        case Special.FewCuts: if (s.Pause <= 0) { int cuts = SpecialSim.Rounds[Math.Min(s.Tier, 1)][s.Round].cuts, k = cuts - s.CutsLeft; double a = Math.PI * k / cuts + .3; s.Slice(new Vec3(Math.Cos(a), Math.Sin(a), 0), cuts > 2 ? (k % 2 == 0 ? .28 : -.2) + k * .03 : 0); } break;
                        case Special.Dance: foreach (var b in s.Beats) if (!b.Done && Math.Abs(b.At - s.Clock) < .03) { s.Tap(); break; } break;
                        default: foreach (var q in s.Shots.ToArray()) if (!q.Bomb && !q.Back && q.T > .6) s.Strike(q); break;
                    }
                }); Assert.True(s.Medal == 3, $"{s.Kind} {band} kademe {s.Tier}: madalya {s.Medal}, puan {s.Score}");
            }
        }
        [Test] public static void Eski_surumde_gun_10da_kalan_kayit_devam_eder()
        {
            var p = new Progress { Coins = 996, Age = AgeBand.Adult }; for (int i = 0; i < 10; i++) p.Stars[0][i] = i < 8 ? 2 : 1; p.Levels[0] = new[] { 6, 6, 4 }; p = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.Equal(18, p.StarSum(0)); Assert.True(p.NextDay == 11 && p.SpecialDue); var d = new DaySim(p, 11, 1); Assert.True(p.Floor == 1 && p.Cost(Station.Knife) <= 200, "yeni adada ucuz başlar: " + p.Cost(Station.Knife));
        }
        // ---------- sahneli gün ----------
        private static DaySim Staged(int k, out Progress p, AgeBand age = AgeBand.Adult, int from = 11) { p = new Progress { Age = age, SceneFrom = from }; if (from > 1) for (int i = 0; i < 10; i++) p.Stars[0][i] = 2; return new DaySim(p, from + k, 5); }
        private static void Until(DaySim d, SceneKind k) { for (int i = 0; i < 9000 && !d.Over && (d.On != k || d.Swapping); i++) { d.Step(1 / 60.0); if (d.OfferExtra) d.AnswerExtra(false); } Assert.True(d.On == k && !d.Over, k + " sahnesi gelmedi"); }
        [Test] public static void Butun_gunler_sahneli_ve_plan_art_arda_tekrar_etmez()
        {
            string prev = ""; for (int d = 1; d <= Config.TotalDays; d++) { var a = Scenes.For(d, 1); Assert.True(a != null && a.Length == 4 && a[3].Kind == SceneKind.Final, "gün " + d); string k = string.Join(",", a.Select(x => x.Kind + "" + x.Var)); Assert.True(k != prev, "aynı plan art arda: " + d); prev = k; for (int i = 1; i < 4; i++) Assert.True(!(a[i].Kind == SceneKind.Final && a[i - 1].Kind == SceneKind.Serve && a[i - 1].Var == Variant.Plain), "iki savurma art arda"); }
            Assert.True(Scenes.For(3, 0) == null && Scenes.For(3, -1) == null); Assert.True(Scenes.For(10, 1).Any(x => x.Var == Variant.Boss)); Assert.True(Scenes.For(2, 12) != null, "eski günün tekrarı da sahneli"); var p = new Progress { SceneFrom = 12 }; Assert.Equal(12, SaveCodec.Decode(SaveCodec.Encode(p)).SceneFrom);
        }
        [Test] public static void Sahnede_yalniz_o_is_yapilir()
        {
            var d = Staged(0, out _); Until(d, SceneKind.Cut); Assert.False(d.StirPot(1)); Assert.Equal(0, d.Customers.Count); for (int i = 0; i < 90; i++) d.Step(1 / 60.0); Assert.True(d.Cut(new Vec3(0, 1, 0), 0), "kesim sahnesinde kesilir");
            Until(d, SceneKind.Cook); Assert.False(d.Cut(new Vec3(0, 1, 0), 0)); Assert.False(d.FoodOn); d.Step(1 / 60.0); d.StirPot(.1); Assert.True(d.CookBatch > 0 || d.Cups == 0); Until(d, SceneKind.Final); Assert.True(d.FinalRush); Assert.False(d.StirPot(1)); for (int i = 0; i < 60; i++) d.Step(1 / 60.0); Assert.False(d.FoodOn, "finalde kesim yok"); Assert.False(d.Cut(new Vec3(0, 1, 0), 0));
        }
        [Test] public static void Kesilen_su_finale_kadar_tasinir()
        {
            var d = Staged(0, out _); Until(d, SceneKind.Cut); var r = new Rng(3); int before = 0; while (d.On == SceneKind.Cut) { d.Step(1 / 60.0); if (d.StoneOn) d.Hone(); d.Cut(new Vec3(r.Range(-1, 1), 1, 0), r.Range(-.5, .5)); if (d.On == SceneKind.Cut) before = d.Cups; }
            Assert.True(before >= 8 && d.Cups >= before, $"kazana giren {before}, taşınan {d.Cups}"); int c = d.Cups; Until(d, SceneKind.Final); Assert.True(d.Glasses.Count >= c - 3, "bardaklar finale gelir"); Assert.True(d.Score >= before - 1, "her bardaklık su bir puan");
        }
        [Test] public static void Hic_dokunmayan_da_takilmaz()
        {
            for (int k = 0; k < 11; k++) { var d = Staged(k, out _, AgeBand.Under13); double t = 0; while (!d.Over && t < 120) { d.Step(1 / 60.0); t += 1 / 60.0; if (d.OfferExtra) d.AnswerExtra(false); } Assert.True(d.Over && t < 75, $"gün {k}: {t:0} sn"); Assert.False(d.Result.Won, "boş duran kazanamaz"); Assert.True(d.Glasses.Count >= 4, "finalde bardak vardır"); }
        }
        [Test] public static void Gelistirme_ise_yarar_ve_rakip_one_gecer()
        {
            double Win(Player b, bool buy, out int led) { int won = 0, all = 0, l = 0; for (int s = 1; s <= 10; s++) { var p = new Progress { Age = b.Age, SceneFrom = 1 }; var r = new Rng((ulong)s); for (int k = 1; k <= 18; k++) for (int t = 0; t < 6; t++) { var d = new DaySim(p, k, (ulong)(s * 500 + k * 10 + t)); bool behind = false; d.OnStep = () => behind |= d.Rival > d.Score; Bot.PlayDay(d, b, r, p); p.Finish(d.Result); Assert.True(d.Clock < 80, "gün uzun: " + d.Clock); if (t == 0) { all++; if (d.Result.Won) won++; if (behind) l++; } while (buy && p.Recommended is Station x && p.Buy(x)) { } if (d.Result.Won) break; if (t == 5) { var (dd, f) = Config.Locate(k); p.Stars[f][dd - 1] = 1; } } } led = 100 * l / all; return 100.0 * won / all; }
            double a = Win(Player.All[1], true, out int g), c = Win(Player.All[1], false, out _), kid = Win(Player.All[2], true, out _); Assert.True(a > 72 && a < 99, $"geliştiren %{a:0}"); Assert.True(a - c > 12, $"geliştiren %{a:0}, geliştirmeyen %{c:0}"); Assert.True(kid > 80, $"çocuk %{kid:0}"); Assert.True(g > 40, $"rakip günlerin %{g}'inde öne geçti");
        }
        [Test] public static void Finalde_kimse_bardaksiz_beklemez()
        {
            foreach (var b in Player.All.Take(3)) for (int k = 0; k < 5; k++) { var d = Staged(k, out var p, b.Age); double dry = 0, worst = 0; var r = new Rng(4); d.OnStep = () => { if (d.On == SceneKind.Final && !d.Swapping && d.Glasses.Count == 0 && d.Customers.All(c => c.Fill <= 0)) { dry += 1 / 30.0; worst = Math.Max(worst, dry); } else dry = 0; }; Bot.PlayDay(d, b, r, p); Assert.True(worst < 2.5, $"{b.Name} gün {k}: {worst:0.0} sn boş"); }
        }
        [Test] public static void Hazir_ziyafet_kendiliginden_gelir()
        {
            foreach (var age in new[] { AgeBand.Under13, AgeBand.Adult }) { var d = Staged(1, out var p, age); p.Feast = 999; bool came = false; double t = 0; while (!d.Over && t < 90) { d.Step(1 / 60.0); t += 1 / 60.0; came |= d.GiantHere; if (d.OfferExtra) d.AnswerExtra(false); } Assert.True(came, age + " ziyafet gelmedi"); }
        }
        [Test] public static void Inen_bombaya_carpan_kaydirma_patlatmaz()
        {
            var d = Staged(1, out var p); Until(d, SceneKind.Cut); for (int i = 0; i < 3000 && !(d.Twist == Twist.Bomb && d.Landed); i++) { d.Step(1 / 60.0); if (d.StoneOn) d.Hone(); if (d.Twist != Twist.Bomb && d.FoodOn && d.Landed) d.Cut(new Vec3(i % 3 - 1, 1, 0), i % 5 * .2 - .4); } Assert.True(d.Twist == Twist.Bomb, "bomba gelmedi"); d.Events.Clear(); d.Cut(new Vec3(0, 1, 0), 0); Assert.False(d.Events.Any(e => e.Type == Ev.Boom)); for (int i = 0; i < 40; i++) d.Step(1 / 60.0); d.Cut(new Vec3(0, 1, 0), 0); Assert.True(d.Events.Any(e => e.Type == Ev.Boom));
        }
        [Test] public static void Yumurta_ertesi_gun_catlar_gec_gelen_kaybetmez()
        {
            var p = new Progress(); var win = new DayResult { Day = 1, Won = true }; Assert.False(p.TryEgg(new DayResult { Day = 1 }, "20260101"), "kaybedene yumurta yok"); Assert.True(p.TryEgg(win, "20260101")); Assert.False(p.TryEgg(win, "20260101"), "günde bir"); Assert.False(p.EggReady("20260101")); p = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.True(p.EggReady("20260102") && p.EggReady("20260301"), "bekler"); Assert.False(p.TryEgg(win, "20260102"), "önce çatlamalı"); int e = p.Hatch(); Assert.True(p.HasPet(e) && p.PetTotal == 1 && !p.EggReady("20260103")); Assert.True(p.TryEgg(win, "20260102") && p.Egg != e);
            for (int i = 3; i < 30; i++) { if (p.EggReady("202601" + i.ToString("00"))) p.Hatch(); p.TryEgg(win, "202601" + i.ToString("00")); } Assert.Equal(Progress.PetCount, p.PetTotal); Assert.True(p.Egg < 0);
        }
        [Test] public static void Gunun_oyunu_gunde_bir_kez_odul_hep_gelir()
        {
            var p = new Progress { LastEarn = 200 }; Assert.False(p.DailyReady("20260101"), "ilk gün yok"); p.DailyDay = "20260101"; Assert.False(p.DailyReady("20260101")); var kinds = new HashSet<Special>();
            for (int i = 2; i < 12; i++) { string d = "202601" + i.ToString("00"); Assert.True(p.DailyReady(d)); p.Specials = i; p.PlanDaily(); Assert.True(p.DailyKind != i % 5 && p.DailyKind != (i - 1) % 5, "son özel günle aynı değil"); int al = p.Album; int g = p.DailyGame, z = p.DailyPrize, c0 = p.Coins, t0 = p.Tools[0] + p.Tools[1], sp = p.Specials; kinds.Add(SpecialSim.KindOf(g)); p.FinishDaily(new SpecialSim(g, AgeBand.Under13, 3), d); Assert.True(p.Coins > c0 && (z == 0 || z == 3 && p.Album == al + 1 || p.Tools[0] + p.Tools[1] == t0 + 2), "ödül"); Assert.Equal(sp, p.Specials); Assert.False(p.DailyReady(d)); p = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.Equal(d, p.DailyDay); } Assert.Equal(5, kinds.Count);
            var e = new Progress(); var w = new DayResult { Day = 1, Won = true }; Assert.False(e.WarmEgg(w, "a")); e.TryEgg(w, "a"); Assert.True(e.WarmEgg(w, "a") && e.WarmEgg(w, "a") && e.WarmEgg(w, "a")); Assert.False(e.WarmEgg(w, "a")); Assert.False(e.WarmEgg(w, "b"), "hazır yumurta");
        }
        /// <summary>Burak'ın 1.0.0 kaydı: karpuzun son parçası sol üstte, puan panelinin altında 3 saniye bekledi.</summary>
        [Test] public static void Kenarda_kalan_parca_ortaya_kayar()
        {
            int far = 0; for (ulong seed = 1; seed < 9; seed++) { var d = new DaySim(new Progress { Age = AgeBand.Adult, SceneFrom = 1 }, 1, seed); for (int i = 0; i < 600 && !(d.FoodOn && d.Landed && d.CutNow); i++) d.Step(1 / 60.0); double D() { double s = 0, x = 0, y = 0; foreach (var c in d.Chunks) { s += c.Share; x += (c.Center.X + c.Offset.X) * c.Share; y += (c.Center.Y + c.Offset.Y) * c.Share; } return Math.Sqrt(x * x + y * y) / s; }
var q = new Rng(seed); for (int k = 0; k < 14 && d.FoodOn; k++) { double a = q.Range(0, 3.14); d.Cut(new Vec3(Math.Cos(a), Math.Sin(a), 0), q.Range(-.6, .6)); for (int i = 0; i < 24; i++) d.Step(1 / 60.0); if (d.Chunks.Count > 0 && D() > Config.GatherFrom + .1) break; }
                if (d.Chunks.Count == 0 || D() <= Config.GatherFrom + .1) continue; far++; for (int i = 0; i < 130; i++) d.Step(1 / 60.0); if (d.Chunks.Count > 0) Assert.True(D() <= Config.GatherFrom + .01, "parça kenarda kaldı " + D()); }
            Assert.True(far > 0, "kenarda parça hiç oluşmadı");
        }
        [Test] public static void Paketler_dogru_verilir()
        {
            var p = new Progress { Age = AgeBand.Adult, LastEarn = 200 }; int t = p.Tools[0], c = p.Coins; Assert.True(p.DealReady("20260101")); int dc = p.DealCoins; p.Grant(Item.Deal); p.DealDay = "20260101"; Assert.Equal(t + 3, p.Tools[0]); Assert.Equal(c + dc, p.Coins); Assert.False(p.DealReady("20260101")); Assert.True(p.DealReady("20260102"));
            p.Grant(Item.BagBig); Assert.Equal(t + 3 + 18, p.Tools[1]); p.Grant(Item.Card); int got = 0; for (int d = 1; d <= 28; d += 2) { string day = "202602" + d.ToString("00"); if (p.ClaimCard(day) >= 0) got++; Assert.Equal(-1, p.ClaimCard(day)); } Assert.Equal(7, got); Assert.Equal(0, p.CardLeft); Assert.Equal(t + 21 + 7, p.Tools[0]);
            Assert.True(p.FirstTime("a")); p = SaveCodec.Decode(SaveCodec.Encode(p)); Assert.False(p.FirstTime("a"), "aynı işlem iki kez verilmez"); Assert.Equal("20260101", p.DealDay); foreach (Item i in Enum.GetValues(typeof(Item))) Assert.True(Progress.ItemOf(Progress.Key(i)) == i); Assert.Equal(Config.ItemKinds, Enum.GetValues(typeof(Item)).Length); Assert.Equal(Config.AdKinds, Enum.GetValues(typeof(AdPlace)).Length);
        }
        [Test] public static void Hatirlatmalar_olculu()
        {
            var now = new DateTime(2026, 1, 5, 21, 0, 0); foreach (AgeBand b in Enum.GetValues(typeof(AgeBand))) for (int k = 0; k < 400; k++)
            {
                var r = new Rng((ulong)k + 9); var p = P(1 + r.Index(8), k % 9); p.Age = b; if (r.Index(2) == 0) p.Egg = r.Index(8); p.Pets = r.Index(256); p.CardLeft = r.Index(3); if (r.Index(4) > 0) p.DailyDay = "20260105"; p.Treats = r.Index(3); p.RollWeek("2026010" + (1 + r.Index(5))); p.League[0] = r.Index(30); p.CupIn = r.Index(2) == 0; p.CupDone = r.Index(4) == 0; p.CupRound = r.Index(3); if (r.Index(2) == 0) for (int i = 0; i < 9; i++) p.PlayedAt(r.Index(24)); if (r.Index(3) == 0) { p.FailDay = p.NextDay ?? 1; p.FailCount = r.Index(4); }
                Assert.Equal(0, Reminders.Plan(p, now).Count); p.PushOn = 1; var l = Reminders.Plan(p, now); var perDay = l.GroupBy(x => x.at.Date).ToDictionary(g => g.Key, g => g.ToList()); int cap = b == AgeBand.Under13 ? 1 : 2; Assert.True(l.Count >= 6 && l.Count <= (cap == 1 ? 7 : 15), b + " sayı " + l.Count);
                foreach (var (n, at, arg) in l)
                {
                    Assert.True(at.Date > now.Date && (at - now).TotalDays <= 31 && at.Hour >= 10 && at.Hour <= 21, "saat " + at); bool school = at.DayOfWeek != DayOfWeek.Saturday && at.DayOfWeek != DayOfWeek.Sunday; if (b != AgeBand.Adult) Assert.True((!school || at.Hour >= 16) && at.Hour <= 20, "okul saati " + at);
                    if (n == Note.Cup) Assert.True(p.CupIn && !p.CupDone && Progress.DayGap(at.ToString("yyyyMMdd"), p.WeekEnd) > 0, "kupa bitmiş"); if (n == Note.League) { Assert.True(b != AgeBand.Under13 && Progress.DayGap(at.ToString("yyyyMMdd"), p.WeekEnd) == 1, "lig günü"); Assert.Equal(arg == 0, Progress.RankIn(p.Table(at.ToString("yyyyMMdd"))) <= 2); } if (n == Note.Gift) Assert.True((at.Date - now.Date).TotalDays >= Reminders.GiftAfter, "hediye erken"); if (n == Note.Food) Assert.True(p.HasPet(arg) && p.PetStage(arg) < 3 && p.Treats > 0);
                }
                foreach (var g in perDay.Values) { Assert.True(g.Count <= cap, "günde en çok " + cap); if (g.Count == 2) Assert.True((g[1].at - g[0].at).TotalHours >= 2 && g[0].note != g[1].note, "iki haber arası"); if (b == AgeBand.Teen && g.Count == 2) Assert.True(g.Any(x => x.note == Note.League || x.note == Note.Cup), "gençte yalnız lig ya da kupa günü"); }
                if (p.Egg >= 0) Assert.True(l.Where(x => x.at.Date == l[0].at.Date).Any(x => x.note == Note.Egg || x.note == Note.League), "önce yumurta"); p.PushMiss = 3; Assert.True(Reminders.Plan(p, now).Count <= 4, "seyrekleşmedi");
            }
            Reminders.Mute.Add("rival"); var m = P(3, 0); m.Age = AgeBand.Adult; m.PushOn = 1; Assert.False(Reminders.Plan(m, now).Any(x => x.note == Note.Rival)); Reminders.Mute.Clear(); Reminders.Level = 0; Assert.Equal(0, Reminders.Plan(m, now).Count); Reminders.Level = 2;
            Remote.Apply(new Dictionary<string, string> { ["push_level"] = "1", ["push_day_max"] = "9", ["push_mute"] = "Rival, daily" }); Assert.True(Reminders.Level == 1 && Reminders.DayMax == 2 && Reminders.Mute.Count == 2 && Reminders.Mute.Contains("daily")); Remote.Apply(new Dictionary<string, string> { ["push_level"] = "2", ["push_mute"] = "" }); Assert.Equal(0, Reminders.Mute.Count);
            m.Planned(new[] { (now.AddDays(1), "rival"), (now.AddDays(2), "daily"), (now.AddDays(9), "pets") }); m = Progress.FromJson(m.ToJson()); Assert.Equal(2, m.PushBack(now.AddDays(3))); Assert.Equal(0, m.PushBack(now.AddDays(3))); Assert.Equal(2, m.PushMiss); Assert.Equal("daily", m.PushLast); m.DailyDay = "20260105"; Assert.False(Reminders.Plan(m, now)[0].note == Note.Daily, "dünkü haber yinelendi"); Assert.True(m.OpenedBy("cup|1") == "cup" && m.PushMiss == 0 && m.OpenedBy("cup|1") == null && m.OpenedBy("") == null);
            for (int i = 0; i < 4; i++) m.PlayedAt(13); Assert.Equal(-1, m.UsualHour); m.PlayedAt(13); Assert.Equal(13, m.UsualHour); for (int i = 0; i < 60; i++) m.PlayedAt(19); Assert.Equal(19, m.UsualHour);
            var g0 = P(3, 0); g0.Pets = 1; g0.NewDay("20260101"); g0.NewDay("20260107"); Assert.Equal(0, g0.GiftDays); g0.NewDay("20260121"); Assert.Equal(14, g0.GiftDays); int c0 = g0.Coins; var gf = g0.ClaimGift(); Assert.True(gf.coins > 0 && gf.treats == 1 && g0.Coins == c0 + gf.coins && g0.ClaimGift().coins == 0);
            var q = new Progress(); Assert.True(q.AskPush("20260101")); Assert.False(q.AskPush("20260102")); Assert.True(q.AskPush("20260104")); Assert.True(q.AskPush("20260110")); Assert.False(q.AskPush("20260201"), "en çok 3 kez"); Assert.Equal(0, q.NewDay("20260101")); Assert.Equal(-1, q.NewDay("20260101")); Assert.Equal(31, q.NewDay("20260201"));
        }
        [Test] public static void Uzaktan_ayar_ve_surum()
        {
            Assert.True(Remote.Older("0.5.0", "0.10") && Remote.Older("0.5", "0.5.1") && !Remote.Older("1.0", "1.0.0") && !Remote.Older("1.2", "1.1.9") && !Remote.Older("abc", "9.9") && !Remote.Older("0.5", "")); int f = Config.BetweenFrom, e = Config.BetweenEvery, k = Config.BetweenKid;
            Remote.Apply(new Dictionary<string, string> { ["min_supported_version"] = "0.6", ["recommended_version"] = "0.7", ["inter_every"] = "0", ["inter_from"] = "x", ["inter_every_kid"] = "6" }); Assert.True(Remote.MustUpdate("0.5.9") && !Remote.MustUpdate("0.6.0") && Remote.ShouldUpdate("0.6.0") && !Remote.ShouldUpdate("0.7.0")); Assert.Equal(2, Config.BetweenEvery); Assert.Equal(f, Config.BetweenFrom); Assert.Equal(6, Config.BetweenKid);
            Remote.MinVersion = Remote.RecVersion = ""; Config.BetweenFrom = f; Config.BetweenEvery = e; Config.BetweenKid = k;
        }
        [Test] public static void Dostlar_ise_yarar()
        {
            var p = new Progress { Age = AgeBand.Adult, SceneFrom = 1, Pets = 255 }; for (int i = 0; i < 4; i++) p.Stars[0][i] = 2; var d = new DaySim(p, 2, 5); Until(d, SceneKind.Cut); Assert.True(d.SceneTime > Scenes.CutTime + 1, "kesime süre ekler"); Until(d, SceneKind.Final); Assert.True(d.Glasses.Count >= Scenes.FinalCups + 3, "finale bardak getirir");
        }
        [Test] public static void Sirada_ne_var()
        {
            var p = new Progress(); var (b, n) = p.NextPrize; Assert.True(b == Blade.Chain && n == 2); p.Stars[0][0] = p.Stars[0][1] = 2; (b, n) = p.NextPrize; Assert.True(b == Blade.Chain && n == 0); p.Specials = 1; (b, n) = p.NextPrize; Assert.True(b == Blade.Boomerang && n == 4); p.Specials = 5; (b, n) = p.NextPrize; Assert.True(b == null && n == 7, "ada sonu düellosu: " + n);
        }
        [Test] public static void Bicak_ve_kazan_yeni_adaya_gelir()
        {
            var p = new Progress(); p.Levels[0] = new[] { 6, 5, 4 }; for (int i = 0; i < 10; i++) p.Stars[0][i] = 2; int c = p.Cost(Station.Knife); p.SetFloor(1); Assert.Equal(6, p.Level(Station.Knife)); Assert.Equal(5, p.Level(Station.Cook)); Assert.Equal(0, p.Level(Station.Serve)); Assert.True(p.Cost(Station.Knife) < c, "yeni adada ilk yükseltme ucuz"); p.Coins = 9999; Assert.True(p.Buy(Station.Knife)); Assert.Equal(7, p.Level(Station.Knife)); Assert.True(new DaySim(p, 11, 1) != null);
        }
        [Test] public static void Kaybedilen_aksam_satis_teklifi_yok()
        {
            var p = P(2, 8); p.Age = AgeBand.Adult; p.Tools[0] = p.Tools[1] = 0; p.FailDay = 8; p.FailCount = 5; p.Piggy = Config.PiggyCap(0); for (int i = 0; i < 10; i++) { p.OfferDay = 0; Assert.True(p.OfferFor(new DayResult { Day = 8, Rival = 10, Score = 9 }) == null); }
        }
        [Test] public static void Reklamla_alinan_sure_ise_yarar()
        {
            int ok = 0, all = 0; for (ulong q = 1; q < 60; q++) { var p = P(1, 6); p.Skill = .9 + q % 12 * .15; var d = new DaySim(p, 7, q); bool took = false; Run(d, 90, () => { if (d.OfferExtra) { took = true; d.AnswerExtra(true); } d.Hone(); if (d.Twist != Twist.Bomb) d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.02); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); }); if (took) { all++; if (d.Result.Won) ok++; } } Assert.True(all >= 3 && ok >= all * .7, $"ek süreyle kazanılan {ok}/{all}");
        }
        [Test] public static void Secilen_meyve_pinyatadan_sonra_gelir()
        {
            int seen = 0; for (ulong q = 1; q < 9; q++) { var d = new DaySim(P(1, 5), 6, q); int want = -1; Run(d, 50, () => { if (want >= 0 && d.FoodOn && d.Twist == Twist.None) { if (d.FoodKind != Config.GoldenFood) { Assert.Equal(want, d.JuiceKind); seen++; } want = -1; } if (want < 0 && d.Twist == Twist.Pinata && d.Landed) { want = d.Foods[seen % d.Foods.Length]; d.CallFood(want); } d.Hone(); d.Cut(new Vec3(.3, 1, .2), 0); }); } Assert.True(seen > 5);
        }
        [Test] public static void Ozel_gun_jetonu_oynanacak_adaya_girer()
        {
            var p = new Progress { Coins = 996, Age = AgeBand.Adult }; for (int i = 0; i < 10; i++) p.Stars[0][i] = 2; int c = p.FinishSpecial(new SpecialSim(0, AgeBand.Adult, 1), false, out _); var d = new DaySim(p, 11, 1); Assert.True(p.Floor == 1 && c > 0); Assert.Equal(c, p.Coins); Assert.Equal(996, p.Tills[0]);
        }
        [Test] public static void Gunde_en_cok_bir_yeni_kural()
        {
            var p = new Progress { Age = AgeBand.Adult }; for (int i = 0; i < 10; i++) p.Stars[0][i] = 2; var all = new HashSet<string>();
            for (int day = 11; day < 17; day++)
            {
                var d = new DaySim(p, day, (ulong)day); var known = new HashSet<string>(p.Taught); if (d.NewRule != null) Assert.False(known.Contains(d.NewRule)); var seen = new HashSet<string>(); Run(d, 80, () => { if (d.OfferExtra) d.AnswerExtra(false); d.Hone(); if (d.Twist != Twist.Bomb) d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.05); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); if (d.Twist == Twist.Armor) seen.Add(DaySim.RuleKeys[0]); if (d.Twist == Twist.Bomb) seen.Add(DaySim.RuleKeys[1]); if (d.Customers.Any(c => c.Mix)) seen.Add(DaySim.RuleKeys[2]); if (d.Twist == Twist.Pinata) seen.Add(DaySim.RuleKeys[3]); });
                seen.ExceptWith(known); Assert.True(seen.Count <= 1, $"gün {day}: {string.Join(",", seen)}"); p.Finish(d.Result); foreach (var k in seen) Assert.True(p.Taught.Contains(k)); all.UnionWith(p.Taught);
            }
            foreach (var k in DaySim.RuleKeys) Assert.True(all.Contains(k), k + " hiç gelmedi");
        }
        [Test] public static void Tarif_ve_bicaklar()
        {
            var got = new HashSet<Ev>(); foreach (Blade b in Enum.GetValues(typeof(Blade))) { var p = P(3, 6); p.Specials = 5; p.Blade = b; for (ulong q = 1; q < 4; q++) { var d = new DaySim(p, 7 + (int)q % 2, q); Assert.True(d.Blade == b); Run(d, 70, () => { if (d.OfferExtra) d.AnswerExtra(false); d.Hone(); if (d.Twist != Twist.Bomb) d.Cut(new Vec3(.3, 1, .2), 0); d.StirPot(.04); var m = d.Customers.FirstOrDefault(c => c.Mix); if (m != null && !d.Glasses.Any(g => d.Foods[g.Food] == m.Want)) d.CallFood(m.Want); d.BeginSweep(); foreach (var c in d.Customers.ToArray()) d.Sweep(c); foreach (var c in d.Customers) if (c.Mix) Assert.True(c.Want == c.Order[c.Order.Length - c.Need]); }); foreach (var e in d.Events) got.Add(e.Type); } }
            Assert.True(got.Contains(Ev.MixCame) && got.Contains(Ev.MixDone) && got.Contains(Ev.BoomerangCut));
        }
        [Test] public static void Sprintte_ilk_varan_bitirir()
        { Assert.Equal(Mission.Sprint, Config.MissionOf(5)); int won = 0; for (ulong q = 1; q < 6; q++) { var p = P(2, 4); var d = new DaySim(p, 5, q); Bot.PlayDay(d, Player.All[0], new Rng(q), p); if (d.Result.Won && d.Result.Score <= d.Goal + 2 && d.DayTime < Config.DaySeconds) won++; } Assert.True(won >= 2); }
        [Test] public static void Her_katin_kasasi_ayri()
        { var p = P(3, 10); p.Coins = 777; p.SetFloor(1); Assert.Equal(0, p.Coins); p.Coins = 5; p.SetFloor(0); Assert.Equal(777, p.Coins); p.SetFloor(1); Assert.Equal(5, p.Coins); }
        [Test] public static void Satin_alma_kilit_ve_yuvarlama()
        {
            var p = P(); p.Coins = 57; Assert.True(p.Buy(Station.Knife)); Assert.Equal(0, p.Coins); p.Coins = 125; Assert.False(p.Buy(Station.Knife)); p.Coins = 9999; Assert.True(p.Buy(Station.Knife));
            Assert.Equal(LockState.NeedStars, p.Lock(Station.Knife)); Assert.False(p.Buy(Station.Knife)); p.Levels[0][1] = 8; Assert.Equal(LockState.Max, p.Lock(Station.Cook));
        }
        [Test] public static void Birinci_gun_dokunus_istemez()
        { var d = new DaySim(P(), 1, 1); Run(d, 20, () => d.Cut(new Vec3(.3, 1, .2), 0)); Assert.True(d.Result.Served > 0, "ahtapot kendi servis etmeli"); Assert.False(d.TapPot()); Assert.True(d.Customers.All(c => !d.TapCustomer(c))); }
        [Test] public static void Uc_dokunus_bir_bardak()
        {
            var p = P(1, 1); var d = new DaySim(p, 2, 3); Customer c = null; Run(d, 30, () => { if (c == null) { d.Cut(new Vec3(.3, 1, .2), 0); c = d.Customers.FirstOrDefault(x => x.Fill <= 0 && d.CanFill(x)); if (c != null) for (int i = 0; i < 3; i++) d.TapCustomer(c); } });
            Assert.True(c != null && !d.Customers.Contains(c) && d.Events.Any(e => e.Type == Ev.Served && e.A == c.Id), "üçüncü dokunuşta gitmeliydi");
        }
        [Test] public static void Kazan_dokunusla_topluca_pisirir()
        {
            var d = new DaySim(P(1, 2), 3, 4); int most = 0; Run(d, 40, () => { d.Cut(new Vec3(.3, 1, .2), 0); if (d.CookBatch == Config.Batch) while (d.CookBatch > 0 && d.CookProgress < 1 && d.TapPot()) { } });
            foreach (var e in d.Events) if (e.Type == Ev.Cooked) most = Math.Max(most, e.B); Assert.Equal(3, most);
        }
        [Test] public static void Her_kayip_hedefi_indirir()
        { Assert.True(Config.Goal(4, AgeBand.Adult, 1) < Config.Goal(4, AgeBand.Adult)); Assert.Equal(Config.Goal(4, AgeBand.Adult, 3), Config.Goal(4, AgeBand.Adult, 9)); Assert.True(Config.Goal(4, AgeBand.Under13) < Config.Goal(4, AgeBand.Adult)); }
        [Test] public static void Korelince_bileme_tasi_gelir()
        {
            var d = new DaySim(P(), 1, 1); Run(d, 2); d.Sharp = .001; Assert.False(d.Hone()); Assert.True(d.Cut(new Vec3(0, 1, 0), 0)); Assert.True(d.Events.Any(e => e.Type == Ev.Dulled)); Run(d, 2); Assert.True(d.StoneOn && !d.FoodOn, "meyve bitip taş gelmeli");
            for (int i = 0; i < 3; i++) { Assert.True(d.Hone()); Assert.False(d.Hone()); Run(d, .1); } Assert.True(d.Frenzy > 0 && d.Sharp == 1 && !d.StoneOn); Run(d, 1.2); Assert.True(d.FoodOn);
        }
        [Test] public static void Tasa_dokunmayan_takilmaz()
        { var d = new DaySim(P(), 1, 1); Run(d, 2); d.Sharp = .001; d.Cut(new Vec3(0, 1, 0), 0); Run(d, 10); Assert.True(!d.StoneOn && d.Sharp == 1 && d.FoodOn && d.Frenzy <= 0); }
        private static DaySim Full(int day, ulong seed) { var d = new DaySim(P(1, day - 1), day, seed); Run(d, 14, () => { d.Hone(); d.Cut(new Vec3(.3, 1, .2), 0); }); return d; }
        [Test] public static void Karistir_kopukte_birak_altin_bardak()
        {
            var d = Full(3, 4); Run(d, 20, () => { if (d.CookBatch > 0) d.StirPot(.05); if (d.Foam > 0 && d.Foam < .7) d.EndStir(); }); Assert.True(d.Events.Any(e => e.Type == Ev.GoldGlass)); Assert.True(d.Events.Any(e => e.Type == Ev.Served && e.B == d.Price * Config.GoldMul), "altın bardak iki kat ödemeli");
            var q = Full(3, 4); Run(q, 20, () => { if (q.CookBatch > 0) q.StirPot(.05); }); Assert.False(q.Events.Any(e => e.Type == Ev.GoldGlass)); Assert.True(q.Events.Count(e => e.Type == Ev.Cooked) > 3, "bırakmayan da pişirmeli");
        }
        [Test] public static void Savurma_tek_seferde_doldurur_ve_zincir_oder()
        {
            int most = 0; for (ulong sd = 1; sd < 9 && most < 3; sd++) { var d = new DaySim(P(1, 2), 3, sd); Run(d, 50, () => { d.Hone(); d.Cut(new Vec3(.3, 1, .2), 0); if (d.Customers.Count(d.CanFill) < 3) return; d.BeginSweep(); int c0 = d.Result.Sales, s0 = d.Result.Served; foreach (var c in d.Customers.ToArray()) if (d.Sweep(c)) most = Math.Max(most, d.Result.Served - s0); if (d.Result.Served - s0 == 3) Assert.True(d.Result.Sales - c0 >= d.Price * 6, "3'lü zincir 3 fiyat ek öder"); }); }
            Assert.Equal(3, most);
        }
        [Test] public static void Dev_yiyince_musteri_kimligi_bildirilir()
        { var p = P(1, 3); var d = new DaySim(p, 4, 9); Run(d, 6); p.Feast = d.FeastNeed; d.UseFeast(); Run(d, 3); Assert.True(d.Events.Any(e => e.Type == Ev.GiantAte && e.B > 0)); }
        [Test] public static void Cilgin_surerken_hak_yanmaz()
        { var p = P(1, 4); var d = new DaySim(p, 5, 3); Run(d, 1); int n = p.Tools[0]; Assert.True(d.UseTool(Tool.Rage)); Assert.False(d.UseTool(Tool.Rage)); Assert.Equal(n - 1, p.Tools[0]); }
        [Test] public static void Ziyafet_hazirsa_hemen_gelir()
        { var p = P(1, 3); var d = new DaySim(p, 4, 9); Assert.False(d.UseFeast()); p.Feast = d.FeastNeed; Assert.True(d.UseFeast()); Assert.True(d.GiantHere && p.Feast == 0); Run(d, 8); Assert.True(d.Events.Any(e => e.Type == Ev.GiantAte)); }
        [Test] public static void Kayiptan_sonra_yardim_artar()
        { var p = P(1, 3); for (int i = 0; i < 3; i++) p.Finish(new DayResult { Day = 4, Goal = 9, Won = false }); Assert.Equal(3, p.FailsOn(4)); var d = new DaySim(p, 4, 2); Run(d, 1); Assert.Equal(Config.GoldenFood, d.FoodKind); Assert.True(p.Feast >= d.FeastNeed); }
        [Test] public static void Az_farkla_biterse_ek_sure()
        {
            var d = new DaySim(P(1, 1), 2, 1); while (!d.Over && !d.OfferExtra) { d.Step(1 / 30.0); d.Result.Score = Math.Max(0, d.Rival - 1); } Assert.True(d.OfferExtra); double t = d.DayTime; d.Step(1); Assert.Equal(t, d.DayTime);
            d.AnswerExtra(true); Assert.False(d.Over); d.Result.Score = 0; Run(d, 16); Assert.True(d.Over); Assert.False(d.OfferExtra);
        }
        [Test] public static void Reklam_siniri_yasa_gore()
        { var p = new Progress { Age = AgeBand.Under13 }; Assert.Equal(10, p.AdsLeft("g1")); for (int i = 0; i < 10; i++) p.CountAd("g1"); Assert.Equal(0, p.AdsLeft("g1")); Assert.Equal(10, p.AdsLeft("g2")); }
        [Test] public static void Ayni_tohum_ayni_gun()
        {
            int[] R() { var p = P(2, 6); var d = new DaySim(p, 7, 42); Bot.PlayDay(d, Player.All[1], new Rng(8), p); return new[] { d.Result.Served, d.Result.Missed, d.Result.Total }; }
            Assert.Equal(string.Join(",", R()), string.Join(",", R()));
        }
        [Test] public static void Kayit_gidis_donus_ve_bozuk_dosya()
        {
            var p = P(2, 6); p.Coins = 321; p.Levels[0][2] = 4; p.Tag = Station.Serve; p.Feast = 7.5; p.Taught.Add("serve"); p.Tills[1] = 9; p.Seq = 5; p.SeenUnix = 1797933408; string s = SaveCodec.Encode(p);
            Assert.Equal(s, SaveCodec.Encode(SaveCodec.Decode(s))); Assert.True(SaveCodec.Decode(s.Replace("321", "999")) == null, "değişen kayıt kabul edildi"); Assert.True(SaveCodec.Decode("çöp") == null);
            p.Seq = 6; p.Coins = 1; Assert.Equal(1, SaveCodec.Choose(s, SaveCodec.Encode(p)).Coins); Assert.Equal(321, SaveCodec.Choose(s, "bozuk").Coins); Assert.Equal(0, SaveCodec.Choose(null, null).Coins);
        }
        [Test] public static void Denge_hicbir_oyuncu_takilmaz()
        { foreach (var b in Player.All) { var r = Bot.Play(b, 1); Assert.True(r.All(f => f != null && f.Done), b.Name + " takıldı"); } }
    }
}
