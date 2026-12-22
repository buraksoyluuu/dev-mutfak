using System; using System.Linq; using DevMutfak.Core;
namespace DevMutfak.Balance
{
    /// <summary>İlk 10 günün ilk denemede kazanılma oranı ve ortalama yıldız (ilk izlenim burada kurulur).</summary>
    public static class Early
    {
        public static void Run(int runs)
        {
            foreach (var b in Player.All.Take(4))
            {
                var win = new double[10]; var star = new double[10]; var gap = new double[10];
                for (int s = 1; s <= runs; s++) { var p = new Progress { Age = b.Age }; var r = new Rng((ulong)s); ulong n = (ulong)s * 777; for (int d = 1; d <= 10; d++) for (int t = 0; t < 8; t++) { if (d == 10) for (int i = 0; i < 9; i++) p.Stars[0][i] = Math.Max(2, p.Stars[0][i]); var q = new DaySim(p, d, ++n); Bot.PlayDay(q, b, r, p); p.Finish(q.Result); if (t == 0) { if (q.Result.Won) win[d - 1]++; star[d - 1] += q.Result.Stars; gap[d - 1] += q.Result.Served - q.Result.Rival; } while (p.Recommended is Station st && p.Buy(st)) { } if (q.Result.Won) break; } }
                Console.WriteLine($"{b.Name,-28} kazanma% " + string.Join(" ", win.Select(x => $"{100 * x / runs,4:0}")) + "   yıldız " + string.Join(" ", star.Select(x => $"{x / runs:0.0}")) + "   fark " + string.Join(" ", gap.Select(x => $"{x / runs,3:0}")));
            }
        }
    }
}
