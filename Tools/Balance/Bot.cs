using System;
using System.Collections.Generic;
using System.Linq;
using DevMutfak.Core;

namespace DevMutfak.Balance
{
    /// <summary>Oyuncu tipi. Act: iki hamle arası sn, CutEvery: iki kesik arası sn, Tap: kazan/müşteriye bakma olasılığı.</summary>
    public sealed class Player
    {
        public string Name; public double Act, CutEvery, Tap, Pick, Perfect; public int FeastAt = 3, Ads; public AgeBand Age = AgeBand.Adult; public bool Rich;
        public static readonly Player[] All =
        {
            new Player { Name = "Üç işi hızlı yapan", Act = .2, CutEvery = .53, Tap = .9, Pick = .85, Perfect = .7 },
            new Player { Name = "Normal", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7 },
            new Player { Name = "Yavaş ama dokunan çocuk", Act = .53, CutEvery = 1.13, Tap = .6, Pick = .3, Perfect = .3, Age = AgeBand.Under13 },
            new Player { Name = "Yavaş, yalnız kesen çocuk", Act = .63, CutEvery = 1.26, Tap = 0, Pick = 0, Perfect = .2, FeastAt = 99, Age = AgeBand.Under13 },
            new Player { Name = "Akşamları reklam izleyen", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7, Ads = 1 },
            new Player { Name = "Sınırsız jeton", Act = .33, CutEvery = .87, Tap = .9, Pick = .85, Perfect = .7, Rich = true },
        };
    }

    public sealed class FloorRun { public int Tries, Lost, Ads; public bool Done; public double Minutes => Tries * 1.4 + Ads * .5; }

    /// <summary>Oyunu baştan sona gerçek kurallarla oynayan bot.</summary>
    public static class Bot
    {
        public static void PlayDay(DaySim d, Player b, Rng r, Progress p)
        {
            double act = 0, cut = 0, hone = 0, tool = 0; int seen = -1, drops = 0; const double dt = 1 / 30.0;
            while (!d.Over)
            {
                d.Step(dt); act += dt; cut += dt; hone += dt; tool += dt;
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
                        d.CallFood(best);
                    }
                }
                if (d.FeastReady && d.Customers.Count + d.Queue.Count >= b.FeastAt) d.UseFeast();
                if (hone > .66 && d.Sharp < .1 && d.Frenzy <= 0) { hone = 0; d.Hone(); }
                if (tool > 2.6 && d.Customers.Count + d.Queue.Count > 5) { tool = 0; if (!d.UseTool(Tool.Rage)) d.UseTool(Tool.Bell); }
                if (act < b.Act) continue; act = 0;
                if (r.Next() < b.Tap)
                {
                    var c = d.Day >= Config.ServeDay ? d.Customers.Where(d.CanFill).OrderByDescending(x => x.Fill > 0).ThenBy(x => x.Patience).FirstOrDefault() : null;
                    if (c != null) { d.TapCustomer(c); continue; }
                    if (d.CookBatch > 0 && (d.CookBatch > 1 || d.Customers.Count > 0) && d.Glasses.Count < 4 && d.TapPot()) continue;
                }
                if (cut < b.CutEvery) continue; cut = 0;
                bool perfect = d.GuideAngle != null && r.Next() < b.Perfect; double a = r.Range(0, Math.PI);
                // kamera eğimi: ekrandaki çizgi, meyvede yatık bir düzlemdir
                var n3 = new Vec3(Math.Sin(a), Math.Cos(a) * .75, Math.Cos(a) * .66).Normalized; d.Cut(n3, perfect ? 0 : r.Range(-.73, .73), perfect);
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
                    if (p.BossWon(f)) { if (p.StarSum(f) >= Config.ExitGate(f) || low.Count == 0) { run.Done = p.StarSum(f) >= Config.ExitGate(f); break; } day = low[0]; }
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
