using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DevMutfak.Core
{
    public enum Note { Egg, Card, Daily, Rival, Blade, Pets, Story, Cup, Food, League, Stuck, NewKind, Gift }

    /// <summary>
    /// Cihazda kurulan hatırlatmalar: oyunda gerçekten bekleyen bir şeyi haber verir. Satış, reklam ya da suçlama yok; gece çıkmaz.
    /// 13 altında günde en çok bir ve lig yarışı yok; gençte yalnız lig ya da kupa günü iki; yetişkinde günde en çok iki. Açılmadıkça seyrekleşir.
    /// </summary>
    public static class Reminders
    {
        /// <summary>Uzaktan ayar: 0 kapalı, 1 seyrek, 2 olağan; yetişkinin günlük sınırı; susturulan türler.</summary>
        public static int Level = 2, DayMax = 2; public static readonly HashSet<string> Mute = new HashSet<string>();
        public const int MissMax = 3, GiftAfter = 7;
        private static readonly int[] Often = { 1, 2, 3, 5, 7, 10, 14, 21, 30 }, Kid = { 1, 2, 4, 7, 10, 14, 30 }, Rare = { 2, 7, 14, 30 };

        /// <summary>Alışılan oynama saati; henüz bilinmiyorsa çocukta okul çıkışı, gençte akşamüstü, yetişkinde iş sonrası. Okul günü 16'dan önce çocuğa ve gence gitmez.</summary>
        public static DateTime When(Progress p, DateTime day)
        {
            var b = p.Band; int h = p.UsualHour; if (h < 0) return day.Date + (b == AgeBand.Under13 ? new TimeSpan(17, 10, 0) : b == AgeBand.Teen ? new TimeSpan(18, 40, 0) : new TimeSpan(20, 10, 0));
            bool rest = day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday; int lo = b == AgeBand.Adult || rest ? 10 : 16, hi = b == AgeBand.Under13 ? 19 : b == AgeBand.Teen ? 20 : 21; return day.Date.AddHours(Math.Max(lo, Math.Min(hi, h))).AddMinutes(10);
        }
        /// <summary>Günün ikinci haberi ilkinden en az iki saat uzakta.</summary>
        private static DateTime Second(Progress p, DateTime first) { if (p.Band == AgeBand.Adult) return first.Date + (first.Hour >= 16 ? new TimeSpan(12, 40, 0) : new TimeSpan(19, 10, 0)); return first.Hour >= 19 ? first.AddHours(-3) : first.AddHours(2); }

        public static List<(Note note, DateTime at, int arg)> Plan(Progress p, DateTime now)
        {
            var l = new List<(Note, DateTime, int)>(); if (p.PushOn != 1 || p.Age == null || Level == 0) return l;
            bool kid = p.Band == AgeBand.Under13, rare = Level == 1 || p.PushMiss >= MissMax; int next = p.NextDay ?? p.TopDay, foe = (int)Config.FoeOf(next); var (blade, left) = p.NextPrize; var used = new Dictionary<Note, int>(); /* dün çıkan tür bugün yinelenmez; yumurta ve kupa hariç */ Note last = Note.Story, was = Enum.TryParse(p.PushLast, true, out Note w) && w != Note.Egg && w != Note.Cup ? w : Note.Story;
            string Key(int d) => now.Date.AddDays(d).ToString("yyyyMMdd", CultureInfo.InvariantCulture); bool On(Note n) => !Mute.Contains(n.ToString().ToLowerInvariant()); int Used(Note n) => used.TryGetValue(n, out int k) ? k : 0;
            bool InWeek(int d) => p.WeekEnd != "" && Progress.DayGap(Key(d), p.WeekEnd) > 0;
            // Gerçekten bekleyenler, sonra genel çağrılar. real: ikinci haber yalnız bekleyen bir şey varsa gider.
            bool Fits(Note n, int d, out int arg)
            {
                arg = 0; switch (n)
                {
                    case Note.Egg: arg = p.Egg; return p.Egg >= 0;
                    case Note.Cup: arg = Progress.CupRounds - p.CupRound; return p.CupIn && !p.CupDone && InWeek(d);
                    case Note.Food: arg = p.Hungry; return p.Treats > 0 && arg >= 0;
                    case Note.Stuck: arg = foe; return p.NextDay is int k && p.FailDay == k && p.FailCount >= 2;
                    case Note.Card: return p.CardLeft > 0;
                    case Note.NewKind: arg = p.NextKind; return arg >= 0;
                    case Note.Daily: arg = p.DailyGame % 5; return p.DailyDay != "";
                    case Note.Rival: arg = foe; return true;
                    case Note.Blade: arg = blade == null ? 0 : (int)blade.Value; return blade != null && left <= 3;
                    case Note.Pets: arg = FirstPet(p); return true;
                    case Note.Story: return d >= 5;
                    default: return false;
                }
            }
            bool Put(int d, DateTime at, bool real)
            {
                foreach (var n in new[] { Note.Egg, Note.Cup, Note.Food, Note.Stuck, Note.Card, Note.NewKind, Note.Daily, Note.Rival, Note.Blade, Note.Pets, Note.Story })
                {
                    if (real && n >= Note.Rival && n <= Note.Story) continue; bool twice = n == Note.Rival || n == Note.Daily || n == Note.Pets; if (!On(n) || n == last || d == 1 && n == was || Used(n) > (twice && !real ? 1 : 0) || !Fits(n, d, out int arg)) continue;
                    if (Used(n) > 0 && (arg < 0 || !Spent(d))) continue; l.Add((n, at, Used(n) > 0 ? arg + Alt : arg)); used[n] = Used(n) + 1; last = n; return true;
                }
                return false;
            }
            // Bir haber ikinci kez ancak öbürleri bitince gider.
            bool Spent(int d) { foreach (Note n in Enum.GetValues(typeof(Note))) if (On(n) && n != last && Used(n) == 0 && Fits(n, d, out _)) return false; return true; }

            int race = -1, need = 0; if (!kid && !rare && On(Note.League) && p.WeekEnd != "" && p.League[0] > 0 && !p.CupDone) { race = Progress.DayGap(Key(0), p.WeekEnd) - 1; if (race < 1 || race > 7) race = -1; else { need = p.PointsToTop(Key(race)); if (need > 9) race = -1; } }
            foreach (int d in (rare ? Rare : kid ? Kid : Often).Concat(race > 0 ? new[] { race } : new int[0]).Distinct().OrderBy(x => x))
            {
                var at = When(p, now.Date.AddDays(d)); bool cupDay = false; if (d == race) { l.Add((Note.League, at, need)); last = Note.League; } else if (d >= GiftAfter && (d % GiftAfter == 0 || d == 30) && On(Note.Gift) && d != 21) { l.Add((Note.Gift, at, FirstPet(p))); last = Note.Gift; } else { if (!Put(d, at, false)) continue; cupDay = last == Note.Cup; }
                if (!kid && !rare && DayMax > 1 && (d == race || cupDay || p.Band == AgeBand.Adult && d <= 3)) Put(d, Second(p, at), true);
            }
            l.Sort((a, b) => a.Item2.CompareTo(b.Item2)); return l;
        }
        /// <summary>Aynı türün ikinci haberi başka sözle gider.</summary>
        public const int Alt = 100;
        private static int FirstPet(Progress p) { for (int i = 0; i < Progress.PetCount; i++) if (p.HasPet(i)) return i; return -1; }
    }

    public sealed partial class Progress
    {
        // ---- hatırlatma belleği: hepsi cihazda kalır ----
        public int[] Hours = new int[24]; public int PushMiss, GiftDays; public string PushSeen = "", PushLast = ""; public List<string> PushPlan = new List<string>();
        /// <summary>Oynanan saat; eski alışkanlık zamanla silinir.</summary>
        public void PlayedAt(int hour) { if (hour < 0 || hour > 23) return; Hours[hour]++; if (Hours.Sum() > 40) for (int i = 0; i < 24; i++) Hours[i] /= 2; }
        /// <summary>En çok oynanan saat; beş bölümden önce -1.</summary>
        public int UsualHour { get { if (Hours.Sum() < 5) return -1; int b = 0, v = -1; for (int i = 0; i < 24; i++) { int s = Hours[i] * 2 + Hours[(i + 1) % 24] + Hours[(i + 23) % 24]; if (s > v) { v = s; b = i; } } return b; } }
        /// <summary>Kurulan haberlerin saatleri; oyuna dönünce kaçının çıktığı buradan sayılır.</summary>
        public void Planned(IEnumerable<(DateTime at, string kind)> all) => PushPlan = all.Select(x => x.at.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + x.kind).ToList();
        /// <summary>Oyuna dönüldü: çıkmış haber sayısını verir ve üst üste açılmayanları sayar.</summary>
        public int PushBack(DateTime now) { string k = now.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture); bool Out(string x) => x.Length >= 12 && string.CompareOrdinal(x, 0, k, 0, 12) <= 0; foreach (var x in PushPlan) if (Out(x)) PushLast = x.Substring(12); int n = PushPlan.RemoveAll(Out); PushMiss = Math.Min(99, PushMiss + n); return n; }
        /// <summary>Haberden açıldıysa türünü verir; aynı haber ikinci kez sayılmaz.</summary>
        public string OpenedBy(string data) { if (string.IsNullOrEmpty(data) || data == PushSeen) return null; PushSeen = data; PushMiss = 0; return data.Split('|')[0]; }
        /// <summary>Mamayla büyüyebilecek ilk dost, yoksa -1.</summary>
        public int Hungry { get { for (int i = 0; i < PetCount; i++) if (HasPet(i) && PetStage(i) < 3) return i; return -1; } }
        /// <summary>Sıradaki bölümde özel meyve kuralı: 0 maymun, 1 buz, 2 gece, yoksa -1.</summary>
        public int NextKind { get { if (!(NextDay is int d) || ScenesOf(d) is not Scene[] s) return -1; foreach (var x in s) if (x.Var == Variant.Monkey) return 0; else if (x.Var == Variant.Ice) return 1; else if (x.Var == Variant.Night) return 2; return -1; } }
        /// <summary>O gün ilk ikiye girmek için gereken puan; 0: zaten ilk ikide.</summary>
        public int PointsToTop(string day) { var t = Table(day); return Math.Max(0, t.Skip(1).OrderByDescending(x => x).ElementAt(1) - t[0]); }

        /// <summary>Bir haftadan uzun aradan dönene hediye: jeton, birer güç, iki haftadan sonra mama. Alınınca biter.</summary>
        public (int coins, int tools, int treats) ClaimGift() { if (GiftDays < Reminders.GiftAfter) return (0, 0, 0); int d = GiftDays; GiftDays = 0; int c = Config.Round(Math.Max(100, LastEarn) * (d >= 30 ? 2 : d >= 14 ? 1.5 : 1)), m = Hungry < 0 ? 0 : d >= 30 ? 2 : d >= 14 ? 1 : 0; Coins += c; Treats += m; for (int i = 0; i < 2; i++) Tools[i]++; return (c, 1, m); }

        private void SavePush(Dictionary<string, object> j) { j["hrs"] = Hours.Select(x => (object)x).ToList(); j["pMi"] = PushMiss; j["pSe"] = PushSeen; j["pLa"] = PushLast; j["pPl"] = PushPlan.Select(x => (object)x).ToList(); j["gfD"] = GiftDays; }
        private void LoadPush(Dictionary<string, object> j)
        {
            int N(string k) => j.TryGetValue(k, out var v) && v != null ? Math.Max(0, Convert.ToInt32(v)) : 0; if (j.TryGetValue("hrs", out var h) && h is List<object> l) for (int i = 0; i < 24 && i < l.Count; i++) Hours[i] = Math.Max(0, Convert.ToInt32(l[i])); PushMiss = N("pMi"); GiftDays = N("gfD"); PushSeen = j.TryGetValue("pSe", out var s) ? s as string ?? "" : ""; PushLast = j.TryGetValue("pLa", out var la) ? la as string ?? "" : ""; if (j.TryGetValue("pPl", out var q) && q is List<object> z) PushPlan = z.OfType<string>().ToList();
        }
    }
}
