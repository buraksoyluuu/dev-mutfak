using System;
using System.Globalization;
using System.Linq;

namespace DevMutfak.Balance
{
    public static class Program
    {
        public static int Main(string[] a)
        {
            if (a.Length > 0 && a[0] == "sahne") { StagedDays.Run(a.Length > 1 ? int.Parse(a[1]) : 40); return 0; } if (a.Length > 0 && a[0] == "kupa") { CupRuns.Run(a.Length > 1 ? int.Parse(a[1]) : 40); return 0; } if (a.Length > 0 && a[0] == "ilk") { Early.Run(20); return 0; }
            int runs = a.Length > 0 ? int.Parse(a[0]) : 10; bool stuck = false; CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Console.WriteLine($"Kat başına dakika, {runs} koşunun ortancası (en az–en çok)\n\n| Oyuncu | Kat 1 | Kat 2 | Kat 3 | Kaybedilen gün % |\n|---|---|---|---|---|");
            foreach (var b in Player.All)
            {
                var R = Enumerable.Range(1, runs).AsParallel().Select(s => Bot.Play(b, (ulong)s)).ToArray();
                if (R.Any(x => x.Any(f => f == null || !f.Done))) { stuck = true; Console.WriteLine($"| {b.Name} | TAKILDI | | | |"); continue; }
                var cols = Enumerable.Range(0, 3).Select(f => { var m = R.Select(x => x[f].Minutes).OrderBy(x => x).ToArray(); return $"{m[m.Length / 2]:0} ({m[0]:0}–{m[m.Length - 1]:0})"; });
                Console.WriteLine($"| {b.Name} | {string.Join(" | ", cols)} | {100.0 * R.Sum(x => x.Sum(f => f.Lost)) / R.Sum(x => x.Sum(f => f.Tries)):0} |");
            }
            return stuck ? 1 : 0;
        }
    }
}
