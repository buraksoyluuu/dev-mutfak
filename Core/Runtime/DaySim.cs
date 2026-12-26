using System;
using System.Collections.Generic;
using System.Linq;

namespace DevMutfak.Core
{
    public enum Ev { FoodDropped, FoodLanded, Cut, Dulled, StoneDropped, StoneLanded, HoneStroke, Honed, StoneGone, FrenzyStart, PerfectCut, ChunkBurst, SecretFound, SecretLost, PotTap, FoamUp, Cooked, GoldGlass, Swept, Chain, GlassFilled, Served, SeriesBonus, Missed, CustomerCame, RushStart, FeastReady, GiantCame, GiantAte, Spilled, GoalReached, FoodCalled, RivalSold, Lead, ThiefCame, ThiefStole, ThiefHit, ThiefGone, VipCame, VipSip, MixCame, MixDone, BoomerangCut, ChainCut, Surge, Spell, BombSent, SurgeEnd, Shock, Final, SceneOpen, Attack, Early, Juiced, GuestOff, ShellHit, ShellOpen, Boom, BombGone, PinataHit, PinataBurst, Pet, IceRub, IceOpen, MonkeyCame, MonkeyStole, MonkeyHit, MonkeyGone, Spray, Style }
    public readonly struct GameEvent { public readonly Ev Type; public readonly int A, B; public GameEvent(Ev t, int a = 0, int b = 0) { Type = t; A = a; B = b; } }

    /// <summary>Banttaki bir meyve parçası. Offset/Target: kesildikçe açılan aralık.</summary>
    public sealed class Chunk { public int Id; public Body Body; public double Share; public Vec3 Offset, Target, Center; public double DieIn; }
    public sealed class Customer { public int Id, Spot, Want, Need = 1; public bool Vip => Need > 1 || Crown; public bool Crown; public int[] Order; public bool Mix => Order != null; public double Patience, WalkIn, Fill; public bool Called, Gold; public bool AtCounter => WalkIn <= 0; }
    public sealed class Glass { public int Food; public double FlyIn; public bool Called, Gold; }

    /// <summary>
    /// Bir günün bütün kuralları: Kes → Pişir → Servis. Çizim, ses ve dokunma Unity katmanındadır; o katman
    /// Step/Cut/Hone/TapPot/TapCustomer çağırır, durumu okur ve Events listesini tüketir.
    /// </summary>
    public sealed partial class DaySim
    {
        private struct Piece { public double T; public int Food; public double V; public bool Called, Flying; }

        public readonly int Day, Demand, Goal, Price; public readonly DayKind Kind; public readonly Mission Mission; public readonly int[] Foods; public readonly DayResult Result;
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public readonly List<Chunk> Chunks = new List<Chunk>(); public readonly List<Customer> Customers = new List<Customer>(); public readonly List<Glass> Glasses = new List<Glass>();
        public readonly List<double> Queue = new List<double>();
        public readonly double[] Pot = new double[3];
        public double Clock, DayTime, Sharp = 1, Frenzy, CookProgress; public bool Over, OfferExtra, ExtraUsed;
        public int CookSlot { get; private set; } = -1; public int CookBatch { get; private set; }
        public bool FoodOn { get; private set; } public bool Landed { get; private set; } public int FoodKind { get; private set; } public int JuiceKind { get; private set; }
        public double? GuideAngle { get; private set; } public Vec3? SecretPos { get; private set; } public bool SecretIsItem { get; private set; }
        public int? NextFood { get; private set; } public int Cuts { get; private set; } public bool GiantHere => _giant >= 0; public int CrateCount => _crate.Count;
        public int FeastNeed { get; private set; } public bool FeastReady => _p.Feast >= FeastNeed && !GiantHere && _p.TopDay >= Config.FeastDay;
        public bool IsBlunt => Sharp <= 0 && Frenzy <= 0;
        public int PiecesInFlight => _pieces.Count;
        /// <summary>Meyvenin inmesine kalan süre (yalnız çizim için).</summary>
        /// <summary>Rakibin sattığı bardak. Gün bitince ondan fazla satan kazanır (Sprint'te Goal'e ilk varan).</summary>
        public int Rival => (int)_rival; public double RivalStun { get; private set; } public bool Ahead => Score > Rival; public int Score => Result.Score; public bool Surging { get; private set; } public bool FinalRush { get; private set; }
        public Foe Foe { get; } public Perk Perk, Perk2; private bool Has(Perk p) => Perk == p || Perk2 == p; private double FinalAt => Has(Perk.Final) ? Config.PerkFinal : Config.FinalSeconds; private int _spell, _bombIn, _cooked; private bool _guest;
        public Twist Twist { get; private set; } public int Shell { get; private set; }
        /// <summary>Hırsız rakip: 0 yok, 0–1 bardağa yürüyor, 1–2 geri kaçıyor.</summary>
        public double Thief { get; private set; } public bool ThiefHolds { get; private set; }
        public double DropIn => _dropIn;
        /// <summary>Bileme taşı bantta: üç kaydırma bıçağı biler.</summary>
        public bool StoneOn { get; private set; } public double StoneIn { get; private set; }
        /// <summary>Parmak kazanda dönüyor / köpük tepede (1 → 0 geri sayım).</summary>
        public bool Stirring { get; private set; } public double Foam { get; private set; } public int HoneCount => _hone; public double FeastCharge => _p.Feast;

        private readonly Progress _p; private readonly Rng _r; private readonly int _knife, _cook, _serve, _eats; private readonly double[] _called = new double[3];
        private readonly List<Piece> _pieces = new List<Piece>(); private readonly List<Piece> _crate = new List<Piece>(); private readonly int[] _incoming = new int[3]; private readonly double[] _bn = new double[3];
        private double _arrive = .9, _dropIn, _wait = .3, _lastCut = -9, _serveT, _giant = -1, _eat, _feastWait, _refill, _spill, _mercyAt; private readonly double _pace, _steal; private double _stoneT, _honeAt = -9, _rival, _thiefWait = 7, _vipWait = 5; private readonly double[] _surgeAt = new double[2]; private double _surgeT, _twistT, _mixWait = 6, _back; private Vec3 _backN; private double _backD; private Blade _blade; public Blade Blade { get => _blade; set => _blade = value; } private int _surges; private int _rivalSaid; private bool? _lead; private bool _rush, _foodCalled, _perfect, _goalSaid;
        private double _foodValue; private int _foodN, _bells, _hone, _secretChunk = -1, _secretsToday, _ids, _chain, _runFood = -1, _run, _mercy; private int? _pick, _keep; private Customer _first;
        private static readonly Body Whole = Slicer.Fruit(); private static readonly double WholeVolume = Whole.Volume;

        public DaySim(Progress p, int absDay, ulong seed, int cup = -1)
        {
            _p = p; Cup = cup; _r = new Rng(seed); Day = absDay; var (d, f) = Config.Locate(absDay); p.SetFloor(f);
            Kind = Config.Kind(absDay); Plan = cup >= 0 ? Scenes.Cup[cup] : p.ScenesOf(absDay); Mission = Plan != null ? Mission.Race : Config.MissionOf(absDay); Demand = Config.Demand(absDay, p.Band); Goal = Config.Goal(absDay, p.Band, p.FailsOn(absDay)); Price = Math.Max(1, Config.Round(Config.Price(absDay, p.Stars[f][d - 1] >= 3) * (Plan != null ? .78 : 1)));
            _blade = p.HasBlade(p.Blade) ? p.Blade : Blade.Normal; Foods = Config.DayFoods(absDay); _knife = p.Level(Station.Knife); _cook = p.Level(Station.Cook); _serve = p.Level(Station.Serve);
            FeastNeed = Config.FeastNeed(absDay, p.Band); _eats = Config.FeastEats(absDay, p.Band);
            _surgeAt[0] = _r.Range(.2, .3); _surgeAt[1] = _r.Range(.52, .62); Foe = cup >= 0 ? p.CupFoe(cup) : Config.FoeOf(absDay); _pace = Config.RivalPace(absDay, p.Band) * (absDay < 3 ? 1 : _r.Range(Config.FormLow, Config.FormHigh) * (Mission == Mission.Sprint ? Math.Pow(p.Skill, .7) * 1.05 : Mission == Mission.Thief ? p.Skill * 1.22 : Mission == Mission.Boss ? p.Skill * .88 : Mission == Mission.Golden ? p.Skill * .85 : p.Skill)); _steal = Config.RivalSteal(p.Band);
            if (Staged) { if (Plan[0].Kind == SceneKind.Serve) for (int i = 0; i < 12; i++) Glasses.Add(new Glass { Food = i % Foods.Length, FlyIn = .2 + i * .04 }); } else if (absDay > 2) for (int i = 0; i < 3; i++) Glasses.Add(new Glass { Food = i % Foods.Length, FlyIn = .2 + i * .1 }); // gün ölü başlamasın: üç hazır bardak
            // günde en çok bir yeni kural: bilinmeyenlerden sırası gelen açılır, ötekiler bekler
            var known = new HashSet<string>(RuleKeys.Where(k => p.Taught.Contains(k))); int[] from = { 3, 4, Config.MixDay, 6 }; if (Mission == Mission.Golden && !known.Contains(RuleKeys[3])) { known.Add(RuleKeys[3]); NewRule = RuleKeys[3]; } else for (int i = 0; i < 4; i++) if (absDay >= from[i] && !known.Contains(RuleKeys[i])) { known.Add(RuleKeys[i]); NewRule = RuleKeys[i]; break; }
            _armor = known.Contains(RuleKeys[0]); _bomb = known.Contains(RuleKeys[1]); _mix = known.Contains(RuleKeys[2]); _pinata = known.Contains(RuleKeys[3]);
            if (Staged) { NewRule = null; _mix = _pinata = false; _armor = _bomb = true; Goal = Config.Round(Scenes.Pace(absDay, p.Band)); SetupRival(); _shields = p.HasPet(3) ? Math.Max(1, p.PetStage(3) - 1) : 0; if (p.HasPet(5)) RivalStun = 3 + p.PetStage(5); }
            Result = new DayResult { Day = absDay, Goal = Goal, Demand = Demand };
            int fails = p.FailsOn(absDay);
            _bells = fails >= 1 ? Math.Min(Config.MercyMax, fails) : p.Stars[f][d - 1] == 0 && p.Streak >= 2 ? (p.Streak >= 4 ? 2 : 1) : 0;
            if (Staged) { _bells = Math.Min(2, cup >= 0 ? 0 : _bells) + (p.HasPet(1) ? Math.Max(1, p.PetStage(1) - 1) : 0); } if (fails >= 3 && p.TopDay >= Config.FeastDay) p.Feast = FeastNeed;
            _mercy = Staged ? 0 : fails >= 3 ? Math.Min(3, fails - 2) : 0; _mercyAt = _mercy > 2 ? .36 : .52;
        }

        private void Emit(Ev t, int a = 0, int b = 0) => Events.Add(new GameEvent(t, a, b));
        private double _tip; private int Slot(int food) => Math.Max(0, Array.IndexOf(Foods, food));
        private void Earn(int coins) { if (Staged && _p.HasPet(7)) { _tip += coins * (.1 + .05 * _p.PetStage(7)); int t = (int)_tip; _tip -= t; coins += t; } _p.Coins += coins; Result.Sales += coins; }

        // ================= KES =================
        /// <summary>Düzlem n·p = d (meyve yerel uzayı). perfect: Slicer.IsPerfect sonucu.</summary>
        public bool Cut(Vec3 n, double d, bool perfect = false, ICollection<int> only = null)
        {
            if (Over || !CutNow || !FoodOn || !Landed || Clock - _lastCut < (Staged && Twist == Twist.None ? 0 : Config.CutCooldown) || Chunks.Count == 0 || Config.MaxPieces - _pieces.Count < 30) return false;
            if (Twist == Twist.Bomb) { if (Staged && _twistT < .55) return false; /* inerken yapılan kaydırma sayılmaz */ if (_shields > 0) { _shields--; Emit(Ev.Pet, 3); Emit(Ev.BombGone, 0); Clear(.2); return false; } Explode(); return false; }
            if (Shell > 0)
            {
                _lastCut = Clock; Shell--; bool pin = Twist == Twist.Pinata; Emit(pin ? Ev.PinataHit : Ev.ShellHit, Shell); if (pin) Earn(Math.Max(1, Price / 2)); if (Shell > 0) return false;
                if (pin) { Earn(Price * 3); Emit(Ev.PinataBurst, Price * 3); Clear(.3); } else { Twist = Twist.None; Emit(Ev.ShellOpen); } return false;
            }
            if (Twist == Twist.Ice) return false; /* buz ovularak erir */ if (IsBlunt) return false; // meyve dağıldı, sıradaki şey bileme taşı
            n = n.Normalized; perfect &= GuideAngle != null; GuideWas = GuideAngle != null; GuideAngle = null;
            _only = Frenzy > 0 || Staged && _blade == Blade.Chain ? null : only; /* zincir bıçak: kısa çizgi bile meyvenin sonuna kadar uzar */ int blades = Staged && Frenzy <= 0 ? 1 : Frenzy > 0 ? Math.Max(5, Math.Min(8, Config.Blades(_knife) + 3)) : Config.Blades(_knife);
            if (!Run(n, d, blades))
            {   if (Staged) return false; // ince kesimde çizgi başka yere taşınmaz
   // boşluk: aynı açıyla en büyük parçanın ortasından
                var big = Chunks.Where(c => c.DieIn <= 0).OrderByDescending(c => c.Share).FirstOrDefault();
                if (big == null || !Run(n, n.Dot(big.Center) + n.Dot(big.Offset), blades)) return false;
            }
            if (_blade == Blade.Chain && !Staged) { var big = Chunks.Where(c => c.DieIn <= 0).OrderByDescending(c => c.Share).FirstOrDefault(); _only = null; if (big != null) { var m = new Vec3(-n.Y, n.X, n.Z * .3).Normalized; if (Run(m, m.Dot(big.Center) + m.Dot(big.Offset), 1)) Emit(Ev.ChainCut); } } // zincir: kesik en büyük parçaya sıçrar
            else if (_blade == Blade.Boomerang) { _back = Config.BoomerangBack; _backN = n; _backD = d; }
            _lastCut = Clock; Cuts++; Emit(Ev.Cut, blades);
            if (Frenzy <= 0 && !Has(Perk.Sharp)) { Sharp = Math.Max(0, Sharp - 1 / (Config.Wear(_knife) * (Staged ? Config.FineWear : 1))); if (Sharp < 1e-9) Sharp = 0; }
            double lim = Staged ? Config.Bite(_p.Band) : Config.BurstVolume(_knife) + Cuts * .018; if (Staged) Spray();
            foreach (var c in Chunks) if (c.DieIn <= 0 && c.Share < lim) c.DieIn = _r.Range(.2, .34);
            var left = Chunks.Where(c => c.DieIn <= 0).ToList();
            if (!Staged && left.Count > 0 && left.Sum(c => c.Share) < Config.CrumbShare) foreach (var c in left) c.DieIn = _r.Range(.25, .45);
            _perfRun = perfect ? _perfRun + 1 : GuideWas ? 0 : _perfRun; Result.Streak = Math.Max(Result.Streak, _perfRun); if (perfect) { _perfect = true; Sharp = Math.Min(1, Sharp + .25); if (!Staged || Var(Variant.Night)) foreach (var c in Chunks) c.DieIn = _r.Range(.1, .3); Emit(Ev.PerfectCut); }
            if (IsBlunt)
            {   // körelten son kesik meyveyi bitirir; yarım meyveyle kör bıçak kalmaz
                if (SecretPos != null) FindSecret(); foreach (var c in Chunks) if (c.DieIn <= 0) c.DieIn = _r.Range(.2, .4); Emit(Ev.Dulled);
            }
            return true;
        }

        private void Clear(double wait) { Twist = Twist.None; Shell = 0; Ice = 0; Chunks.Clear(); FoodOn = false; SecretPos = null; _secretChunk = -1; GuideAngle = null; _wait = wait; }
        /// <summary>Bomba kesildi: tezgâhtan iki bardak uçar, kısa süre kesilemez.</summary>
        private void Explode() { int n = 0; for (int i = Glasses.Count - 1; i >= 0 && n < 2; i--) if (Glasses[i].FlyIn <= 0) { Glasses.RemoveAt(i); n++; } Emit(Ev.Boom, n); Clear(Config.BoomPause); }

        private bool Run(Vec3 n, double d, int blades)
        {
            bool hit = false;
            for (int q = 0; q < blades; q++)
            {
                double dq = d + (q - (blades - 1) / 2.0) * Config.BladeGap;
                foreach (var k in Chunks.ToArray())
                {
                    if (k.DieIn > 0 || _only != null && !_only.Contains(k.Id)) continue; double e = dq - n.Dot(k.Offset);
                    if (!Slicer.Split(k.Body, n, e, out var lo, out var hi)) continue;
                    double a = lo.Volume, b = hi.Volume; if (Staged ? Math.Min(a, b) < Config.FineMin * WholeVolume : Math.Min(a, b) / (a + b) < Config.MinCutShare) continue;
                    hit = true; int secretSide = -1;
                    if (_secretChunk == k.Id) { double s = n.Dot(SecretPos.Value) - e; if (Math.Abs(s) < .3) FindSecret(); else secretSide = s > 0 ? 1 : 0; }
                    Chunks.Remove(k);
                    for (int i = 0; i < 2; i++)
                    {
                        var t = k.Target + n * ((i == 1 ? 1 : -1) * (Staged ? Config.FineGap : .2));
                        var c = NewChunk(i == 0 ? lo : hi, i == 0 ? a : b, k.Offset);
                        c.Target = new Vec3(Clamp(t.X, -.5, .5), Math.Min(.3, Math.Max(0, t.Y) + .02), Clamp(t.Z, -.06, .7));
                        if (i == secretSide) _secretChunk = c.Id;
                    }
                }
            }
            return hit;
        }
        /// <summary>Arka arkaya tam kesimler katlanır: 1,5 → 1,75 → 2.</summary>
        public double PerfectNow => Math.Min(2, Config.PerfectMul + .25 * Math.Max(0, _perfRun - 1)); private int _perfRun; private bool GuideWas;
        // ---------- ince kesim: her kesik su sıçratır, ince doğranan ve şekil çizilen meyve daha sulu olur ----------
        private ICollection<int> _only; private double _style = 1; private int _styled; /// <summary>Parmak meyvenin üstünde: parçalar yerinde bekler.</summary>
        public bool Holding; public int FoodNo => _foodN; private void Spray() { int n = 4; double v = Config.SprayShare * Config.PiecesPerFood / n * PieceValue; for (int i = 0; i < n; i++) _pieces.Add(new Piece { T = _r.Range(.15, .4), Food = Slot(JuiceKind), V = v }); Emit(Ev.Spray, n); }
        private double Fine => Staged ? (1 + Config.FineStep * Math.Min(Cuts, Config.FineSteps)) * _style : 1;
        private double PieceValue => (Staged ? Scenes.CutMul * KnifeMul * (1 + .1 * (Config.Blades(_knife) - 1)) : 1) * (Has(Perk.Big) ? Config.PerkBig : 1) * _foodValue * (_iced ? Config.IceMul : 1) * (_perfect ? Staged ? PerfectNow : Config.PerfectMul : 1) * Fine * (_blade == Blade.Magnet ? Config.MagnetMul : 1);
        /// <summary>Usta kesimi: 1 X, 2 Z, 3 yıldız. Meyve başına her şekil bir kez; en büyüğü sayılır.</summary>
        public bool Master(int kind) { if (Over || !Staged || !CutNow || !FoodOn || Cuts < 1 || (_styled & 1 << kind) != 0) return false; _styled |= 1 << kind; double m = kind == 1 ? Config.StyleX : kind == 2 ? Config.StyleZ : Config.StyleStar; if (m <= _style) return false; _style = m; Spray(); AddJuice(Slot(JuiceKind), kind * Config.PerGlass); /* şeklin ödülü o anda bardakta görünür */ Emit(Ev.Style, kind); return true; }
        private Chunk NewChunk(Body b, double volume, Vec3 off) { var c = new Chunk { Id = ++_ids, Body = b, Share = volume / WholeVolume, Offset = off, Target = off, Center = b.Center }; Chunks.Add(c); return c; }
        private static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;

        private void FindSecret()
        {
            _secretChunk = -1; SecretPos = null; _p.Secrets++;
            if (SecretIsItem) { _itemToday = true; _p.Album++; Emit(Ev.SecretFound, 1, _p.Album); }
            else { int c = Price * Config.SeedPrice; _p.Coins += c; Result.SeedCoins += c; Emit(Ev.SecretFound, 0, c); }
        }

        /// <summary>Bileme taşına bir sürtme. Üçüncüde bıçak bilenir ve çılgın bıçak başlar.</summary>
        public bool Hone()
        {
            if (Over || !CutNow || !StoneOn || StoneIn > 0 || Clock - _honeAt < .09) return false;
            _honeAt = Clock; _hone++; Emit(Ev.HoneStroke, _hone); if (_hone < Config.HoneTaps) return true;
            Emit(Ev.Honed); StartFrenzy(); return true;
        }
        private void StartFrenzy() { Sharp = 1; _hone = 0; if (StoneOn) { StoneOn = false; _wait = .05; } Frenzy = Config.FrenzySeconds; Emit(Ev.FrenzyStart); }

        // ================= PİŞİR =================
        public bool TapPot()
        {
            if (Over || !CookNowOk || !CanCook || CookSlot < 0 || CookBatch < 1) return false;
            CookProgress += 1.0 / Config.CookTaps(_cook); Emit(Ev.PotTap); return true;
        }

        /// <summary>Parmak kazanda dönüyor (tur). Dolunca köpük yükselir; EndStir tam o anda gelirse altın bardak.</summary>
        public bool StirPot(double turns)
        {
            if (Over || !CookNowOk || !CanCook || CookSlot < 0 || CookBatch < 1) { Stirring = false; return false; }
            Stirring = true; if (Foam > 0) return true; CookProgress += turns / (Config.StirTurns(_cook) * (Staged ? .38 / (1 + .04 * _cook) : 1)); if (CookProgress >= 1) RaiseFoam(); return true;
        }
        public void EndStir() { if (!Stirring) return; Stirring = false; if (Foam > 0 && !Over) CookNow(true); }
        private void RaiseFoam() { CookProgress = 1; Foam = 1; Emit(Ev.FoamUp); }

        private bool _firstGold, _itemToday; private int CounterMax => Staged ? 40 : Config.CounterPerFood;
        private void StepPot(double dt)
        {
            var on = new int[3]; foreach (var g in Glasses) on[g.Food]++;
            int best = -1; double bv = -1e9;
            for (int j = 0; j < Foods.Length; j++)
            {
                if (Pot[j] < Config.PerGlass || on[j] >= CounterMax) continue;
                double v = (Customers.Count(c => Foods[j] == c.Want) + (_first != null && _first.Want == Foods[j] ? 9 : 0) - on[j]) * 1000 + Pot[j];
                if (v > bv) { bv = v; best = j; }
            }
            if (CookProgress > 0 && CookSlot >= 0 && Pot[CookSlot] >= Config.PerGlass && on[CookSlot] < CounterMax) best = CookSlot;
            if (best != CookSlot) { CookSlot = best; CookProgress = Foam = 0; }
            CookBatch = best < 0 ? 0 : Math.Min(!CanCook ? 1 : Staged ? Scenes.Batch : Config.Batch, Math.Min((int)(Pot[best] / Config.PerGlass), CounterMax - on[best]));
            if (best < 0) return;
            if (Foam > 0) { Foam -= dt / Config.FoamSeconds(_p.Band); if (Foam <= 0) CookNow(false); return; }
            if (On == SceneKind.Cook) { if (CookProgress >= 1 && !Stirring) CookNow(false); return; } /* kazan sahnesinde yalnız parmak pişirir */ CookProgress += dt * (!CanCook ? Config.EasyCook : Config.AutoCook) / (Config.CookSeconds(_cook) * CookBatch);
            if (CookProgress < 1) return; if (Stirring) RaiseFoam(); else CookNow(false);
        }

        private void CookNow(bool gold)
        {
            int best = CookSlot; CookProgress = Foam = 0; if (best < 0 || CookBatch < 1) return; if (_first != null && _first.Want == Foods[best]) _first = null; gold |= Has(Perk.Gold) && ++_cooked % 3 == 0; if (Staged && _p.HasPet(4) && !_firstGold) { _firstGold = true; gold = true; Emit(Ev.Pet, 4); } int golds = !gold ? 0 : Staged ? 1 + _cook / 4 : 1;
            for (int i = 0; i < CookBatch; i++)
            {
                Pot[best] -= Config.PerGlass; bool called = _called[best] >= Config.PerGlass / 2.0; _called[best] = Math.Max(0, _called[best] - Config.PerGlass);
                Glasses.Add(new Glass { Food = best, Called = called, Gold = i < golds, FlyIn = .42 + i * .09 });
            }
            if (On == SceneKind.Cook) Point(CookBatch + Math.Min(golds, CookBatch)); Emit(Ev.Cooked, Foods[best], CookBatch); if (gold) Emit(Ev.GoldGlass, Foods[best]);
        }

        // ================= SERVİS =================
        public bool CanFill(Customer c) => c.AtCounter && (c.Fill > 0 || Glasses.Any(g => g.FlyIn <= 0 && Foods[g.Food] == c.Want));

        /// <summary>Müşteriye dokunuş: bardağı doldurur; suyu kazandaysa önceliğe alır; hiç yoksa meyvesini çağırır.</summary>
        public bool TapCustomer(Customer c)
        {
            if (Over || !ServeNow || !CanServe || !Customers.Contains(c)) return false;
            if (CanFill(c)) { FillOnce(c, true, Staged); return true; } if (Staged) return false;
            int j = Slot(c.Want); if (Glasses.Any(g => g.Food == j)) return false;
            if (Day >= Config.CookDay && Pot[j] >= Config.PerGlass) { _first = c; return true; }
            return CallFood(c.Want);
        }

        public bool CallFood(int food)
        {
            if (Over || Staged || Foods.Length < 2 || !Foods.Contains(food)) return false;
            _pick = food; bool golden = FoodKind == Config.GoldenFood;
            bool empty = FoodOn && (Twist == Twist.Pinata || Twist == Twist.Bomb); /* bunlardan su çıkmaz: seçilen meyve hemen arkasından gelir */ if (empty) { NextFood = food; Emit(Ev.FoodCalled, food); return true; } if (FoodOn && !golden && JuiceKind == food) { _foodCalled = true; _pick = null; }
            else if (FoodOn && Cuts == 0 && !golden) { _keep = JuiceKind; Chunks.Clear(); FoodOn = false; _wait = .05; _foodN--; if (SecretPos != null) { SecretPos = null; _secretChunk = -1; _secretsToday--; } }
            if (_pick != null) NextFood = food; Emit(Ev.FoodCalled, food); return true;
        }

        /// <summary>Savurma: tek kaydırmada geçilen her hazır müşteri bardağını tek seferde alır; art arda 2 ve 3 kişi ek ödül getirir.</summary>
        public void BeginSweep() => _chain = 0;
        public bool Sweep(Customer c)
        {
            if (Over || !ServeNow || !CanServe || !Customers.Contains(c) || !CanFill(c)) return false;
            Emit(Ev.Swept, c.Id, Slot(c.Want)); FillOnce(c, true, true); _chain = _chain % 3 + 1;
            int pay = Price * Config.ChainPay(_chain); if (pay > 0) { Earn(pay); if (Staged && _chain == 3) Point(1); Emit(Ev.Chain, _chain, pay); } return true;
        }

        private void FillOnce(Customer c, bool byPlayer, bool whole = false)
        {
            if (c.Fill <= 0) { var g = Glasses.Where(x => x.FlyIn <= 0 && Foods[x.Food] == c.Want).OrderByDescending(x => x.Gold).First(); Glasses.Remove(g); c.Called = g.Called; c.Gold = g.Gold; }
            c.Fill = whole ? 1 : Math.Min(1, c.Fill + 1.0 / Config.FillTaps(_serve) + .001); if (byPlayer) c.Patience = Math.Min(Config.Patience, c.Patience + Config.TapPatience);
            Emit(Ev.GlassFilled, c.Id, byPlayer ? 1 : 0); if (c.Fill < 1) return;
            int pay = Price * (c.Gold ? Config.GoldMul : 1);
            bool gd = c.Gold; if (c.Need > 1) { c.Need--; c.Fill = 0; c.Gold = false; c.Patience = Config.Patience * (c.Mix ? Config.MixPatience : 1); if (c.Mix) c.Want = c.Order[c.Order.Length - c.Need]; Earn(pay); Count(gd); Emit(Ev.VipSip, c.Id, pay); CheckGoal(); return; }
            if (c.Crown) pay += Price * Config.VipPay; if (c.Mix) { pay += Price * Config.MixPay; Emit(Ev.MixDone, c.Id, pay); } Customers.Remove(c); Earn(pay); Count(gd); if (Staged && c.Crown) Point(2); _p.Feast = Math.Min(FeastNeed, _p.Feast + (_p.HasPet(6) ? .2 + .1 * _p.PetStage(6) : 0) + (c.Called ? Config.CalledFoodCharge : 1)); Emit(Ev.Served, c.Id, pay);
            if (c.Want == _runFood) _run++; else { _runFood = c.Want; _run = 1; }
            if (_run >= 3 && Foods.Length > 1) { _run = 0; Earn(Price * 2); Emit(Ev.SeriesBonus, c.Want, Price * 2); }
            CheckGoal();
        }
        private void Count(bool gold = false) { if (On == SceneKind.Final) for (int q = 1; q < Rounds && Glasses.Count > 0; q++) { Glasses.RemoveAt(Glasses.FindIndex(g => !g.Gold) is int gi && gi >= 0 ? gi : 0); Result.Served++; Result.Score += 2; } Result.Served++; Result.Score += (FinalRush ? 2 : 1) * (gold && Staged ? 2 : 1); }
        private void Miss() { Result.Missed++; _rival += _steal; }
        private void CheckGoal() { if (!_goalSaid && Score >= Goal) { _goalSaid = true; Emit(Ev.GoalReached); } }

        // ================= JOKERLER =================
        public bool UseFeast() { if (Over || !FeastReady || Staged && !(On == SceneKind.Serve && Mini == null || On == SceneKind.Final)) return false; _p.Feast = 0; FeastNeed = Config.Round(FeastNeed * 1.8); CallGiant(); return true; }
        private void CallGiant() { _giant = 0; _eat = 0; _p.Giants++; Emit(Ev.GiantCame); }
        public bool UseTool(Tool t, bool fromAd = false)
        {
            if (Over || _p.TopDay < (t == Tool.Rage ? Config.RageDay : Config.BellDay)) return false;
            if (Staged && !(On == SceneKind.Cut && Mini == null)) return false; if (t == Tool.Rage && Frenzy > 0) return false; // sürerken basmak hak yakmaz
            if (!fromAd) { if (_p.Tools[(int)t] <= 0) return false; _p.Tools[(int)t]--; }
            if (t == Tool.Rage) StartFrenzy(); else _bells++; if (Staged) RivalStun = Config.ShockSeconds; else if (Surging) { Surging = false; RivalStun = Config.ShockSeconds; Emit(Ev.Shock); } // güç, çıldıran rakibi durdurur
            return true;
        }

        // ================= ZAMAN =================
        public void Step(double dt)
        {
            if (Over || OfferExtra) return; Clock += dt; if (Staged) { StepStaged(dt); return; }
            StepFood(dt); StepPieces(dt); StepPot(dt);
            foreach (var g in Glasses) g.FlyIn -= dt;
            if (Frenzy > 0) { Frenzy -= dt; _wait = Math.Min(_wait, .05); }
            StepGiant(dt); StepRival(dt); StepDay(dt); if (!Over && !OfferExtra) StepCustomers(dt);
        }

        private void StepFood(double dt)
        {
            if (StoneOn)
            {
                if (StoneIn > 0) { if ((StoneIn -= dt) <= 0) Emit(Ev.StoneLanded); }
                else if ((_stoneT += dt) > Config.StoneAuto) { StoneOn = false; Sharp = 1; _hone = 0; _wait = .05; Emit(Ev.StoneGone); } // dokunmayan çocuk takılı kalmaz
                return;
            }
            if (!FoodOn) { _wait -= dt; if (_wait > 0) return; if (IsBlunt) { StoneOn = true; StoneIn = Config.StoneDrop; _stoneT = 0; _hone = 0; Emit(Ev.StoneDropped); } else DropFood(); return; }
            if (!Landed) { _dropIn -= dt; if (_dropIn <= 0) { Landed = true; Emit(Ev.FoodLanded); } return; }
            if (Twist == Twist.Bomb && (_twistT += dt) > Config.BombSeconds) { int c = Price * 2; Earn(c); Emit(Ev.BombGone, c); Clear(.15); return; }
            if (Twist == Twist.Pinata && (_twistT += dt) > Config.PinataSeconds) { Clear(.2); return; }
            if (Var(Variant.Night) && GuideAngle is double ga) GuideAngle = ga + dt * (_p.Band == AgeBand.Under13 ? .3 : .55) * (_foodN % 2 == 0 ? 1 : -1); if (Clock - _lastCut < .05) return;
            _only = null; if (Staged) { if (_back > 0 && (_back -= dt) <= 0 && Chunks.Count > 0) { Spray(); Emit(Ev.BoomerangCut); } } /* bumerang aynı çizgiden döner: yeni kesik atmaz, su sıçratır */ else if (_back > 0 && (_back -= dt) <= 0 && Chunks.Any(c => c.DieIn <= 0)) { var m = new Vec3(_backN.X, _backN.Y * -1, _backN.Z).Normalized; if (Run(m, _backD * -1, 1)) { double lim = Staged ? Config.Bite(_p.Band) : Config.BurstVolume(_knife) + Cuts * .018; foreach (var c in Chunks) if (c.DieIn <= 0 && c.Share < lim) c.DieIn = _r.Range(.2, .34); Emit(Ev.BoomerangCut); } }
            double e = 1 - Math.Exp(-13 * dt);
            if (Staged && Cuts > 0 && !Holding && Clock - _lastCut > Config.IdleAfter(Cuts)) { int w = 0; foreach (var c in Chunks.OrderByDescending(x => x.Center.Z - x.Center.Y)) if (c.DieIn <= 0) c.DieIn = .06 + .11 * w++; } // el çekildi: kalanlar sırayla kazana
            if (Cuts > 0 && !Holding && Clock - _lastCut > Config.GatherAfter) { double sw = 0, mx = 0, my = 0; foreach (var c in Chunks) if (c.DieIn <= 0) { sw += c.Share; mx += (c.Center.X + c.Target.X) * c.Share; my += (c.Center.Y + c.Target.Y) * c.Share; } double off = sw > 0 ? Math.Sqrt(mx * mx + my * my) / sw : 0; if (off > Config.GatherFrom) { double q = (1 - Math.Exp(-5 * dt)) * (off - Config.GatherFrom * .75) / off; var pull = new Vec3(-mx / sw * q, -my / sw * q, 0); foreach (var c in Chunks) if (c.DieIn <= 0) c.Target = new Vec3(c.Target.X + pull.X, c.Target.Y + pull.Y, c.Target.Z); } } // kalan parça kenarda, puan panelinin altında beklemez: ortaya kayar
            foreach (var c in Chunks.ToArray())
            {
                c.Offset = Vec3.Lerp(c.Offset, c.Target, e);
                if (c.DieIn > 0 && (c.DieIn -= dt) <= 0) Burst(c);
            }
            if (Chunks.Count == 0) { FoodOn = false; _wait = .35 / Math.Pow(1.06, _knife); }
        }

        private int AutoFood(int prev, bool ahead)
        {
            int f = Foods[_r.Index(Foods.Length)];
            if (f == prev && Foods.Length > 1 && _r.Next() < .6) f = Foods[(Array.IndexOf(Foods, f) + 1) % Foods.Length];
            bool stuck = Foods.Any(q => Customers.Count(c => c.Want == q) >= 2 && Pot[Slot(q)] < Config.PerGlass && !Glasses.Any(g => Foods[g.Food] == q)); // iki misafir aynı şeyi bekliyor ve hiç yok: sıradaki kesin o
            if (Foods.Length > 1 && (_r.Next() < Config.AutoPick || stuck))
            {
                double b = 0; for (int j = 0; j < Foods.Length; j++)
                {
                    double n = Customers.Count(c => c.Want == Foods[j]) * Config.PerGlass - Pot[j] - Glasses.Count(g => g.Food == j) * Config.PerGlass - (ahead && Foods[j] == prev ? Config.PiecesPerFood : 0);
                    if (n > b) { b = n; f = Foods[j]; }
                }
            }
            return f;
        }

        private void DropFood()
        {
            _foodCalled = _pick != null; int f = _pick ?? NextFood ?? AutoFood(JuiceKind, false); _pick = null;
            JuiceKind = f; NextFood = AutoFood(JuiceKind, true); if (_keep != null) { NextFood = _keep; _keep = null; }
            if (_bells > 0 || Var(Variant.Gold) && _foodN % 3 == 1) { _bells = Math.Max(0, _bells - 1); FoodKind = Config.GoldenFood; _foodValue = Staged ? Scenes.GoldMul : Config.GoldenMul; } else { FoodKind = JuiceKind; _foodValue = 1; }
            bool golden = FoodKind == Config.GoldenFood; _foodN++; _perfect = false; Cuts = 0; _style = 1; _styled = 0; _only = null; FoodOn = true; Landed = false;
            _dropIn = .63 + (golden || (Kind == DayKind.Boss && _foodN % 3 == 1) ? .65 : 0);
            Chunks.Clear(); var k = NewChunk(Whole, WholeVolume, new Vec3()); SecretPos = null; _secretChunk = -1;
            if (golden || (Day > 1 && _foodN % 4 == 3 && _secretsToday < Config.SecretsPerDay))
            {
                if (!golden) _secretsToday++; SecretIsItem = Staged ? !_itemToday && _p.Album < Config.AlbumSize : _p.Secrets % 3 == 2 && _p.Album < Config.AlbumSize; /* günde bir eşya: raf her gün biraz dolar */
                SecretPos = new Vec3(_r.Range(-.6, .6), _r.Range(-.3, .45), _r.Range(-.95, .95)); _secretChunk = k.Id;
            }
            GuideAngle = (Day > 1 || _foodN > 3) && (Staged && Day > 3 ? _foodN % 2 == 0 : _foodN % 3 == 2) ? _r.Range(0, Math.PI) : (double?)null; PickTwist(golden || _foodCalled || ExtraUsed); if (Twist == Twist.Pinata || Twist == Twist.Bomb) NextFood = JuiceKind; Emit(Ev.FoodDropped, FoodKind, JuiceKind);
        }

        /// <summary>Kaçıncı meyvenin huylu olacağı günden bellidir: 3. günden zırh, 4. günden bomba, ödül gününde pinyata.</summary>
        private void PickTwist(bool golden)
        {
            Twist = Twist.None; Shell = 0; _twistT = 0; _iced = false; if (Staged) { if (Var(Variant.Night)) { if (!golden) { GuideAngle = _r.Range(-.9, .9); SecretPos = null; _secretChunk = -1; } return; } if (Var(Variant.Ice)) { if (!golden && Frenzy <= 0 && _foodN % 3 != 0) { Twist = Twist.Ice; Ice = _iceSaid = 1; GuideAngle = null; } return; } if (golden || !Var(Variant.Bomb) || Frenzy > 0) return; if (_foodN % 3 == 0) Twist = Twist.Bomb; else if (_foodN % 4 == 1 && _foodN > 1) { Twist = Twist.Armor; Shell = Config.ArmorHits; } if (Twist != Twist.None) { GuideAngle = null; if (Twist == Twist.Bomb) { SecretPos = null; _secretChunk = -1; } } return; } if (golden || Day < 3 || Frenzy > 0 && _foodN % 2 == 0) return; int k = _foodN;
            if (Mission == Mission.Golden) { if (k % 2 == 0) Twist = Twist.Pinata; } else if (k - _lastTwist < 3) { } else if (_bomb && k % 6 == 4) Twist = Twist.Bomb; else if (_armor && k % 5 == 3) Twist = Twist.Armor; else if (_pinata && k % 11 == 7) Twist = Twist.Pinata;
            if (_bombIn > 0) { _bombIn--; Twist = Twist.Bomb; } else if (_spell > 0) { _spell--; Twist = Twist.Armor; }
            if (Twist == Twist.None) return; _lastTwist = k; Met(Twist == Twist.Bomb ? 1 : Twist == Twist.Armor ? 0 : 3); Shell = Twist == Twist.Armor ? Config.ArmorHits : Twist == Twist.Pinata ? Config.PinataHits : 0; GuideAngle = null; if (Twist != Twist.Armor) { SecretPos = null; _secretChunk = -1; }
        }

        private void Burst(Chunk c)
        {
            if (_secretChunk == c.Id) { _secretChunk = -1; SecretPos = null; Emit(Ev.SecretLost); }
            int n = Math.Max(3, Config.Round(c.Share * Config.PiecesPerFood)); Chunks.Remove(c); Emit(Ev.ChunkBurst, c.Id, n);
            for (int i = 0; i < n; i++) _pieces.Add(new Piece { T = _blade == Blade.Magnet ? _r.Range(.2, .55) : Staged ? _r.Range(.4, 1) : _r.Range(.9, 1.7), Food = Slot(JuiceKind), V = PieceValue, Called = _foodCalled });
        }

        private void StepPieces(double dt)
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                var p = _pieces[i]; p.T -= dt;
                if (p.T <= 0)
                {
                    if (p.Flying) { _pieces.RemoveAt(i); _incoming[p.Food]--; if (Staged) { AddJuice(p.Food, p.V); continue; } Pot[p.Food] += p.V; if (p.Called) _called[p.Food] += p.V; continue; }
                    if (Pot[p.Food] + _incoming[p.Food] < PotCap) { p.Flying = true; p.T = .42; _incoming[p.Food]++; }
                    else
                    {   // kazan dolu: sandığa, sandık da doluysa anında satışa
                        _pieces.RemoveAt(i); if (_crate.Count < Config.CrateCapacity) { _crate.Add(p); continue; }
                        _spill += p.V / Config.PerGlass * Price * Config.SpillSale; int c = (int)_spill; if (c > 0) { _spill -= c; _p.Coins += c; Result.SpillCoins += c; Emit(Ev.Spilled, c); }
                        continue;
                    }
                }
                _pieces[i] = p;
            }
            if (_crate.Count == 0 || _pieces.Count >= 70) return;
            _refill += Config.CrateRefill * dt;
            while (_refill >= 1)
            {
                _refill--; int i = _crate.Count - 1; while (i >= 0 && Pot[_crate[i].Food] + _incoming[_crate[i].Food] >= Config.PotCapacity - 12) i--;
                if (i < 0) { _refill = 0; break; }
                var q = _crate[i]; _crate.RemoveAt(i); q.Flying = true; q.T = .42; _incoming[q.Food]++; _pieces.Add(q);
            }
        }

        private void StepGiant(double dt)
        {
            if (FeastReady)
            {
                if (_feastWait <= 0) Emit(Ev.FeastReady); _feastWait += dt;
                if (_feastWait > (Staged ? _p.Band == AgeBand.Under13 ? 1.5 : 4 : _p.Band == AgeBand.Under13 ? Config.FeastAutoUnder13 : Config.FeastAutoTeen) && (Staged || Queue.Count >= 3)) UseFeast();
            }
            else _feastWait = 0;
            if (_giant < 0) return; _giant += dt;
            if (_giant > .5 && _giant < 6 && (_eat -= dt) <= 0 && (Customers.Count > 0 || Queue.Count > 0))
            {
                _eat = 5.5 / _eats; int who = 0; if (Customers.Count > 0) { var c = Customers[0]; who = c.Id; if (_first == c) _first = null; if (c.Fill > 0) Glasses.Add(new Glass { Food = Slot(c.Want), Called = c.Called, Gold = c.Gold, FlyIn = .42 }); Customers.RemoveAt(0); } else Queue.RemoveAt(0);
                Earn(Price); Count(); Emit(Ev.GiantAte, Price, who); CheckGoal();
            }
            if (_giant >= 6.8) _giant = -1;
        }

        // ================= RAKİP =================
        private bool Has(Mission m) => Staged ? m == Mission.Thief && Var(Variant.Thief) || m == Mission.Vip && Var(Variant.Crown) : Mission == m || (Mission == Mission.Boss && m != Mission.Sprint);
        private void StepRival(double dt)
        {
            RivalStun = Math.Max(0, RivalStun - dt); double f = Staged ? .3 : DayTime / Config.DaySeconds; if (Staged) { if (RivalStun <= 0) StagedRival(dt); } else if (f < 1 && RivalStun <= 0)
            {
                if (Mission != Mission.Golden && absSurge && _surges < (Mission == Mission.Sprint ? 1 : 2) && f >= _surgeAt[_surges]) {
                    _surges++; var m = Mission == Mission.Boss ? (Foe)(_surges % 3) : Foe;
                    if (m == Foe.Mage && _armor) { _spell = 2; if (FoodOn && Cuts == 0 && Twist == Twist.None && FoodKind != Config.GoldenFood) { Twist = Twist.Armor; Met(0); _lastTwist = _foodN; Shell = Config.ArmorHits; GuideAngle = null; _spell--; } Emit(Ev.Spell); }
                    else if (m == Foe.Knight && _bomb) { _bombIn = 1; Emit(Ev.BombSent); }
                    else { Surging = true; _surgeT = Config.SurgeSeconds; Emit(Ev.Surge); }
                }
                if (Surging) { _rival += dt * Math.Max(0, Math.Min(Config.SurgeMax, (Score + Config.SurgeOver(_p.Band) - _rival) * .8)); if ((_surgeT -= dt) <= 0) { Surging = false; Emit(Ev.SurgeEnd); } }
                double diff = Score - _rival, band = diff < (_p.Band == AgeBand.Under13 ? 0 : -Config.BandLead) ? Config.BandSlow(_p.Band) : diff > Config.BandLead ? Config.BandFast : 1, rate = f > Config.RushFrom && f < Config.RushTo ? 1.7 : f < .12 ? .35 : .87;
                double ext = ExtraUsed ? .2 : 1; /* ek sürede rakip de satar, yavaşlar */ _rival += dt / Config.DaySeconds * Goal * _pace * rate * band * (FinalRush ? 2 : 1) * ext; bool learn = Day <= 3; double gap = diff - (learn ? 3 : Config.ChaseGap(_p.Band)); if (gap > 0) _rival += dt * ext * Math.Min(FinalRush ? 3 : 1.8, gap * (learn ? .2 : Config.ChaseRate)); // ilk üç gün oyuncu tanınır // önde olanın ensesinde: yarış son ana kadar sürer
            }
            if (Rival > _rivalSaid) { _rivalSaid = Rival; Emit(Ev.RivalSold, Rival); }
            if (!Staged && !FinalRush && Mission != Mission.Sprint && Day > 1 && DayTime >= Config.DaySeconds - FinalAt) { FinalRush = true; Emit(Ev.Final); }
            bool a = Ahead; if (Score + Rival > 3 && (_lead ?? !a) != a) { _lead = a; Emit(Ev.Lead, a ? 1 : 0); }
            if (Mission == Mission.Sprint && !Over && !OfferExtra && (Score >= Goal || Rival >= Goal)) { End(); return; }
            if (!Has(Mission.Thief)) return;
            if (Thief <= 0) { if ((_thiefWait -= dt) <= 0 && RivalStun <= 0 && Glasses.Any(g => g.FlyIn <= 0)) { Thief = .001; ThiefHolds = false; Emit(Ev.ThiefCame); } return; }
            double was = Thief; Thief += dt / Config.ThiefWalk; if (was < 1 && Thief >= 1) { var g = Glasses.LastOrDefault(x => x.FlyIn <= 0); if (g != null) { Glasses.Remove(g); ThiefHolds = true; Emit(Ev.ThiefStole, Foods[g.Food]); } }
            if (Thief >= 2) { if (ThiefHolds) _rival += 2; Thief = 0; _thiefWait = Staged ? 3 : Config.ThiefEvery; Emit(Ev.ThiefGone, ThiefHolds ? 1 : 0); }
        }
        /// <summary>Hırsıza dokunuldu: düşer, jeton saçar, bir süre satış yapamaz.</summary>
        private bool absSurge => Day > 2 && !Staged;
        public static readonly string[] RuleKeys = { "r-zirh", "r-bomba", "r-tarif", "r-pinyata" }; public string NewRule { get; private set; } private readonly bool _armor, _bomb, _mix, _pinata; private int _lastTwist = -9;
        private void Met(int i) { if (NewRule == RuleKeys[i]) Result.Rule = NewRule; }
        public bool HitThief()
        {
            if (Over || Thief <= 0) return false; if (Surging) { Surging = false; Emit(Ev.SurgeEnd); } Thief = 0; _thiefWait = Staged ? 3 : Config.ThiefEvery; if (Staged) Point(2); RivalStun = Config.RivalStun; int c = Price * Config.ThiefPay; Earn(c); if (ThiefHolds) Glasses.Add(new Glass { Food = 0, FlyIn = .3 }); ThiefHolds = false; Emit(Ev.ThiefHit, c); return true;
        }

        private void StepDay(double dt)
        {
            DayTime += dt; double f = DayTime / Config.DaySeconds; bool rush = f > Config.RushFrom && f < Config.RushTo;
            if (_mercy > 0 && f >= _mercyAt && !GiantHere) { _mercy--; _mercyAt += .14; CallGiant(); }
            if (Has(Perk.Giant) && !_guest && f >= Config.PerkGiantAt && !GiantHere) { _guest = true; CallGiant(); }
            if (Queue.Count == 0 && Customers.Count == 0 && _arrive < 1) _arrive = Math.Min(1, _arrive + dt * 1.5); // iskele boş kalmasın
            if (rush && !_rush) { _rush = true; Emit(Ev.RushStart); }
            _arrive += Demand / Config.DaySeconds * (rush ? Config.RushRate : Config.CalmRate) * dt; while (_arrive >= 1) { _arrive--; Queue.Add(Config.Patience); }
            if (DayTime < Config.DaySeconds) return;
            if (!ExtraUsed && !Ahead && Rival - Score < Math.Max(Config.ExtraOfferMin, (int)Math.Ceiling(Goal * Config.ExtraOfferRatio))) { OfferExtra = true; return; }
            End();
        }
        /// <summary>"Az kaldı" teklifi: reklam izlendiyse 15 saniye eklenir, izlenmediyse gün biter.</summary>
        public void AnswerExtra(bool accepted) { if (!OfferExtra) return; OfferExtra = false; ExtraUsed = true; if (!accepted) { End(); return; } if (Staged) { SceneTime = SceneLeft = Config.ExtraSeconds; for (int q = 0; q < 12; q++) Glasses.Add(new Glass { Food = q % Foods.Length, FlyIn = .2 + q * .04 }); return; }
            // izlenen reklam işe yarasın: bant boşalır, bekleyen herkese bardak hazır gelir, rakip iyice yavaşlar
            DayTime = Config.DaySeconds - Config.ExtraSeconds; _spell = _bombIn = 0; if (Twist == Twist.Pinata || Twist == Twist.Bomb) Clear(.1); int n = 0; foreach (var c in Customers) { int slot = Array.IndexOf(Foods, c.Want); if (slot >= 0 && Glasses.Count(g => g.Food == slot) < Config.CounterPerFood) Glasses.Add(new Glass { Food = slot, FlyIn = .3 + .15 * n++ }); }
        }

        private void StepCustomers(double dt)
        {
            _vipWait -= dt; _mixWait -= dt; if (Staged) StagedGuests(dt);
            for (int i = Queue.Count - 1; i >= 0; i--) if ((Queue[i] -= dt) <= 0) { Queue.RemoveAt(i); Miss(); Emit(Ev.Missed); }
            for (int s = 0; s < Config.Spots && Queue.Count > 0; s++)
            {
                if (Customers.Any(c => c.Spot == s)) continue;
                var c2 = new Customer { Id = ++_ids, Spot = s, Patience = Queue[0], WalkIn = 1.6 / (3.4 + _serve) + (Staged ? .12 : 0) }; c2.Want = Staged ? StagedWant(c2) : Foods[_r.Index(Foods.Length)];
                if (Has(Mission.Vip) && _vipWait <= 0 && s == 1) { _vipWait = Staged ? 4.5 : Config.VipEvery; c2.Need = Config.VipCups; c2.Crown = true; Emit(Ev.VipCame, c2.Id); }
                else if (_mix && Foods.Length > 1 && Mission != Mission.Sprint && _mixWait <= 0 && !Customers.Any(c => c.Vip || c.Mix)) { Met(2); _mixWait = Config.MixEvery; int a = c2.Want, b = Foods[(Slot(a) + 1 + _r.Index(Foods.Length - 1)) % Foods.Length]; c2.Order = _r.Next() < .5 ? new[] { a, a, b } : new[] { a, b, a }; c2.Need = Config.MixCups; c2.Patience = Config.Patience * Config.MixPatience; Emit(Ev.MixCame, c2.Id); }
                Queue.RemoveAt(0); Customers.Add(c2); Emit(Ev.CustomerCame, c2.Id, c2.Want);
            }
            foreach (var c in Customers.ToArray())
            {
                c.WalkIn -= dt; if ((c.Patience -= Swapping ? 0 : Has(Perk.Calm) ? dt * .4 : dt) > 0) continue;
                if (c.Fill > 0) Glasses.Add(new Glass { Food = Slot(c.Want), Called = c.Called, Gold = c.Gold, FlyIn = .42 }); // yarım bardak tezgâha döner
                Customers.Remove(c); if (_first == c) _first = null; Miss(); Emit(Ev.Missed, c.Id);
            }
            if (Staged && (On != SceneKind.Final || Swapping)) return; /* dağıtma sahnesinde ahtapot karışmaz */ _serveT += dt;
            if (Customers.Count + Queue.Count > 2) _bn[Glasses.Count >= 4 ? (int)Station.Serve : Pot.Sum() >= Config.PerGlass * 2 ? (int)Station.Cook : (int)Station.Knife] += dt;
            if (_serveT <= Config.ServeSeconds(_serve) * (!CanServe ? 1 : Config.AutoFill) / Config.FillTaps(_serve)) return;
            var next = Customers.Where(CanFill).OrderByDescending(c => c.Fill > 0).ThenBy(c => c.Patience).FirstOrDefault();
            if (next != null) { _serveT = 0; FillOnce(next, false); }
        }

        private void End()
        {
            Over = true; var r = Result; r.Rival = Rival; r.Won = Mission == Mission.Sprint && Score >= Goal || Score > Rival || Staged && Score == Rival;
            r.Stars = !r.Won ? 0 : Staged ? (Score >= Rival * (Day < 3 ? 1.2 : Scenes.Star3) ? 3 : Score >= Rival * (Day < 3 ? 1.07 : Scenes.Star2) ? 2 : 1) : Mission == Mission.Sprint ? (Rival <= Goal * .6 ? 3 : Rival <= Goal * .8 ? 2 : 1) : r.Served < Demand * Config.Star2 ? 1 : Score >= Rival * Config.Star3Lead ? 3 : 2; // üçüncü yıldız: açık ara fark
            r.CrateCoins = Config.Round(_crate.Count / (double)Config.PerGlass * Price * Config.CrateSale);
            r.AlbumCoins = _p.Album > 0 ? Math.Max(_p.Album, Config.Round(r.Sales * .01 * _p.Album)) : 0;
            r.Bottleneck = (Station)Array.IndexOf(_bn, _bn.Max());
        }
    }
}
