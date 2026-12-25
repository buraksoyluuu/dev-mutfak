using System; using System.Collections.Generic; using System.Linq; using DevMutfak.Core;
namespace DevMutfak.Balance
{
    /// <summary>Sahneli günler: gün gün ilk denemede kazanma oranı, puan, sahne payları. Her oyuncu bir de hiç geliştirme almadan oynar: fark büyükse geliştirmeler işe yarıyor demektir.</summary>
    public static class StagedDays
    {
        public static void Run(int runs, int days = 24)
        {
            foreach (var b in Player.All.Take(4)) foreach (bool buy in new[] { true, false })
            {
                var win = new double[days]; var sc = new double[days]; var rv = new double[days]; var tries = new double[days]; var st = new double[days]; var led = new double[days]; var coin = new double[days]; var lv = new double[days]; var n = new int[days]; var part = new Dictionary<int, double[]>();
                System.Threading.Tasks.Parallel.For(1, runs + 1, s =>
                {
                    var p = new Progress { Age = b.Age, SceneFrom = 1 }; var r = new Rng((ulong)s);
                    for (int k = 0; k < days; k++) for (int t = 0; t < 8; t++)
                    {
                        int abs = k + 1; var d = new DaySim(p, abs, (ulong)(s * 1000 + k * 10 + t)); bool behind = false; d.OnStep = () => { if (d.Rival > d.Score) behind = true; }; Bot.PlayDay(d, b, r, p); p.Finish(d.Result); var q = d.Result;
                        lock (win) { tries[k]++; if (t == 0) { n[k]++; if (q.Won) win[k]++; sc[k] += q.Score; rv[k] += q.Rival; st[k] += q.Stars; if (behind) led[k]++; coin[k] += q.Total; lv[k] += p.Level(Station.Knife); if (!part.TryGetValue(k, out var a)) part[k] = a = new double[4]; for (int i = 0; i < d.PartScore.Count && i < 4; i++) a[i] += d.PartScore[i] - (i > 0 ? d.PartScore[i - 1] : 0); } }
                        if (buy) while (p.Recommended is Station x && p.Buy(x)) { } if (q.Won) break; if (t == 7) p.Stars[Config.Locate(abs).floor][Config.Locate(abs).day - 1] = 1;
                    }
                });
                string Row(string h, Func<int, string> f) => $"  {h,-9}" + string.Join("", Enumerable.Range(0, days).Select(k => f(k).PadLeft(5)));
                Console.WriteLine($"\n{b.Name}{(buy ? "" : " — geliştirme almadan")}"); Console.WriteLine(Row("gün", k => (k + 1).ToString())); Console.WriteLine(Row("kazanma%", k => (100 * win[k] / n[k]).ToString("0"))); Console.WriteLine(Row("puan", k => (sc[k] / n[k]).ToString("0"))); Console.WriteLine(Row("rakip", k => (rv[k] / n[k]).ToString("0"))); if (!buy) continue;
                Console.WriteLine(Row("geride%", k => (100 * led[k] / n[k]).ToString("0"))); Console.WriteLine(Row("yıldız", k => (st[k] / n[k]).ToString("0.0"))); Console.WriteLine(Row("deneme", k => (tries[k] / n[k]).ToString("0.0"))); Console.WriteLine(Row("jeton", k => (coin[k] / n[k]).ToString("0"))); Console.WriteLine(Row("bıçak sv", k => (lv[k] / n[k]).ToString("0"))); for (int i = 0; i < 4; i++) { int q = i; Console.WriteLine(Row("sahne " + (i + 1), k => (part[k][q] / n[k]).ToString("0"))); }
            }
        }
    }
}
namespace DevMutfak.Balance
{
    /// <summary>Kupa maçları: tur tur ilk denemede kazanma oranı; 6. güne normal oynayarak gelen oyuncu.</summary>
    public static class CupRuns
    {
        public static void Run(int runs)
        {
            foreach (var b in Player.All.Take(4)) foreach (int day in new[] { 6, 14, 22 })
            {
                var w = new double[3]; var sc = new double[3]; var rv = new double[3]; int all = 0; System.Threading.Tasks.Parallel.For(1, runs + 1, s =>
                {
                    var p = new Progress { Age = b.Age, SceneFrom = 1 }; var r = new Rng((ulong)s); for (int k = 1; k < day; k++) for (int t = 0; t < 8; t++) { var d = new DaySim(p, k, (ulong)(s * 1000 + k * 10 + t)); Bot.PlayDay(d, b, r, p); p.Finish(d.Result); while (p.Recommended is Station x && p.Buy(x)) { } if (d.Result.Won) break; if (t == 7) p.Stars[Config.Locate(k).floor][Config.Locate(k).day - 1] = 1; }
                    bool ok = true; for (int c = 0; c < 3; c++) { var d = new DaySim(p, p.CupLevel, (ulong)(s * 77 + c), c); Bot.PlayDay(d, b, r, p); ok &= d.Result.Won; lock (w) { if (d.Result.Won) w[c]++; sc[c] += d.Score; rv[c] += d.Rival; } } if (ok) lock (w) all++;
                });
                Console.WriteLine($"{b.Name,-28} gün {day,2}  " + string.Join("   ", Enumerable.Range(0, 3).Select(c => $"tur {c + 1}: %{100 * w[c] / runs:0} ({sc[c] / runs:0}-{rv[c] / runs:0})")) + $"   üçü birden %{100.0 * all / runs:0}");
            }
        }
    }
}
