using System; using System.Collections.Generic; using System.Linq; using DevMutfak.Core;
namespace DevMutfak.Balance
{
    /// <summary>Sahneli günler: ilk denemede kazanma oranı, puan, süre ve sahne başına puan. Yeni oyuncu 1–5. günü, eski kayıt 2. adanın ilk beş gününü oynar.</summary>
    public static class StagedDays
    {
        public static void Run(int runs)
        {
            foreach (int from in new[] { 1, 11 }) foreach (var b in Player.All.Take(4))
            {
                Console.WriteLine($"\n{b.Name} (gün {from}'den)"); var L = new List<(int k, bool won, int stars, int score, int rival, double sec, int served, int coins, int extra)>(); var part = new Dictionary<(int, int), List<int>>();
                for (int s = 1; s <= runs; s++)
                {
                    var p = new Progress { Age = b.Age, SceneFrom = Environment.GetEnvironmentVariable("ESKI") != null ? 0 : from }; var r = new Rng((ulong)s); if (from > 1) { for (int i = 0; i < 10; i++) p.Stars[0][i] = 2; p.Levels[0] = new[] { 6, 6, 5 }; }
                    for (int k = 0; k < 5; k++) for (int t = 0; t < 6; t++)
                    {
                        var d = new DaySim(p, from + k, (ulong)(s * 100 + k * 10 + t)); Bot.PlayDay(d, b, r, p); p.Finish(d.Result); if (t == 0) { L.Add((k, d.Result.Won, d.Result.Stars, d.Result.Score, d.Result.Rival, d.Clock, d.Result.Served, d.Result.Total, d.SpareSeconds)); for (int i = 0; i < d.PartScore.Count; i++) { if (!part.TryGetValue((k, i), out var l)) part[(k, i)] = l = new List<int>(); l.Add(d.PartScore[i] - (i > 0 ? d.PartScore[i - 1] : 0)); } } while (p.Recommended is Station st && p.Buy(st)) { } if (d.Result.Won) break;
                    }
                }
                foreach (var g in L.GroupBy(x => x.k)) Console.WriteLine($"  {g.Key + 1}. gün  kazanma %{100.0 * g.Count(x => x.won) / g.Count(),3:0}  yıldız {g.Average(x => x.stars):0.0}  puan {g.Average(x => x.score),4:0}–{g.Average(x => x.rival),3:0}  {g.Average(x => x.sec):0} sn  artan {g.Average(x => x.extra):0.0}  servis {g.Average(x => x.served):0}  jeton {g.Average(x => x.coins):0}  sahne: {string.Join(" ", part.Where(q => q.Key.Item1 == g.Key).OrderBy(q => q.Key.Item2).Select(q => q.Value.Average().ToString("0")))}");
            }
        }
    }
}
