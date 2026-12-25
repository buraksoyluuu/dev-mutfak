using System;
using System.Collections.Generic;
using System.Linq;

namespace DevMutfak.Core
{
    /// <summary>Kupa kademeleri. Düşme yoktur: çıkılan kademe kalır.</summary>
    public enum Cup { Bronze, Silver, Gold, Diamond, Giant }
    /// <summary>Biten haftanın özeti.</summary>
    public sealed class WeekReport { public int Rank, Points, Tier, Coins; public bool Promoted, Won; }
    public enum CupState { Locked, Open, Tomorrow, Won }

    /// <summary>Haftalık lig, kupa finali ve dost büyütme. Rakipler oyunun kendi karakterleridir; puanları takvimle ilerler, en yakın ikisi oyuncuyu ensesinden izler.</summary>
    public sealed partial class Progress
    {
        public const int CupRounds = 3, WinPoints = 3; public const int CupFrom = 5;
        public int Tier, CupRound, CupFails; public bool CupIn, CupDone, LeagueSeen; public string WeekStart = "", WeekEnd = "", CupDay = "", CupAdDay = ""; public int[] Cups = new int[5]; public int CupsShown, RankSeen;
        private static DateTime Day(string d) => DateTime.ParseExact(d, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); private static string Key(DateTime d) => d.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Bir rakibin haftalık puan hedefi: terfi çizgisi (ikinci sıra) kademeyle yükselir.</summary>
        private static readonly double[] Line = { 21, 33, 45, 57, 72 }, Share = { 1.22, 1, .78, .56, .36 };
        public static double LineOf(int tier, AgeBand a) => Line[tier] * (a == AgeBand.Under13 ? .72 : 1);
        public int WeekLen => WeekEnd == "" ? 7 : DayGap(WeekStart, WeekEnd); public int WeekLeft(string today) => WeekEnd == "" ? 7 : Math.Max(0, DayGap(today, WeekEnd));
        /// <summary>Hafta ilk girilen gün başlar ve 7 gün sürer. Geç başlayan bir şey kaybetmez.</summary>
        private void OpenWeek(string today) { var d = Day(today); WeekStart = today; WeekEnd = Key(d.AddDays(7)); RankSeen = 0; League = new int[Config.LeagueSize]; CupIn = CupDone = false; CupRound = CupFails = 0; CupDay = CupAdDay = ""; }
        /// <summary>Hafta bittiyse kapatır ve yenisini açar. Hiç oynanmamış haftanın raporu yoktur. Saat geri alınırsa hafta değişmez.</summary>
        public WeekReport RollWeek(string today)
        {
            if (WeekEnd == "") { OpenWeek(today); return null; } if (DayGap(today, WeekEnd) > 0) { if (DayGap(today, WeekEnd) > 14) OpenWeek(today); return null; }
            WeekReport r = null; if (League[0] > 0) { r = new WeekReport { Rank = RankAt(WeekLen - 1), Points = League[0], Tier = Tier, Won = CupDone }; r.Promoted = Tier < 4 && (r.Rank <= 2 || CupDone); r.Coins = Config.Round(Math.Max(60, LastEarn) * (r.Rank == 1 ? 2.5 : r.Rank == 2 ? 2 : r.Rank == 3 ? 1.5 : 1)); Coins += r.Coins; if (r.Promoted) { Tier++; Treats++; } }
            OpenWeek(today); return r;
        }
        private int[] At(int day)
        {
            var o = (int[])League.Clone(); var r = new Rng((ulong)(DayGap("20260101", WeekStart == "" ? "20260101" : WeekStart) * 7 + Tier + 3)); var s = Share.ToArray(); for (int i = s.Length - 1; i > 0; i--) { int j = r.Index(i + 1); (s[i], s[j]) = (s[j], s[i]); }
            for (int i = 1; i < o.Length; i++) { double t = 0, all = 0; int n = Math.Max(1, WeekLen); for (int d = 0; d < n; d++) { double w = r.Range(.6, 1.4); all += w; if (d <= day) t += w; } o[i] += (int)Math.Floor(LineOf(Tier, Band) * n / 7.0 * s[i - 1] * t / all); } return o;
        }
        /// <summary>Bugünkü puan durumu: 0 biz, 1–4 rakipler, 5 ahtapot.</summary>
        public int[] Table(string today) => At(Math.Max(0, WeekLen - WeekLeft(today)));
        public static int RankIn(int[] t) { int k = 1; for (int i = 1; i < t.Length; i++) if (t[i] > t[0]) k++; return k; } private int RankAt(int day) => RankIn(At(day));
        public int Rank(string today) => League[0] == 0 ? Config.LeagueSize : RankIn(Table(today));
        /// <summary>Galibiyetten sonra en iyi iki rakip geride kalmaz: ilki 1–3 puan yakınında (her üçüncü galibiyette önde), ikincisi 4–7 puan geride.</summary>
        private void Chase() { if (LastDay == "" || WeekEnd == "") return; var t = Table(LastDay); var o = Enumerable.Range(1, t.Length - 1).OrderByDescending(i => t[i]).ToArray(); int me = t[0], n = me / WinPoints; if (n < 2) return; int near = me + (n % 3 == 0 ? 1 : -1 - n % 3), far = me - 4 - n % 4; if (t[o[0]] < near) League[o[0]] += near - t[o[0]]; if (t[o[1]] < far) League[o[1]] += far - t[o[1]]; }
        /// <summary>En yakın rakip ve puan farkı (artı: önümüzde).</summary>
        public (int who, int gap) Nearest(string today) { var t = Table(today); int b = 1; for (int i = 2; i < t.Length; i++) if (Math.Abs(t[i] - t[0]) < Math.Abs(t[b] - t[0])) b = i; return (b, t[b] - t[0]); }
        /// <summary>Son bakıştan beri geçildiysek bizi geçen rakip, yoksa -1.</summary>
        public int Overtaken(string today) { int r = Rank(today), was = RankSeen; RankSeen = r; if (was == 0 || r <= was) return -1; var t = Table(today); int b = -1; for (int i = 1; i < t.Length; i++) if (t[i] > t[0] && (b < 0 || t[i] < t[b])) b = i; return b; }
        public int BestCup { get { for (int i = 4; i >= 0; i--) if (Cups[i] > 0) return i; return -1; } }
        /// <summary>Parti şapkası ilk kupayla herkese bedava; öbür kostümler mağazadan.</summary>
        public int WearMax => Has(Item.PetWear) ? WearKinds : BestCup >= 0 ? 2 : 1;
        /// <summary>İlk ikiye girmek için kaç galibiyet daha gerekiyor.</summary>
        public int WinsToTop(string today) { var t = Table(today); var o = t.Skip(1).OrderByDescending(x => x).ToArray(); int need = Math.Max(1, o[1]) - t[0]; return need <= 0 ? 0 : (need + WinPoints - 1) / WinPoints; }

        // ---- kupa finali: ilk ikiye giren üç rakiple üst üste oynar; kaybeden aynı turdan yarın yine dener ----
        public CupState CupNow(string today) { if (CupDone) return CupState.Won; if (!CupIn && TopDay >= CupFrom && League[0] > 0 && RankIn(Table(today)) <= 2) CupIn = true; return !CupIn ? CupState.Locked : CupDay == today ? CupState.Tomorrow : CupState.Open; }
        public bool CupAgain(string today) => CupNow(today) == CupState.Tomorrow && CupAdDay != today && (Owns("noads") || CanAd(today));
        public void CupRetry(string today) { CupAdDay = today; CupDay = ""; }
        /// <summary>Kupanın rakipleri: iki tur dönüşümlü, final hep Bıyık Usta ile.</summary>
        public Foe CupFoe(int round) => round == 2 ? Foe.Chef : (Foe)(1 + (Tier + round) % 3);
        public int CupLevel => NextDay is int n && Config.Locate(n).floor == Floor ? n : Config.FirstDay(Floor) + (NextDay == null ? Config.Floors[Floor].Days : Math.Min(Front(Floor), Config.Floors[Floor].Days));
        public int CupPrize => Config.Round(Math.Max(80, LastEarn) * (3 + .5 * Tier));
        /// <summary>Kupa maçı bitti. true: kupa kazanıldı.</summary>
        public bool FinishCup(DayResult r, string today)
        {
            if (!r.Won) { CupDay = today; CupFails++; return false; } if (++CupRound < CupRounds) return false; CupDone = true; CupFails = 0; Cups[Tier]++; Coins += CupPrize; Treats += 2; return true;
        }

        // ---- dost büyütme: mama ile üç aşama ----
        public int Treats; public int[] Fed = new int[PetCount], Wears = new int[PetCount]; public static readonly int[] StageAt = { 0, 2, 5 }; public const int WearKinds = 4;
        public int PetStage(int i) => !HasPet(i) ? 0 : Fed[i] >= StageAt[2] ? 3 : Fed[i] >= StageAt[1] ? 2 : 1;
        public int FeedLeft(int i) => PetStage(i) == 3 ? 0 : StageAt[PetStage(i)] - Fed[i];
        public bool AllGrown { get { for (int i = 0; i < PetCount; i++) if (PetStage(i) < 3) return false; return true; } }
        /// <summary>Bir mama verir; büyüdüyse true.</summary>
        public bool Feed(int i) { if (Treats <= 0 || !HasPet(i) || PetStage(i) == 3) return false; int s = PetStage(i); Treats--; Fed[i]++; return PetStage(i) > s; }
        /// <summary>Sekiz dost da çıktıysa günün ilk galibiyeti yumurta yerine mama getirir.</summary>
        public bool TryTreat(DayResult r, string today) { if (!r.Won || PetTotal < PetCount || LastEggDay == today || AllGrown) return false; LastEggDay = today; Treats++; return true; }

        private void SaveLeague(Dictionary<string, object> j) { List<object> A(int[] a) => a.Select(x => (object)x).ToList(); j["lgT"] = Tier; j["lgS"] = WeekStart; j["lgE"] = WeekEnd; j["cuR"] = CupRound; j["cuF"] = CupFails; j["cuI"] = CupIn ? 1 : 0; j["cuW"] = CupDone ? 1 : 0; j["cuD"] = CupDay; j["cuA"] = CupAdDay; j["cups"] = A(Cups); j["cuS"] = CupsShown; j["lgV"] = LeagueSeen ? 1 : 0; j["trt"] = Treats; j["fed"] = A(Fed); j["wear"] = A(Wears); j["knf"] = KnifeSkin; j["lgR"] = RankSeen; }
        private void LoadLeague(Dictionary<string, object> j)
        {
            int N(string k, int d = 0) => j.TryGetValue(k, out var v) && v != null ? Convert.ToInt32(v) : d; string S(string k) => j.TryGetValue(k, out var v) ? v as string ?? "" : ""; void A(string k, int[] o, int max) { if (j.TryGetValue(k, out var v) && v is List<object> l) for (int i = 0; i < o.Length && i < l.Count; i++) o[i] = Math.Max(0, Math.Min(max, Convert.ToInt32(l[i]))); }
            Tier = Math.Max(0, Math.Min(4, N("lgT"))); WeekStart = S("lgS"); WeekEnd = S("lgE"); if (WeekStart.Length != 8 || WeekEnd.Length != 8 || DayGap(WeekStart, WeekEnd) <= 0) WeekStart = WeekEnd = ""; CupRound = Math.Max(0, Math.Min(2, N("cuR"))); CupFails = N("cuF"); CupIn = N("cuI") > 0; CupDone = N("cuW") > 0; CupDay = S("cuD"); CupAdDay = S("cuA"); A("cups", Cups, 9999); CupsShown = N("cuS"); LeagueSeen = N("lgV") > 0; Treats = Math.Max(0, N("trt")); RankSeen = N("lgR"); A("fed", Fed, StageAt[2]); A("wear", Wears, WearKinds - 1); KnifeSkin = N("knf", Owns("skin") ? 1 : 0);
        }
        /// <summary>Takılı bıçak görünüşü: 0 kademe rengi, 1 ejder, 2 kupa.</summary>
        public int KnifeSkin; public void NextKnife() { do KnifeSkin = (KnifeSkin + 1) % 3; while (KnifeSkin == 1 && !Owns("skin") || KnifeSkin == 2 && !Owns("cupknife")); }
    }
}
