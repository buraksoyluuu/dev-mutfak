using System;
using System.Collections.Generic;
using System.Linq;

namespace DevMutfak.Core
{
    /// <summary>Özel günler: her iki normal günden sonra biri gelir ve oyuncunun işini değiştirir. Kaybetmek yok, madalya var.</summary>
    public enum Special { Giant, Throw, FewCuts, Dance, Boss }
    /// <summary>Oynayışı değiştiren bıçaklar; özel günlerde kazanılır, satılmaz.</summary>
    public enum Blade { Normal, Chain, Boomerang, Magnet }
    public enum SEv { Hit, Weak, Layer, Treasure, Thrown, Caught, Splat, RivalHit, CutMade, RoundWon, RoundLost, NewRound, Beat, Good, Perfect, Miss, Launch, Returned, BossHit, Hurt, Boom, End }
    public readonly struct SEvent { public readonly SEv Type; public readonly int A, B; public SEvent(SEv t, int a = 0, int b = 0) { Type = t; A = a; B = b; } }

    /// <summary>Fırlat gününde bekleyen misafir. X ve Z yer düzleminde; Z küçüldükçe uzak.</summary>
    public sealed class Catcher { public int Id, Food; public double X, Z, Home, Speed, Phase, WalkIn; public bool Rival; }
    public sealed class Throwing { public int Id, Food; public double X, Z, T; }
    public sealed class Beat { public int Id; public double At; public int Side; public bool Done; }
    /// <summary>Boss gününde havadaki meyve. T: 0 rakipte, 1 bizde; Back: geri dönüyor.</summary>
    public sealed class Shot { public int Id, Food; public bool Bomb, Back; public double T, Speed, From, To, BackX, BackT; }

    public sealed class SpecialSim
    {
        public readonly Special Kind; public readonly int Tier; public readonly AgeBand Band; public readonly int[] Medals; public readonly List<SEvent> Events = new List<SEvent>();
        public double Clock, TimeLeft; public readonly double TotalTime; public int Score, Bonus; public bool Over { get; private set; } private readonly Rng _r; private int _ids; private bool Kid => Band == AgeBand.Under13;
        public int Medal { get { int n = 0; foreach (int m in Medals) if (Score >= m) n++; return Kind == Special.Boss ? BossMedal : n; } }

        // Dev Meyve
        public const int Layers = 4; public int Layer { get; private set; } public double Hp { get; private set; } public double LayerHp { get; } public double WeakAngle { get; private set; } public bool Core => Layer >= Layers; private double _lastHit = -9;
        // Fırlat
        public readonly List<Catcher> Catchers = new List<Catcher>(); public readonly List<Throwing> InAir = new List<Throwing>(); public int Glasses { get; private set; } public const double Flight = .55, Near = 1.6, Far = -4.6; public int NextGlass { get; private set; } private double _load;
        // Tek Kesik
        public static readonly (int need, int cuts)[][] Rounds = { new[] { (2, 1), (4, 2), (6, 3), (7, 3), (9, 4) }, new[] { (3, 2), (4, 2), (7, 3), (8, 4), (9, 4) }, new[] { (4, 2), (3, 2), (5, 3), (7, 3), (10, 4) }, new[] { (3, 2), (6, 3), (4, 2), (8, 4), (7, 3) }, new[] { (2, 1), (5, 3), (7, 3), (6, 3), (11, 4) } };
        /// <summary>İlk iki kademe özel günlerin, ötekiler günün oyununun bulmacaları.</summary>
        public (int need, int cuts)[] Puzzle => Rounds[Tier < 2 ? Tier : 2 + (Tier - 2) % 3];
        public readonly List<Body> Pieces = new List<Body>(); public int Round { get; private set; } public int CutsLeft { get; private set; } public int Need => Puzzle[Math.Min(Round, 4)].need; public int Hearts { get; private set; } public double Pause { get; private set; } public bool RoundWon { get; private set; } private bool _reset;
        // Kazan Dansı
        public readonly List<Beat> Beats = new List<Beat>(); public int Combo { get; private set; } public double Interval { get; } public const double Approach = 1.1; private int _tick;
        // Boss
        public readonly List<Shot> Shots = new List<Shot>(); public int BossHp { get; private set; } public int BossMax { get; } private double _launch = 1.2; private int _run, _launched; private int BossMedal => BossHp > 0 ? 0 : Hearts >= HeartMax ? 3 : Hearts >= HeartMax - 2 ? 2 : 1; public int HeartMax => Kid ? 6 : 5;

        public static Special KindOf(int n) => (Special)(n % 5); public static int TierOf(int n) => n / 5;
        /// <summary>n. özel gün, kaçıncı günün galibiyetinden sonra açılır.</summary>
        public static int AfterDay(int n) => 2 * (n + 1);

        /// <summary>Günün içindeki kısa sahne: süre sabittir, madalya sahneyi bitirmez. cups: atılacak bardak.</summary>
        public SpecialSim(Special kind, AgeBand band, ulong seed, double time, int cups) : this((int)kind, band, seed) { Short = true; TimeLeft = TotalTime = time; if (kind == Special.Throw) Glasses = Math.Min(16, cups); if (kind == Special.Dance) { Beats.RemoveAll(b => b.At > time - .55); foreach (var b in Beats) b.At -= .5; TotalTime = TimeLeft = Beats[Beats.Count - 1].At + .5; } }
        /// <summary>Kısa sahne; olaylardan kaçı günün kuralına işlendi.</summary>
        public readonly bool Short; public int Read;

        public SpecialSim(int n, AgeBand band, ulong seed)
        {
            Kind = KindOf(n); Tier = TierOf(n); Band = band; _r = new Rng(seed); int hard = Math.Min(3, Tier);
            switch (Kind)
            {
                case Special.Giant: TotalTime = 26; LayerHp = Hp = (Kid ? 6 : 8) + hard * 2; Medals = new[] { 2, 4, 4 + (Kid ? 10 : 16) }; NewWeak(); break;
                case Special.Throw: TotalTime = 45; Glasses = 15; Medals = Kid ? new[] { 4, 8, 11 } : new[] { 5, 9, 13 }; for (int i = 0; i < 4; i++) Spawn(i); break;
                case Special.FewCuts: TotalTime = 0; Hearts = Kid ? 4 : 3; Medals = new[] { 2, 4, 5 }; StartRound(); break;
                case Special.Dance:
                    Interval = 60.0 / (Kid ? 88 : 104 + hard * 8); int id = 0; double at = 2.2; for (int bar = 0; bar < 8; bar++) { int[] steps = bar < 2 ? new[] { 0, 2 } : bar % 4 == 3 ? new[] { 0, 1, 2, 3 } : bar % 2 == 0 ? new[] { 0, 1, 2 } : new[] { 0, 2, 3 }; foreach (int q in steps) Beats.Add(new Beat { Id = id, At = at + q * Interval, Side = id++ % 2 }); at += 4 * Interval; }
                    TotalTime = at + .6; Medals = new[] { (int)(Beats.Count * .7), (int)(Beats.Count * 1.2), (int)(Beats.Count * 1.65) }; break;
                default: TotalTime = 60; BossMax = BossHp = (Kid ? 14 : 18) + hard * 4; Hearts = HeartMax; Medals = new[] { 1, 2, 3 }; break;
            }
            TimeLeft = TotalTime;
        }
        private void Emit(SEv t, int a = 0, int b = 0) => Events.Add(new SEvent(t, a, b));
        private void End() { if (Over) return; Over = true; Emit(SEv.End, Medal); }

        public void Step(double dt)
        {
            if (Over) return; Clock += dt; if (TotalTime > 0 && (TimeLeft = TotalTime - Clock) <= 0) { TimeLeft = 0; End(); return; }
            if (Kind == Special.Throw) StepThrow(dt); else if (Kind == Special.FewCuts) StepCuts(dt); else if (Kind == Special.Dance) StepDance(); else if (Kind == Special.Boss) StepBoss(dt);
        }

        // ---------- Dev Meyve: kat kat soy, çekirdeğe in; çekirdekte her kaydırma jeton ----------
        private void NewWeak() => WeakAngle = _r.Range(.15, 1) * (_r.Next() < .5 ? -1 : 1) + (_r.Next() < .3 ? Math.PI / 2 : 0);
        /// <summary>Ekrandaki kaydırma açısı (radyan, yukarı pozitif). Parlayan çizgi boyunca kesmek üç vuruş sayılır.</summary>
        public bool Swipe(double angle, bool onLine = true)
        {
            if (Over || Kind != Special.Giant || Clock - _lastHit < .1) return false; _lastHit = Clock; double q = Math.Abs(Math.IEEERemainder(angle - WeakAngle, Math.PI)); bool weak = onLine && q < (Kid ? .5 : .36);
            if (Core) { Bonus++; Score++; Emit(SEv.Treasure, 1); if (Score >= (Short ? Layers + 8 : Medals[2])) End(); return true; }
            Hp -= weak ? 3 : 1; Emit(weak ? SEv.Weak : SEv.Hit, Layer); if (weak) NewWeak(); if (Hp > 0) return true;
            Layer++; Score = Layer; Hp = LayerHp; NewWeak(); Emit(SEv.Layer, Layer); return true;
        }

        // ---------- Fırlat ----------
        private void Spawn(int i) { double z = i % 3 == 0 ? _r.Range(.2, 1.3) : i % 3 == 1 ? _r.Range(-1.9, -.8) : _r.Range(-4.1, -3); Catchers.Add(new Catcher { Id = ++_ids, Food = _r.Index(5), Home = _r.Range(-1.3, 1.3), Z = z, Speed = (.55 + .25 * Math.Min(3, Tier) + .03 * Score) * _r.Range(.7, 1.3) * (Kid ? .75 : 1), Phase = _r.Range(0, 6), WalkIn = .5 }); }
        /// <summary>Bardağı yer düzlemindeki noktaya fırlatır.</summary>
        public bool Throw(double x, double z) { if (Over || Kind != Special.Throw || Glasses <= 0 || _load > 0) return false; Glasses--; _load = .4; InAir.Add(new Throwing { Id = ++_ids, Food = NextGlass, X = x, Z = Math.Max(Far - .6, Math.Min(Near + .4, z)) }); NextGlass = _r.Index(5); Emit(SEv.Thrown, _ids); return true; }
        public bool CanThrow => Glasses > 0 && _load <= 0;
        /// <summary>Misafirin şu andan t saniye sonraki yeri.</summary>
        public double XAt(Catcher c, double t) => c.Rival ? c.X + c.Speed * t : c.Home + Math.Sin((Clock + t) * c.Speed * 1.6 + c.Phase) * 1.05;
        private int _spawned = 4; private double _rivalIn = 9;
        private void StepThrow(double dt)
        {
            _load -= dt; if ((_rivalIn -= dt) <= 0) { _rivalIn = 11; if (!Catchers.Any(c => c.Rival)) Catchers.Add(new Catcher { Id = ++_ids, Rival = true, X = -3.6, Home = -3.6, Z = -2.4, Speed = 1.25 }); }
            foreach (var c in Catchers.ToArray()) { c.WalkIn -= dt; if (c.Rival) { if ((c.X += c.Speed * dt) > 3.7) Catchers.Remove(c); } else c.X = XAt(c, 0); }
            foreach (var g in InAir.ToArray())
            {
                if ((g.T += dt / Flight) < 1) continue; InAir.Remove(g); double r = Kid ? 1.05 : .72; var hit = Catchers.Where(c => c.WalkIn <= 0 || c.Rival).OrderBy(c => D(c, g)).FirstOrDefault(c => D(c, g) < r);
                if (hit == null) { Emit(SEv.Splat, g.Id); Combo = 0; } else { Catchers.Remove(hit); Combo++; Score++; if (hit.Rival) { Bonus += 5; Emit(SEv.RivalHit, g.Id, hit.Id); } else { Bonus += Math.Min(4, Combo); Emit(SEv.Caught, g.Id, hit.Id); Spawn(_spawned++); } }
            }
            if (Glasses == 0 && InAir.Count == 0) End();
        }
        private static double D(Catcher c, Throwing g) => Math.Sqrt((c.X - g.X) * (c.X - g.X) + (c.Z - g.Z) * (c.Z - g.Z) * .7);

        // ---------- Tek Kesik: az kesikle herkese dilim ----------
        private void StartRound() { Pieces.Clear(); Slicer.Split(Slicer.Fruit(), new Vec3(0, 0, 1), .35, out var disc, out _); Pieces.Add(disc); // ön yüzü açık: etli yuvarlak
            CutsLeft = Puzzle[Round].cuts; _reset = false; RoundWon = false; Emit(SEv.NewRound, Round, Need); }
        /// <summary>Gerçek kesim. Hiçbir parçayı bölmeyen kaydırma hak yemez.</summary>
        public bool Slice(Vec3 n, double d)
        {
            if (Over || Kind != Special.FewCuts || Pause > 0 || CutsLeft <= 0) return false; n = n.Normalized; double whole = Slicer.Fruit().Volume; bool hit = false;
            foreach (var b in Pieces.ToArray()) { if (!Slicer.Split(b, n, d, out var lo, out var hi)) continue; double x = lo.Volume / whole, y = hi.Volume / whole; if (Math.Min(x, y) < .008) continue; hit = true; Pieces.Remove(b); Pieces.Add(lo); Pieces.Add(hi); }
            if (!hit) return false; CutsLeft--; Emit(SEv.CutMade, Pieces.Count, CutsLeft);
            if (Pieces.Count >= Need) { RoundWon = true; Pause = 1.7; Score = Round + 1; Bonus += 2 + CutsLeft * 3; Emit(SEv.RoundWon, Round); } else if (CutsLeft == 0) { Pause = 1.4; Hearts--; _reset = true; Emit(SEv.RoundLost, Hearts); }
            return true;
        }
        private void StepCuts(double dt) { if (Pause <= 0 || (Pause -= dt) > 0) return; Pause = 0; if (RoundWon) { if (Round == 4) { End(); return; } Round++; StartRound(); } else if (_reset) { if (Hearts <= 0) { End(); return; } StartRound(); } }

        // ---------- Kazan Dansı ----------
        private double GoodWindow => Kid ? .27 : .2; private double PerfectWindow => Kid ? .13 : .09;
        public bool Tap()
        {
            if (Over || Kind != Special.Dance) return false; var b = Beats.Where(x => !x.Done).OrderBy(x => Math.Abs(x.At - Clock)).FirstOrDefault(); if (b == null || Math.Abs(b.At - Clock) > GoodWindow) return false;
            b.Done = true; Combo++; bool p = Math.Abs(b.At - Clock) <= PerfectWindow; Score += p ? 2 : 1; if (Combo % 5 == 0) Bonus += 2; Emit(p ? SEv.Perfect : SEv.Good, b.Id, Combo); return true;
        }
        private void StepDance() { while (Clock >= (Short ? 1.7 : 2.2) + _tick * Interval) { Emit(SEv.Beat, _tick % 4); _tick++; } foreach (var b in Beats) if (!b.Done && Clock > b.At + GoodWindow) { b.Done = true; Combo = 0; Emit(SEv.Miss, b.Id); } }

        // ---------- Boss: atılanı kes, geri yolla ----------
        public bool Strike(Shot s)
        {
            if (Over || s.Back || !Shots.Contains(s) || s.T < .22) return false;
            if (s.Bomb) { Shots.Remove(s); _run = 0; Damage(); Emit(SEv.Boom, s.Id); return true; }
            s.Back = true; s.BackX = s.From + (s.To - s.From) * s.T; s.BackT = s.T; _run++; Bonus++; Emit(SEv.Returned, s.Id, _run); return true;
        }
        private void Damage() { if (Short) { Emit(SEv.Hurt, Hearts); return; } Hearts--; Emit(SEv.Hurt, Hearts); if (Hearts <= 0) End(); }
        private void StepBoss(double dt)
        {
            bool mad = BossHp <= BossMax / 2; foreach (var s in Shots.ToArray())
            {
                if (s.Back) { s.T -= dt * 2.6; if (s.T > 0) continue; Shots.Remove(s); int hit = _run > 0 && _run % 4 == 0 ? 2 : 1; BossHp = Math.Max(0, BossHp - hit); Emit(SEv.BossHit, BossHp, hit); if (BossHp <= 0) { Score = BossMedal; End(); return; } continue; }
                s.T += dt * s.Speed; if (s.T < 1.06) continue; Shots.Remove(s); if (s.Bomb) { Bonus++; continue; } _run = 0; Damage(); if (Over) return;
            }
            if ((_launch -= dt) > 0) return; double quick = (Kid ? 1.35 : 1.1) - .1 * Math.Min(3, Tier); _launch = mad ? quick * .82 : quick; int n = mad && _launched % 3 == 2 ? 2 : 1;
            for (int i = 0; i < n; i++) { _launched++; double to = _r.Range(-1, 1) * 1.15; if (n == 2) to = i == 0 ? -.95 : .95; var s = new Shot { Id = ++_ids, Food = _r.Index(6), Bomb = _launched > 3 && _launched % 5 == 0, From = _r.Range(-.4, .4), To = to, Speed = (Kid ? .5 : .62) * (mad ? 1.15 : 1) }; Shots.Add(s); Emit(SEv.Launch, s.Id, s.Bomb ? 1 : 0); }
        }
    }
}
