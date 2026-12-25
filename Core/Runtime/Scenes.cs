using System;
using System.Collections.Generic;
using System.Linq;

namespace DevMutfak.Core
{
    /// <summary>Günün sahneleri: aynı anda tek iş. Final de tek iş: biriken bardaklar iki kat puanla dağıtılır.</summary>
    public enum SceneKind { Cut, Cook, Serve, Final }
    public enum Variant { Plain, Bomb, Gold, Giant, Dance, Thief, Crown, Throw, Boss, Monkey, Ice, Night }
    public readonly struct Scene
    {
        public readonly SceneKind Kind; public readonly Variant Var; public readonly double Time;
        public Scene(SceneKind k, Variant v, double t) { Kind = k; Var = v; Time = t; }
        /// <summary>Kendi sahnesi ve kamerası olan çeşitler (SpecialSim'in kısa hâli).</summary>
        public bool Mini => Var == Variant.Giant || Var == Variant.Dance || Var == Variant.Throw || Var == Variant.Boss;
    }

    public static class Scenes
    {
        /// <summary>Üçüncü yıldız gerçek bir hedef: rakibi yarı yarıya geçmek ister.</summary>
        public const double Star2 = 1.15, Star3 = 1.42;
        public const double Swap = 1.25, CutTime = 15, CookTime = 6, DanceTime = 9.5, ServeTime = 12, FinalTime = 10, BossTime = 20, Short = 10; public const double CutMul = 1.4, GoldMul = 2; public const int HelpCups = 5, FinalCups = 9, Batch = 3, SpareMax = 5;
        private static Scene S(SceneKind k, Variant v = Variant.Plain, double t = 0) => new Scene(k, v, t > 0 ? t : k == SceneKind.Cut ? CutTime : k == SceneKind.Cook ? v == Variant.Dance ? DanceTime : CookTime : k == SceneKind.Serve ? v == Variant.Boss ? BossTime : ServeTime : FinalTime);
        private const SceneKind Cut = SceneKind.Cut, Cook = SceneKind.Cook, Serve = SceneKind.Serve, Final = SceneKind.Final;
        /// <summary>İlk on gün sırayla; sonra üçüncüden başa dönülür. Finalden önce hep biriktirilir, iki dağıtma art arda gelmez.</summary>
        private static readonly Scene[][] Plans =
        {
            new[] { S(Cut), S(Serve, Variant.Plain, Short), S(Cut, Variant.Gold, Short), S(Final) },
            new[] { S(Cut), S(Cook), S(Cut, Variant.Gold, Short), S(Final) },
            new[] { S(Serve, Variant.Thief), S(Cut, Variant.Bomb), S(Cook), S(Final, Variant.Crown) },
            new[] { S(Cut, Variant.Gold), S(Cook, Variant.Dance), S(Cut, Variant.Bomb, Short), S(Final) },
            new[] { S(Cut, Variant.Giant), S(Cook), S(Serve, Variant.Throw), S(Final, Variant.Crown) },
            new[] { S(Serve, Variant.Throw), S(Cut, Variant.Bomb), S(Cook, Variant.Dance), S(Final, Variant.Thief) },
            new[] { S(Cut, Variant.Monkey), S(Cook), S(Cut, Variant.Giant), S(Final, Variant.Crown) },
            new[] { S(Serve, Variant.Crown), S(Cut, Variant.Ice), S(Cook, Variant.Dance), S(Final, Variant.Thief) },
            new[] { S(Cut, Variant.Giant), S(Cook, Variant.Dance), S(Cut, Variant.Night, Short), S(Final, Variant.Crown) },
            new[] { S(Serve, Variant.Throw), S(Cut, Variant.Gold), S(Cook), S(Final) },
            new[] { S(Cut, Variant.Ice), S(Cook), S(Serve, Variant.Throw), S(Final, Variant.Crown) },
            new[] { S(Cut, Variant.Monkey), S(Cook, Variant.Dance), S(Cut, Variant.Night, Short), S(Final) },
            new[] { S(Cut, Variant.Night), S(Cook), S(Cut, Variant.Ice, Short), S(Final, Variant.Thief) },
            new[] { S(Serve, Variant.Thief), S(Cut, Variant.Monkey), S(Cook), S(Final, Variant.Crown) },
        };
        private static readonly Scene[] BossPlan = { S(Cut, Variant.Bomb), S(Cook), S(Serve, Variant.Boss), S(Final, Variant.Crown) };
        /// <summary>Kupa maçları: kısa ve hızlı, her tur başka bir kural.</summary>
        public static readonly Scene[][] Cup = { new[] { S(Cut, Variant.Monkey, Short), S(Final) }, new[] { S(Cut, Variant.Ice, Short), S(Cook, Variant.Plain, 5), S(Final, Variant.Thief) }, new[] { S(Cut, Variant.Night, Short), S(Serve, Variant.Boss, 16), S(Final, Variant.Crown) } };
        public static readonly double[] CupYield = { .47, .74, .64 };
        /// <summary>O günün sahneleri. from: sahneli akışın başladığı gün (1'den küçükse eski akış, null). Eski kayıt doğrudan ikinci planla başlar.</summary>
        public static Scene[] For(int abs, int from) { int k = PlanOf(abs, from); return k < 0 ? null : k == Plans.Length ? BossPlan : Plans[k]; }
        /// <summary>Her planın verdiği puan farklı; rakip buna göre ayarlanır (bot ölçümü).</summary>
        private static readonly double[] Yield = { 1, 1.02, .88, 1.15, .52, 1.14, 1.04, 1.06, 1, .9, .81, 1, 1, .96, .92 };
        public static double YieldOf(int abs, int from) { int k = PlanOf(abs, from); return k < 0 ? 1 : Yield[k]; }
        private static int PlanOf(int abs, int from)
        {
            if (from < 1) return -1; if (Config.Kind(abs) == DayKind.Boss) return Plans.Length; int a = Math.Min(from, abs), k = from > 1 ? 1 : 0; if (abs < from) { a = 1; k = 1; } for (int d = a; d < abs; d++) if (Config.Kind(d) != DayKind.Boss) k++; return k < Plans.Length ? k : 2 + (k - 2) % (Plans.Length - 2);
        }
        /// <summary>Rakibin o gün hedeflediği puan. Güne bağlıdır, oyuncunun seviyesine değil: geliştirme almayan zorlanır.</summary>
        public static double Pace(int abs, AgeBand a) { int d = Math.Min(60, abs); double g = d == 1 ? .5 : d == 2 ? (a == AgeBand.Under13 ? .72 : .8) : d == 3 ? (a == AgeBand.Under13 ? .84 : .87) : 1 + .05 * Math.Min(10, d - 4) + .008 * Math.Max(0, d - 14); return 104 * g * (a == AgeBand.Under13 ? .5 : 1); }
    }

    public sealed partial class DaySim
    {
        /// <summary>Sahneli günde sıradaki sahneler; eski akışta null.</summary>
        public readonly Scene[] Plan; public bool Staged => Plan != null; public int SceneAt { get; private set; } = -1; public Scene Now => Plan[SceneAt]; public SceneKind? On => Staged && SceneAt >= 0 ? Now.Kind : (SceneKind?)null;
        public double SceneLeft { get; private set; } public double SceneTime { get; private set; } /// <summary>Sahne açılıyor: kamera kayar, kimse puan almaz.</summary>
        public double SwapLeft { get; private set; } public SpecialSim Mini { get; private set; }
        public bool Swapping => Staged && SwapLeft > 0; public double TimeLeft => Staged ? SceneLeft : Config.DaySeconds - DayTime; public double TimeTotal => Staged ? SceneTime : Config.DaySeconds;
        public bool CanCook => Staged ? Plan.Any(s => s.Kind == SceneKind.Cook) : Day >= Config.CookDay; public bool CanServe => Staged || Day >= Config.ServeDay;
        /// <summary>Şu an parmak ne yapabilir.</summary>
        public bool CutNow => !Swapping && (!Staged || On == SceneKind.Cut && Mini == null); public bool CookNowOk => !Swapping && (!Staged || On == SceneKind.Cook && Mini == null); public bool ServeNow => !Swapping && (!Staged || On == SceneKind.Serve && Mini == null || On == SceneKind.Final);
        /// <summary>Sahneden sahneye taşınan: kesimde kazandaki su, sonra bardaklar.</summary>
        public int Cups => (int)((Pot[0] + Pot[1] + Pot[2] + .01) / Config.PerGlass) + Glasses.Count; public double PotCap => Staged ? 900 : Config.PotCapacity;
        /// <summary>Finalde her misafir kaç bardak içer: çok biriktiren çok dağıtır, emek boşa gitmez.</summary>
        public int Rounds { get; private set; } = 1; private int _foeBest; private double _foeTotal, _weight, _juice; private int _beatPour, _spare; private bool Var(Variant v) => Staged && Now.Var == v; private int _shields;
        private void SetupRival() { _foeBest = _r.Index(Plan.Length - 1); if (Cup >= 0) { _foeTotal = Scenes.Pace(Day, _p.Band) * Scenes.CupYield[Cup] * new[] { .88, .96, 1.04 }[Cup] * Math.Pow(Math.Max(.5, Math.Min(_p.Band == AgeBand.Under13 ? 2.6 : 1.8, _p.Skill)), .7) * Math.Pow(.88, Math.Min(5, _p.CupFails)); for (int i = 0; i < Plan.Length; i++) _weight += Weight(i); return; } double form = Day < 3 ? 1 : _r.Range(.9, 1.12); _foeTotal = Scenes.Pace(Day, _p.Band) * Scenes.YieldOf(Day, _p.SceneFrom) * form * Math.Pow(Math.Max(.5, Math.Min(_p.Band == AgeBand.Under13 ? 2.6 : 1.8, _p.Skill)), .7); _foeTotal *= Math.Pow(.85, Math.Min(7, _p.FailsOn(Day))); /* üst üste kaybeden takılıp kalmaz */ if (Day == 11 && _p.Band == AgeBand.Under13) _foeTotal *= .88; /* yeni adaya yumuşak giriş */ _weight = 0; for (int i = 0; i < Plan.Length; i++) _weight += Weight(i); }
        private double Weight(int i) => Plan[i].Time * (Plan[i].Kind == SceneKind.Final ? 2.2 : 1);
        /// <summary>Rakip: her gün bir sahnede atağa kalkıp öne geçmeye çalışır; finalde kim iyiyse o kazanır.</summary>
        private void StagedRival(double dt)
        {
            double pace = _foeTotal * Weight(SceneAt) / _weight / Now.Time, diff = Score - _rival; bool fin = On == SceneKind.Final, kid = _p.Band == AgeBand.Under13; double m = diff > 6 ? 1 + Math.Min(fin ? 1.6 : 1.8, 1.6 * (diff - 6) / (Score * .5 + 15)) : diff < (kid ? -3 : -9) ? kid ? .35 : .6 : 1;
            double v = pace * m; if (Day > 2 && !fin && SceneAt == _foeBest) { v = Math.Max(v, Math.Min(pace * (kid ? 2.2 : 3), (Score + (kid ? 2 : 5) - _rival) / Math.Max(1.5, SceneLeft))); if (!_attack) { _attack = true; Emit(Ev.Attack); } } if (fin && Day > 2 && SceneTime - SceneLeft < 2.6) v = Math.Max(v, (Score * (kid ? .93 : .97) - _rival) / Math.Max(.4, 2.6 - (SceneTime - SceneLeft))); /* final başa baş başlar */ if (fin && Day > 2) v = Math.Max(v, (Score * (kid ? .66 : .7) - _rival) / Math.Max(2, SceneLeft)); /* finalde rakip peşini bırakmaz */ _rival += v * dt; if (Day == 1) _rival = Math.Min(_rival, Math.Max(3, Score * .9)); /* ilk bölüm kaybedilmez */
        }
        private bool _attack, _petCut;

        private void Point(int n) { Result.Score += n * (FinalRush ? 2 : 1); }
        /// <summary>Kupa maçının turu; olağan günde -1.</summary>
        public readonly int Cup = -1;
        /// <summary>Kesilen su: her bardaklık bir puan.</summary>
        private void AddJuice(int slot, double v) { Pot[slot] += v; _juice += v; int n = 0; while (_juice >= Config.PerGlass) { _juice -= Config.PerGlass; n++; } if (n > 0) { Point(n); Emit(Ev.Juiced, n); } }

        private void OpenScene(int i)
        {
            SceneAt = i; var s = Now; SceneTime = SceneLeft = s.Time + (s.Kind == SceneKind.Final ? (Has(Perk.Final) ? 4 : 0) : s.Kind == SceneKind.Cut && !s.Mini ? (Has(Perk.Calm) ? 3 : 0) + (_p.HasPet(2) ? 1.5 + .5 * _p.PetStage(2) : 0) : 0); SwapLeft = i == 0 ? .9 : Scenes.Swap; Mini = null; _thiefWait = 2.2; _vipWait = .8; Monkey = 0; MonkeyHolds = false; _monkeyWait = 2.2; Thief = 0; ThiefHolds = false; FinalRush = false;
            if (s.Kind == SceneKind.Final) { int have = Math.Max(Scenes.FinalCups, Glasses.Count) + (_p.HasPet(0) ? 4 + _p.PetStage(0) : 0); for (int q = Glasses.Count; q < have; q++) Glasses.Add(new Glass { Food = q % Foods.Length, FlyIn = .3 + q % 12 * .05 }); Rounds = Math.Max(1, Math.Min(4, (int)Math.Round(have / 22.0))); } // final elde bardakla başlar
            if (s.Kind == SceneKind.Cut) _wait = .05; if (s.Mini) { var k = s.Var == Variant.Giant ? Special.Giant : s.Var == Variant.Dance ? Special.Dance : s.Var == Variant.Boss ? Special.Boss : Special.Throw; Mini = new SpecialSim(k, _p.Band, (ulong)(Day * 97 + i), SceneTime, Cups); _beatPour = Math.Max(1, (int)Math.Ceiling(Cups / (Mini.Beats.Count * .75 + .01))); }
            Emit(Ev.SceneOpen, i, (int)s.Kind); if (i == 0 && _p.HasPet(5)) Emit(Ev.Pet, 5); if (s.Kind == SceneKind.Cut && !s.Mini && !_petCut) { _petCut = true; if (_p.HasPet(1)) Emit(Ev.Pet, 1); if (_p.HasPet(2)) Emit(Ev.Pet, 2); } if (s.Kind == SceneKind.Final) { if (_p.HasPet(0)) Emit(Ev.Pet, 0); if (_p.HasPet(7)) Emit(Ev.Pet, 7); } if (s.Kind == SceneKind.Serve && _p.HasPet(6)) Emit(Ev.Pet, 6);
        }

        /// <summary>Sahne kapanır: elde ne varsa bir sonrakine taşınır, hiçbir emek kaybolmaz.</summary>
        private void CloseScene()
        {
            PartScore.Add(Score); var s = Now; if (Stirring || Foam > 0) { Stirring = false; if (Foam > 0) CookNow(false); }
            if (s.Kind == SceneKind.Cut)
            {
                if (Mini == null && Twist != Twist.Bomb && Cuts > 0) foreach (var c in Chunks.ToArray()) Burst(c);
                foreach (var q in _pieces) AddJuice(q.Food, q.V); _pieces.Clear(); for (int i = 0; i < 3; i++) _incoming[i] = 0; ClearBelt(); int short1 = Scenes.HelpCups - Cups; if (short1 > 0) Pot[0] += short1 * Config.PerGlass; /* hiç kesemeyen çocuk da oynar */
            }
            bool cookNext = SceneAt + 1 < Plan.Length && Plan[SceneAt + 1].Kind == SceneKind.Cook; if (s.Kind == SceneKind.Cook || s.Kind == SceneKind.Cut && !cookNext) PourAll();
            if (s.Kind == SceneKind.Serve) { foreach (var c in Customers.ToArray()) { if (c.Fill > 0) Glasses.Add(new Glass { Food = Slot(c.Want), Gold = c.Gold, FlyIn = .3 }); Customers.Remove(c); Emit(Ev.GuestOff, c.Id); } Queue.Clear(); }
            if (_spare > 0) { Point(_spare); Emit(Ev.Early, _spare); _spare = 0; } Mini = null; if (SceneAt + 1 < Plan.Length) OpenScene(SceneAt + 1); else TryEnd();
        }
        // ---------- maymun: meyveye sokulur; kaydırınca kaçar, yetişirse meyveyi kapar ----------
        /// <summary>0 yok, 0–1 meyveye yaklaşıyor, 1–2 meyveyle kaçıyor.</summary>
        public double Monkey { get; private set; } public bool MonkeyHolds { get; private set; } private double _monkeyWait;
        private void StepMonkey(double dt)
        {
            if (!Var(Variant.Monkey)) return; if (Monkey <= 0) { if ((_monkeyWait -= dt) <= 0 && FoodOn && Landed && SceneLeft > 2) { Monkey = .001; MonkeyHolds = false; Emit(Ev.MonkeyCame); } return; }
            if (Monkey < 1) { if ((Monkey += dt / Config.MonkeyWalk(_p.Band)) < 1) return; if (FoodOn && Landed && FoodKind != Config.GoldenFood) { MonkeyHolds = true; Emit(Ev.MonkeyStole, FoodKind); Clear(.5); } else Emit(Ev.MonkeyGone); return; }
            if ((Monkey += dt / 1.1) >= 2) { Monkey = 0; MonkeyHolds = false; _monkeyWait = Config.MonkeyEvery; }
        }
        public bool HitMonkey()
        {
            if (Over || Swapping || Monkey <= .12 || !CutNow) return false; bool had = MonkeyHolds; int c = Price * 2; Earn(c); Point(had ? 3 : 2); Monkey = 0; MonkeyHolds = false; _monkeyWait = Config.MonkeyEvery; Emit(Ev.MonkeyHit, c, had ? 1 : 0); return true;
        }
        // ---------- buzlu meyve ----------
        /// <summary>Buzun kalan payı (1 → 0).</summary>
        public double Ice { get; private set; } private bool _iced; private double _iceSaid;
        /// <summary>Parmak buzda gidip geliyor. len: meyve yarıçapı cinsinden yol.</summary>
        public bool Rub(double len)
        {
            if (Over || !CutNow || Twist != Twist.Ice || !Landed || len <= 0) return false; Ice = Math.Max(0, Ice - Math.Min(.4, len / Config.IceRub(_p.Band))); if (Ice <= 0) { Twist = Twist.None; _iced = true; _lastCut = Clock + .12; Emit(Ev.IceOpen); return true; } if (_iceSaid - Ice > .14) { _iceSaid = Ice; Emit(Ev.IceRub, (int)(100 * (1 - Ice))); } return true;
        }
        private void ClearBelt() { Clear(.1); StoneOn = false; _hone = 0; _pick = null; if (IsBlunt) Sharp = 1; }
        private void PourAll() { int n = 0; for (int j = 0; j < Foods.Length; j++) while (Pot[j] >= Config.PerGlass) { Pot[j] -= Config.PerGlass; Glasses.Add(new Glass { Food = j, FlyIn = .25 + .05 * Math.Min(12, n++) }); } CookProgress = Foam = 0; CookSlot = -1; }
        private bool TryEnd() { if (Cup < 0 && !ExtraUsed && !Ahead && Rival - Score < Math.Max(4, Rival * .12)) { OfferExtra = true; return true; } End(); return false; }

        private void StepStaged(double dt)
        {
            if (SceneAt < 0) OpenScene(0); foreach (var g in Glasses) g.FlyIn -= dt;
            if (SwapLeft > 0) { if ((SwapLeft -= dt) <= 0 && Now.Kind == SceneKind.Final) { FinalRush = true; Emit(Ev.Final); } if (Mini == null && (On == SceneKind.Serve || On == SceneKind.Final)) StepCustomers(dt); return; }
            DayTime += dt; SceneLeft -= dt; var k = Now.Kind; bool fin = k == SceneKind.Final;
            if (Mini != null) StepMini(dt); else { if (k == SceneKind.Cut) { StepFood(dt); StepMonkey(dt); StepPieces(dt); if (Frenzy > 0) { Frenzy -= dt; _wait = Math.Min(_wait, .05); } } if (k == SceneKind.Cook) StepPot(dt); if (k == SceneKind.Serve || fin) { StepGiant(dt); if (Has(Perk.Giant) && fin && !_guest && !GiantHere && SceneLeft < SceneTime - 1) { _guest = true; CallGiant(); } StepCustomers(dt); } }
            StepRival(dt); if (Over) return; bool dry = k == SceneKind.Serve && Mini == null && Glasses.Count == 0 && Customers.All(c => c.Fill <= 0) && !GiantHere && Thief <= 0 || k == SceneKind.Cook && Mini == null && Pot.All(x => x < Config.PerGlass) || Mini != null && Mini.Over;
            if (dry && SceneLeft > .4) { _dry += dt; if (_dry > .45) { _spare = Math.Min(Scenes.SpareMax, (int)SceneLeft); SceneLeft = 0; } } else _dry = 0; // iş erken bitti: kalan süre puana döner
            if (fin && Glasses.Count == 0) { if ((_empty += dt) > 1) { _empty = 0; for (int q = 0; q < 2; q++) Glasses.Add(new Glass { Food = _r.Index(Foods.Length), FlyIn = .3 + q * .1 }); } } else _empty = 0; /* ahtapot arada iki bardak uzatır */ OnStep?.Invoke(); if (SceneLeft <= 0) { _dry = 0; CloseScene(); }
        }
        /// <summary>Her sahnenin sonundaki puan (denge ölçümü).</summary>
        public readonly List<int> PartScore = new List<int>(); public Action OnStep; private double _dry, _empty; 

        /// <summary>Kısa özel sahne: vuruşlar suya, tam vuruşlar altın bardağa, isabetler puana döner.</summary>
        private void StepMini(double dt)
        {
            Mini.Step(dt); for (; Mini.Read < Mini.Events.Count; Mini.Read++)
            {
                var e = Mini.Events[Mini.Read]; switch (e.Type)
                {
                    case SEv.Hit: AddJuice(e.A % Foods.Length, Config.PerGlass * .3 * JuiceMul); break; case SEv.Weak: AddJuice(e.A % Foods.Length, Config.PerGlass * .85 * JuiceMul); break; case SEv.Layer: AddJuice((e.A - 1) % Foods.Length, Config.PerGlass * 1.5 * JuiceMul); break; case SEv.Treasure: AddJuice(0, Config.PerGlass * .5 * JuiceMul); Earn(Math.Max(1, Price / 2)); break;
                    case SEv.Good: Pour(_beatPour, Has(Perk.Gold) && ++_cooked % 3 == 0); break; case SEv.Perfect: Pour(_beatPour, true); break;
                    case SEv.Thrown: if (Glasses.Count > 0) Glasses.RemoveAt(Glasses.Count - 1); break;
                    case SEv.Caught: case SEv.RivalHit: Result.Served++; Point(Config.ThrowPoints); Earn(Price * 2); _p.Feast = Math.Min(FeastNeed, _p.Feast + 1); if (e.Type == SEv.RivalHit) { RivalStun = Config.RivalStun; Point(1); } break; case SEv.BossHit: Point(2 * e.B); Earn(Price); if (e.A <= 0) Point(10); break; case SEv.Returned: Result.Served++; break;
                }
            }
        }
        private double JuiceMul => (Has(Perk.Big) ? Config.PerkBig : 1) * KnifeMul;
        private double KnifeMul => 1 + .07 * Math.Min(20, _knife);
        /// <summary>Kazandan n bardak çıkar; altınsa biri altın.</summary>
        private void Pour(int n, bool gold) { int made = 0; for (int q = 0; q < n; q++) { int j = Array.IndexOf(Pot, Pot.Max()); if (Pot[j] < Config.PerGlass) break; Pot[j] -= Config.PerGlass; Glasses.Add(new Glass { Food = j, Gold = gold && q == 0, FlyIn = .3 }); made++; } if (made == 0) return; Point(made + (gold ? 1 : 0)); }

        /// <summary>Sahnede misafir yalnız var olanı ister: kimse olmayan meyveyi beklemez.</summary>
        private int StagedWant(Customer me)
        {
            double Have(int j) => Glasses.Count(g => g.Food == j) - Customers.Count(c => c != me && c.Want == Foods[j]) * 1.01;
            int n = Foods.Length; double sum = 0; var w = new double[n]; for (int j = 0; j < n; j++) sum += w[j] = Math.Max(0, Have(j)); if (sum <= 0) return Foods[_r.Index(n)]; double t = _r.Next() * sum; for (int j = 0; j < n; j++) if ((t -= w[j]) <= 0) return Foods[j]; return Foods[n - 1];
        }
        private void StagedGuests(double dt)
        {
            while (Queue.Count < 2) Queue.Add(Config.Patience);
            foreach (var c in Customers) if (c.Fill <= 0 && !Glasses.Any(g => Foods[g.Food] == c.Want) && Glasses.Count > 0) c.Want = StagedWant(c);
        }
    }
}
