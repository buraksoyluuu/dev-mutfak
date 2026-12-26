using System;
using System.Collections.Generic;
using System.Linq;
using DevMutfak.Core;

namespace DevMutfak.Balance
{
    /// <summary>Oyuncu tipi. Act: iki hamle arası sn, CutEvery: iki kesik arası sn, Tap: kazan/müşteriye bakma olasılığı.</summary>
    public sealed class Player
    {
        public string Name; public double Act, CutEvery, Tap, Pick, Perfect, Sweep, Stir, Gold; public int FeastAt = 3, Ads; public AgeBand Age = AgeBand.Adult; public bool Rich;
        public static readonly Player[] All =
        {
            new Player { Name = "Üç işi hızlı yapan", Act = .2, CutEvery = .53, Tap = .9, Pick = .85, Perfect = .7, Sweep = .9, Stir = .9, Gold = .6 },
            new Player { Name = "Normal", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7, Sweep = .9, Stir = .9, Gold = .6 },
            new Player { Name = "Yavaş ama dokunan çocuk", Act = .53, CutEvery = 1.13, Tap = .6, Pick = .3, Perfect = .3, Sweep = .4, Stir = .5, Gold = .15, Age = AgeBand.Under13 },
            new Player { Name = "Yavaş, yalnız kesen çocuk", Act = .63, CutEvery = 1.26, Tap = 0, Pick = 0, Perfect = .2, FeastAt = 99, Age = AgeBand.Under13 },
            new Player { Name = "Akşamları reklam izleyen", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7, Sweep = .9, Stir = .9, Gold = .6, Ads = 1 },
            new Player { Name = "Sınırsız jeton", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7, Sweep = .9, Stir = .9, Gold = .6, Rich = true },
        };
    }

    public sealed class FloorRun { public int Tries, Lost, Ads; public bool Done; public double Minutes => Tries * 1.4 + Ads * .5; }

    /// <summary>Oyunu baştan sona gerçek kurallarla oynayan bot.</summary>
    public static class Bot
    {
        public static void PlayDay(DaySim d, Player b, Rng r, Progress p)
        {
            double act = 0, cut = 0, tool = 0, mini = 0, tap = d.Staged ? Math.Max(.45, b.Tap) : b.Tap; bool monkey = false, thiefSeen = false, stir = false, gold = false; int held = 0, seen = -1, drops = 0; const double dt = 1 / 30.0;
            if (d.Day >= Config.PerkDay) { var pk = Config.PerksOf(d.Day, 0); d.Perk = r.Next() < .5 ? pk.Item1 : pk.Item2; }
            while (!d.Over)
            {
                d.Step(dt); act += dt; cut += dt; tool += dt;
                foreach (var e in d.Events) if (e.Type == Ev.FoodDropped) drops++;
                d.Events.Clear(); if (d.OfferExtra) { d.AnswerExtra(false); break; }
                if (d.Foods.Length > 1 && drops != seen)
                {
                    seen = drops; if (r.Next() < b.Pick)
                    {
                        int best = -1; double bs = -1e9;
                        for (int j = 0; j < d.Foods.Length; j++)
                        {
                            double n = d.Customers.Count(c => c.Want == d.Foods[j]) - d.Glasses.Count(g => g.Food == j) - d.Pot[j] / 40 + r.Next() * .2;
                            if (n > bs) { bs = n; best = d.Foods[j]; }
                        }
                        var mx = d.Customers.FirstOrDefault(c => c.Mix); if (mx != null && !d.Glasses.Any(g => d.Foods[g.Food] == mx.Want)) best = mx.Want; d.CallFood(best);
                    }
                }
                if (d.Thief > .45 && !thiefSeen) { thiefSeen = true; if (r.Next() < tap) d.HitThief(); } if (d.Thief <= 0) thiefSeen = false;
                if (d.Monkey > .55 && d.Monkey < 1 && !monkey) { monkey = true; if (r.Next() < Math.Max(.5, b.Tap)) d.HitMonkey(); } if (d.Monkey <= 0 || d.Monkey >= 1) monkey = false;
                if (d.FeastReady && d.Customers.Count + d.Queue.Count >= b.FeastAt) d.UseFeast();
                if (tool > 2.6 && (d.Surging || !d.Ahead && d.DayTime > 15) && b.Tap > 0) { tool = 0; if (!d.UseTool(Tool.Rage)) d.UseTool(Tool.Bell); }
                if (d.Swapping) { stir = false; act = cut = -b.Act * .8; continue; } if (d.Mini != null) { Mini(d, b, r, dt, ref mini); continue; } if (d.Staged && stir && !d.CookNowOk) stir = false;
                if (stir) { d.StirPot(dt * (b.Act < .4 ? 1.6 : 1)); if (d.Foam > 0) { stir = false; if (gold) d.EndStir(); act = 0; } else if (d.CookBatch < 1 || !d.Stirring) { stir = false; d.EndStir(); act = 0; } else if (++held > 90) { stir = false; d.EndStir(); } continue; }
                if (act < b.Act) continue; act = 0;
                if (r.Next() < tap)
                {
                    var ready = d.CanServe ? d.Customers.Where(d.CanFill).OrderByDescending(x => x.Fill > 0).ThenBy(x => x.Patience).ToList() : null;
                    if (ready != null && ready.Count > 0)
                    {   // savuran oyuncu kısa bir kaydırmada hepsini, dokunan yalnız birini
                        if (r.Next() < b.Sweep) { d.BeginSweep(); foreach (var c in ready) d.Sweep(c); act = -.12 * ready.Count; } else d.TapCustomer(ready[0]); continue;
                    }
                    if (d.CookBatch > 0 && (d.CookBatch > 1 || d.Customers.Count > 0) && (d.Glasses.Count < 4 || d.On == SceneKind.Cook) && d.CanCook) { if (r.Next() < (d.Staged ? Math.Max(.6, b.Stir) : b.Stir)) { stir = true; held = 0; gold = r.Next() < b.Gold; d.StirPot(0); continue; } if (d.TapPot()) continue; }
                }
                if (d.Twist == Twist.Ice && d.Landed) { d.Rub(b.Act * (b.Act < .4 ? 7 : 5)); cut = 0; continue; } if (cut < b.CutEvery) continue; cut = d.Staged && d.Cuts > 0 ? b.CutEvery * .45 : 0; if (d.StoneOn) { d.Hone(); continue; } if (d.Twist == Twist.Bomb && r.Next() < .75 + b.Perfect * .3) continue;
                bool perfect = d.GuideAngle != null && r.Next() < b.Perfect * (d.Staged && d.Now.Var == Variant.Night ? .75 : 1); double a = r.Range(0, Math.PI);
                // kamera eğimi: ekrandaki çizgi, meyvede yatık bir düzlemdir
                var n3 = new Vec3(Math.Sin(a), Math.Cos(a) * .75, Math.Cos(a) * .66).Normalized; double off = perfect ? 0 : r.Range(-.73, .73); if (d.Staged && d.Cuts > 0 && !perfect) { var big = d.Chunks.Where(c => c.DieIn <= 0).OrderByDescending(c => c.Share).FirstOrDefault(); if (big != null) off = n3.Dot(big.Center) + n3.Dot(big.Offset) + r.Range(-.25, .25); }
                if (d.Cut(n3, off, perfect) && d.Staged && d.Cuts >= 2) { double u = r.Next(); if (u < b.Perfect * .5) d.Master(1); else if (u < b.Perfect * .6) d.Master(2); }
            }
        }

        /// <summary>Kısa özel sahneler: beceri, hızla ve isabetle ölçülür.</summary>
        private static void Mini(DaySim d, Player b, Rng r, double dt, ref double t)
        {
            var m = d.Mini; t += dt; double miss = Math.Min(.5, b.Act * .6); switch (m.Kind)
            {
                case Special.Giant: if (t > b.CutEvery * .62) { t = 0; m.Swipe(m.WeakAngle + (r.Next() < miss ? .9 : 0)); } break;
                case Special.Throw: if (m.CanThrow && t > .45 + b.Act * 1.1) { var c = m.Catchers.FirstOrDefault(x => x.WalkIn <= 0); if (c == null) break; t = 0; m.Throw(m.XAt(c, SpecialSim.Flight) + (r.Next() < miss ? 1.6 : 0), c.Z); } break;
                case Special.Boss: if (t > b.CutEvery * .45) { var q = m.Shots.FirstOrDefault(x => !x.Bomb && !x.Back && x.T > .5); if (q != null) { t = 0; if (r.Next() > miss) m.Strike(q); } } break;
                default: foreach (var x in m.Beats) if (!x.Done && Math.Abs(x.At - m.Clock) < .04) { if (r.Next() < miss * .4) break; if (r.Next() < miss) break; m.Tap(); break; } break;
            }
        }

        public static FloorRun[] Play(Player b, ulong seed, int floors = 3, int maxTries = 400)
        {
            var p = new Progress { Age = b.Age }; var r = new Rng(seed); var o = new FloorRun[floors]; ulong n = seed * 1000;
            for (int f = 0; f < floors; f++)
            {
                var run = o[f] = new FloorRun(); if (!p.FloorOpen(f)) break; p.SetFloor(f); int N = Config.Floors[f].Days, ff = 0; var fails = new int[N + 1];
                List<int> Low() => Enumerable.Range(1, N).Where(d => p.Stars[f][d - 1] > 0 && p.Stars[f][d - 1] < 3).OrderBy(d => fails[d]).ThenByDescending(d => d).ToList();
                while (run.Tries < maxTries)
                {
                    int day, front = p.Front(f); var low = Low();
                    if (p.BossWon(f)) { if (true) { run.Done = true; break; } }
                    else if (p.CanPlay(f, front)) { if (ff >= 2 && low.Count > 0) { day = low[0]; ff = 0; } else day = front; }
                    else { if (low.Count == 0) break; day = low[0]; }
                    int before = p.Stars[f][day - 1]; if (b.Rich) p.Coins = 1000000000;
                    var d = new DaySim(p, Config.FirstDay(f) + day, ++n); PlayDay(d, b, r, p); p.Finish(d.Result); run.Tries++;
                    fails[day] = d.Result.Stars > before ? 0 : fails[day] + 1;
                    if (d.Result.Won) { if (day == front) ff = 0; } else { run.Lost++; if (day == front) ff++; }
                    if (b.Ads > 0) { p.Coins += p.LastEarn; run.Ads++; }
                    while (p.Recommended is Station s && p.Buy(s)) { }
                }
                if (!run.Done) break;
            }
            return o;
        }
    }
}
