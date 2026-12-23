using System;
using System.Collections.Generic;
using System.Linq;

namespace DevMutfak.Core
{
    /// <summary>Günün sahneleri: aynı anda tek iş. Yalnız finalde hepsi birlikte.</summary>
    public enum SceneKind { Cut, Cook, Serve, Final }
    public enum Variant { Plain, Bomb, Gold, Giant, Dance, Thief, Crown, Throw }
    public readonly struct Scene
    {
        public readonly SceneKind Kind; public readonly Variant Var; public readonly double Time;
        public Scene(SceneKind k, Variant v, double t) { Kind = k; Var = v; Time = t; }
        /// <summary>Kendi sahnesi ve kamerası olan çeşitler (SpecialSim'in kısa hâli).</summary>
        public bool Mini => Var == Variant.Giant || Var == Variant.Dance || Var == Variant.Throw;
    }

    public static class Scenes
    {
        public const int Days = 5; public const double Swap = 1.25, CutTime = 15, CookTime = 6, DanceTime = 9.5, ServeTime = 13, FinalTime = 10, Spare = 5; public const double FinalCook = .9, CutMul = 1.4, GoldMul = 2; public const int HelpCups = 5, Batch = 3;
        private static Scene S(SceneKind k, Variant v = Variant.Plain) => new Scene(k, v, k == SceneKind.Cut ? CutTime : k == SceneKind.Cook ? v == Variant.Dance ? DanceTime : CookTime : k == SceneKind.Serve ? ServeTime : FinalTime);
        private static readonly Scene[][] Plans =
        {
            new[] { S(SceneKind.Cut), S(SceneKind.Serve), S(SceneKind.Final) },
            new[] { S(SceneKind.Cut), S(SceneKind.Cook), S(SceneKind.Serve), S(SceneKind.Final, Variant.Gold) },
            new[] { S(SceneKind.Serve, Variant.Thief), S(SceneKind.Cut, Variant.Bomb), S(SceneKind.Cook), S(SceneKind.Final, Variant.Crown) },
            new[] { S(SceneKind.Cut, Variant.Gold), S(SceneKind.Cook, Variant.Dance), S(SceneKind.Serve, Variant.Crown), S(SceneKind.Final, Variant.Gold) },
            new[] { S(SceneKind.Cut, Variant.Giant), S(SceneKind.Cook), S(SceneKind.Serve, Variant.Throw), S(SceneKind.Final, Variant.Crown) },
            new[] { S(SceneKind.Serve, Variant.Throw), S(SceneKind.Cut, Variant.Bomb), S(SceneKind.Cook, Variant.Dance), S(SceneKind.Final, Variant.Crown) },
        };
        /// <summary>O günün sahneleri; günün eski (hepsi birlikte) akışla oynanıyorsa null. Yeni oyuncu ilk günde yalnız keser ve dağıtır; eski kayıt doğrudan dört sahneyle başlar.</summary>
        public static Scene[] For(int abs, int from)
        {
            if (from < 1 || abs < from || Config.Kind(abs) == DayKind.Boss) return null; int k = 0; for (int d = from; d < abs; d++) if (Config.Kind(d) != DayKind.Boss) k++; return k >= Days ? null : Plans[from > 1 ? k + 1 : k];
        }
        /// <summary>Rakibin sahneli günde hedeflediği puan: seviye arttıkça o da artar.</summary>
        public static double Pace(int abs, AgeBand a, int levels, int scenes) => (scenes < 4 ? 26 : 98) * (abs == 1 ? .85 : abs == 2 ? .52 : abs == 3 ? .84 : 1) * (a == AgeBand.Under13 ? .52 : 1) * (1 + .03 * Math.Min(14, levels));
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
        public bool CutNow => !Swapping && (!Staged || On == SceneKind.Cut && Mini == null || On == SceneKind.Final); public bool CookNowOk => !Swapping && (!Staged || On == SceneKind.Cook && Mini == null); public bool ServeNow => !Swapping && (!Staged || On == SceneKind.Serve && Mini == null || On == SceneKind.Final);
        /// <summary>Sahneden sahneye taşınan: kesimde kazandaki su, sonra bardaklar.</summary>
        public int Cups => (int)((Pot[0] + Pot[1] + Pot[2] + .01) / Config.PerGlass) + Glasses.Count; public double PotCap => Staged ? 900 : Config.PotCapacity;
        /// <summary>Rakibin o sahnedeki hızı: her gün bir sahnede çok iyidir, öne geçer; ötekilerde yavaşlar.</summary>
        private double FoeRate => Day < 3 || Now.Kind == SceneKind.Final ? 1 : SceneAt == _foeBest ? 1.5 : _foeRest; private int _foeBest; private double _foeRest; private double _juice, _spare, _idleRate; private int _beatPour; private bool Var(Variant v) => Staged && Now.Var == v;

        private void Point(int n) { Result.Score += n * (FinalRush ? 2 : 1); }
        /// <summary>Kesilen su: her bardaklık bir puan.</summary>
        private void AddJuice(int slot, double v) { Pot[slot] += v; _juice += v; int n = 0; while (_juice >= Config.PerGlass) { _juice -= Config.PerGlass; n++; } if (n > 0) { if (!FinalRush) Point(n); Emit(Ev.Juiced, FinalRush ? 0 : n); } /* finalde yalnız dağıtılan bardak sayılır, iki kat */ }

        private void OpenScene(int i)
        {
            SceneAt = i; var s = Now; SceneTime = SceneLeft = s.Time + (s.Kind == SceneKind.Final ? _spare + (Has(Perk.Final) ? 5 : 0) : s.Kind == SceneKind.Serve && Has(Perk.Calm) ? 4 : 0); SwapLeft = i == 0 ? .9 : Scenes.Swap; Mini = null; _thiefWait = 2.2; _vipWait = .8; Thief = 0; ThiefHolds = false; FinalRush = false;
            if (s.Kind == SceneKind.Serve || s.Kind == SceneKind.Final) { _wait = .1; if (s.Kind == SceneKind.Final) for (int q = Glasses.Count; q < Scenes.HelpCups + 4; q++) Glasses.Add(new Glass { Food = q % Foods.Length, FlyIn = .3 + q * .05 }); /* final elde bardakla başlar, kimse boş beklemez */ if (s.Kind == SceneKind.Final && _golden) _bells = Math.Max(_bells, 1); }
            if (s.Kind == SceneKind.Cut) _wait = .05; if (s.Mini) { var k = s.Var == Variant.Giant ? Special.Giant : s.Var == Variant.Dance ? Special.Dance : Special.Throw; Mini = new SpecialSim(k, _p.Band, (ulong)(Day * 97 + i), SceneTime, Cups); _beatPour = Math.Max(1, (int)Math.Ceiling(Cups / (Mini.Beats.Count * .75 + .01))); }
            Emit(Ev.SceneOpen, i, (int)s.Kind);
        }
        private const bool _golden = true;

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
            Mini = null; if (SceneAt + 1 < Plan.Length) OpenScene(SceneAt + 1); else TryEnd();
        }
        private void ClearBelt() { Clear(.1); StoneOn = false; _hone = 0; _pick = null; if (IsBlunt) Sharp = 1; }
        private void PourAll() { int n = 0; for (int j = 0; j < Foods.Length; j++) while (Pot[j] >= Config.PerGlass) { Pot[j] -= Config.PerGlass; Glasses.Add(new Glass { Food = j, FlyIn = .25 + .05 * Math.Min(12, n++) }); } CookProgress = Foam = 0; CookSlot = -1; }
        private bool TryEnd() { if (!ExtraUsed && !Ahead && Rival - Score < Math.Max(4, Rival * .14)) { OfferExtra = true; return true; } End(); return false; }

        private void StepStaged(double dt)
        {
            if (SceneAt < 0) OpenScene(0); foreach (var g in Glasses) g.FlyIn -= dt;
            if (SwapLeft > 0) { if ((SwapLeft -= dt) <= 0 && Now.Kind == SceneKind.Final) { FinalRush = true; Emit(Ev.Final); } if (Mini == null && (On == SceneKind.Serve || On == SceneKind.Final)) StepCustomers(dt); return; }
            DayTime += dt; SceneLeft -= dt; var k = Now.Kind; bool fin = k == SceneKind.Final;
            if (Mini != null) StepMini(dt); else { if (k == SceneKind.Cut || fin) { StepFood(dt); StepPieces(dt); if (Frenzy > 0) { Frenzy -= dt; _wait = Math.Min(_wait, .05); } } if (k == SceneKind.Cook || fin) StepPot(dt); /* finalde kazan kendi kaynar: iki iş yeter */ if (k == SceneKind.Serve || fin) { StepGiant(dt); if (Has(Perk.Giant) && (!fin || Plan.Any(x => x.Var == Variant.Throw)) && !_guest && !GiantHere && SceneLeft < SceneTime - 1.5) { _guest = true; CallGiant(); } StepCustomers(dt); } }
            StepRival(dt); if (Over) return; bool dry = k == SceneKind.Serve && Mini == null && Glasses.Count == 0 && Customers.All(c => c.Fill <= 0) && !GiantHere && Thief <= 0 || k == SceneKind.Cook && Mini == null && Pot.All(x => x < Config.PerGlass) || Mini != null && Mini.Over;
            if (dry && SceneLeft > .4) { _dry += dt; if (_dry > .45) { if (!fin) _spare = Math.Min(Scenes.Spare, _spare + Math.Floor(SceneLeft)); SceneLeft = 0; } } else _dry = 0; // iş bitti: kalan süre finale eklenir
            if (fin && Glasses.Count == 0) { if ((_empty += dt) > 1.4) { _empty = 0; for (int q = 0; q < 2; q++) Glasses.Add(new Glass { Food = _r.Index(Foods.Length), FlyIn = .3 + q * .1 }); } } else _empty = 0; /* ahtapot arada iki bardak uzatır */ OnStep?.Invoke(); if (SceneLeft <= 0) { _dry = 0; CloseScene(); }
        }
        /// <summary>Her sahnenin sonundaki puan (denge ölçümü).</summary>
        public readonly List<int> PartScore = new List<int>(); public Action OnStep; private double _dry, _empty; public int SpareSeconds => (int)_spare;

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
                    case SEv.Caught: case SEv.RivalHit: Result.Served++; Point(Config.ThrowPoints); Earn(Price * 2); _p.Feast = Math.Min(FeastNeed, _p.Feast + 1); if (e.Type == SEv.RivalHit) { RivalStun = Config.RivalStun; Point(1); } break;
                }
            }
        }
        private double JuiceMul => (Has(Perk.Big) ? Config.PerkBig : 1) * (1 + .05 * Math.Min(12, _knife));
        /// <summary>Kazandan n bardak çıkar; altınsa biri altın.</summary>
        private void Pour(int n, bool gold) { int made = 0; for (int q = 0; q < n; q++) { int j = Array.IndexOf(Pot, Pot.Max()); if (Pot[j] < Config.PerGlass) break; Pot[j] -= Config.PerGlass; Glasses.Add(new Glass { Food = j, Gold = gold && q == 0, FlyIn = .3 }); made++; } if (made == 0) return; Point(made + (gold ? 1 : 0)); }

        /// <summary>Sahnede misafir yalnız var olanı ister: kimse olmayan meyveyi beklemez.</summary>
        private int StagedWant(Customer me)
        {
            double Have(int j) => Glasses.Count(g => g.Food == j) + (On == SceneKind.Final ? Pot[j] / Config.PerGlass * .6 : 0) - Customers.Count(c => c != me && c.Want == Foods[j]) * 1.01;
            int n = Foods.Length; double sum = 0; var w = new double[n]; for (int j = 0; j < n; j++) sum += w[j] = Math.Max(0, Have(j)); if (sum <= 0) return Foods[_r.Index(n)]; double t = _r.Next() * sum; for (int j = 0; j < n; j++) if ((t -= w[j]) <= 0) return Foods[j]; return Foods[n - 1];
        }
        private void StagedGuests(double dt)
        {
            while (Queue.Count < 2) Queue.Add(Config.Patience);
            foreach (var c in Customers) if (c.Fill <= 0 && !Glasses.Any(g => Foods[g.Food] == c.Want) && (On != SceneKind.Final || Pot[Slot(c.Want)] < Config.PerGlass) && Glasses.Count > 0) c.Want = StagedWant(c);
        }
    }
}
