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
        }
        /// <summary>a sürümü b'den eski mi ("0.5.0" &lt; "0.10"). Okunamayan sürüm kimseyi kilitlemez.</summary>
        public static bool Older(string a, string b)
        {
            int[] P(string s) { if (string.IsNullOrEmpty(s)) return null; var q = s.Split('.'); var r = new int[4]; for (int i = 0; i < q.Length && i < 4; i++) if (!int.TryParse(q[i], NumberStyles.None, CultureInfo.InvariantCulture, out r[i])) return null; return r; }
            var x = P(a); var y = P(b); if (x == null || y == null) return false; for (int i = 0; i < 4; i++) if (x[i] != y[i]) return x[i] < y[i]; return false;
        }
        public static bool MustUpdate(string mine) => Older(mine, MinVersion); public static bool ShouldUpdate(string mine) => !MustUpdate(mine) && Older(mine, RecVersion);
    }

    public enum Note { Egg, Card, Daily, Rival, Blade, Pets, Story, Cup }

    /// <summary>
    /// Cihazda kurulan hatırlatmalar: oyunda gerçekten bekleyen bir şeyi haber verir. Satış, reklam ya da suçlama yok; günde en çok bir tane,
    /// gece çıkmaz, 2 hafta girmeyen rahat bırakılır.
    /// </summary>
    public static class Reminders
    {
        /// <summary>Çocukta okul çıkışı, gençte akşamüstü, yetişkinde iş sonrası.</summary>
        public static TimeSpan Hour(AgeBand b) => b == AgeBand.Under13 ? new TimeSpan(17, 10, 0) : b == AgeBand.Teen ? new TimeSpan(18, 40, 0) : new TimeSpan(20, 10, 0);
        public static List<(Note note, DateTime at, int arg)> Plan(Progress p, DateTime now)
        {
            var l = new List<(Note, DateTime, int)>(); if (p.PushOn != 1 || p.Age == null) return l; var used = new HashSet<Note>(); var h = Hour(p.Band); int next = p.NextDay ?? p.TopDay; var foe = (int)Config.FoeOf(next); var (blade, days) = p.NextPrize;
            void Add(int d, Note n, int arg = 0) { if (used.Add(n)) l.Add((n, now.Date.AddDays(d) + h, arg)); }
            if (p.Egg >= 0) Add(1, Note.Egg, p.Egg); else if (p.CupIn && !p.CupDone && Progress.DayGap(now.ToString("yyyyMMdd", CultureInfo.InvariantCulture), p.WeekEnd) > 1) Add(1, Note.Cup); else if (p.CardLeft > 0) Add(1, Note.Card); else if (p.DailyDay != "") Add(1, Note.Daily, p.DailyGame % 5); else Add(1, Note.Rival, foe);
            if (p.DailyDay != "" && !used.Contains(Note.Daily)) Add(2, Note.Daily, p.DailyGame % 5); else Add(2, Note.Rival, foe);
            Add(4, Note.Rival, foe); if (blade != null && days <= 3) Add(6, Note.Blade, (int)blade.Value); else if (p.PetTotal > 0) Add(6, Note.Pets, FirstPet(p)); Add(9, Note.Pets, FirstPet(p)); Add(14, Note.Story); return l;
        }
        private static int FirstPet(Progress p) { for (int i = 0; i < Progress.PetCount; i++) if (p.HasPet(i)) return i; return -1; }
    }
}
