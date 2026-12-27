using System;
using System.Collections.Generic;
using System.Globalization;

namespace DevMutfak.Core
{
    /// <summary>Sürüm çıkmadan uzaktan değişen ayarlar. Bilinmeyen ya da bozuk değer yok sayılır; her sayı güvenli aralığa sıkıştırılır.</summary>
    public static class Remote
    {
        public static string MinVersion = "", RecVersion = ""; public static bool AdsLive = true;
        public static void Apply(IDictionary<string, string> v)
        {
            if (v == null) return; string S(string k) => v.TryGetValue(k, out var x) && x != null ? x.Trim() : null; int I(string k, int d, int lo, int hi) => int.TryParse(S(k), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? Math.Max(lo, Math.Min(hi, n)) : d;
            MinVersion = S("min_supported_version") ?? MinVersion; RecVersion = S("recommended_version") ?? RecVersion; AdsLive = (S("ads_live") ?? (AdsLive ? "true" : "false")) != "false";
            Config.BetweenFrom = I("inter_from", Config.BetweenFrom, 3, 99); Config.BetweenEvery = I("inter_every", Config.BetweenEvery, 2, 99); Config.BetweenKid = I("inter_every_kid", Config.BetweenKid, 3, 99);
            Config.AdCap[0] = I("ad_cap_kid", Config.AdCap[0], 0, 12); Config.AdCap[1] = Config.AdCap[2] = I("ad_cap", Config.AdCap[1], 0, 30); Config.OfferGap = I("offer_gap", Config.OfferGap, 2, 99);
            Reminders.Level = I("push_level", Reminders.Level, 0, 2); Reminders.DayMax = I("push_day_max", Reminders.DayMax, 1, 2); if (S("push_mute") is string mute) { Reminders.Mute.Clear(); foreach (var x in mute.Split(',')) if (x.Trim() != "") Reminders.Mute.Add(x.Trim().ToLowerInvariant()); }
        }
        /// <summary>a sürümü b'den eski mi ("0.5.0" &lt; "0.10"). Okunamayan sürüm kimseyi kilitlemez.</summary>
        public static bool Older(string a, string b)
        {
            int[] P(string s) { if (string.IsNullOrEmpty(s)) return null; var q = s.Split('.'); var r = new int[4]; for (int i = 0; i < q.Length && i < 4; i++) if (!int.TryParse(q[i], NumberStyles.None, CultureInfo.InvariantCulture, out r[i])) return null; return r; }
            var x = P(a); var y = P(b); if (x == null || y == null) return false; for (int i = 0; i < 4; i++) if (x[i] != y[i]) return x[i] < y[i]; return false;
        }
        public static bool MustUpdate(string mine) => Older(mine, MinVersion); public static bool ShouldUpdate(string mine) => !MustUpdate(mine) && Older(mine, RecVersion);
    }
}
