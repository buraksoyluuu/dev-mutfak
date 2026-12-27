using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DevMutfak.Core
{
    public enum LockState { Open, NeedStars, Max }

    /// <summary>Kalıcı ilerleme ve kuralları. Jeton harcanır, yıldız kilit açar; her katın mutfağı ve kasası ayrıdır.</summary>
    public sealed partial class Progress
    {
        public int Coins, Floor, Lose, FailDay, FailCount, Streak, Giants, Secrets, Album, LastEarn, ExtraShown, ExtraTaken;
        public AgeBand? Age;                     // yalnız yaş grubu saklanır, doğum yılı saklanmaz
        public double Feast; public long SeenUnix, Seq;
        public string AdDay = ""; public int AdCount;
        public int[][] Stars = Config.Floors.Select(f => new int[f.Days]).ToArray();
        public int[][] Levels = Config.Floors.Select(_ => new int[3]).ToArray();
        public int[] Tills = new int[Config.Floors.Length];
        public int[] Tools = { 2, 2 };
        public Station? Tag;                     // akşam önerilen istasyon
        public HashSet<string> Taught = new HashSet<string>();

        public AgeBand Band => Age ?? AgeBand.Under13;
        /// <summary>Tarafsız yaş sorusu: doğum günü bilinmediği için küçük yaş varsayılır.</summary>
        public void SetAge(int a) => Age = a < 13 ? AgeBand.Under13 : a < 18 ? AgeBand.Teen : AgeBand.Adult;
        public void SetBirthYear(int birthYear, int currentYear)
        {
            int a = currentYear - birthYear - 1;
            Age = a < 13 ? AgeBand.Under13 : a < 18 ? AgeBand.Teen : AgeBand.Adult;
        }

        /// <summary>Bu adada alınan seviye: fiyat ve kilit buna bakar.</summary>
        public int Local(Station s) => Levels[Floor][(int)s];
        /// <summary>Bıçak ve kazan oyuncuyla gelir: önceki adaların emeği üstüne eklenir. Servis tezgâhı adada kalır.</summary>
        public int Carry(Station s) { int n = 0; if (s != Station.Serve) for (int f = 0; f < Floor; f++) n += Levels[f][(int)s]; return n; }
        public int Level(Station s) => Local(s) + Carry(s);
        /// <summary>Sahneli günlerin başladığı mutlak gün (0: henüz belirlenmedi). Eski kayıtta sıradaki gün.</summary>
        // ---- yumurta: günün ilk galibiyetinde gelir, ertesi gün çatlar; geç gelen bir şey kaybetmez ----
        public const int PetCount = 8; public int Egg = -1, Pets, ItemsShown, StoryShown; public string EggDay = "", LastEggDay = "";
        public bool HasPet(int i) => (Pets & 1 << i) != 0; public int PetTotal { get { int n = 0; for (int i = 0; i < PetCount; i++) if (HasPet(i)) n++; return n; } }
        private static readonly int[] EggOrder = { 0, 3, 1, 5, 2, 4, 6, 7 };
        /// <summary>Bugünün yumurtası: kazanınca, günde en çok bir kez, önceki çatlamışsa.</summary>
        public bool TryEgg(DayResult r, string today) { if (!r.Won || Egg >= 0 || LastEggDay == today || PetTotal >= PetCount) return false; foreach (int i in EggOrder) if (!HasPet(i)) { Egg = i; break; } EggDay = LastEggDay = today; EggWins = 0; return true; }
        /// <summary>Aynı gün kazandıkça yumurta büyür: göz, sonra çatlaklar.</summary>
        public int EggWins; public bool WarmEgg(DayResult r, string today) { if (!r.Won || Egg < 0 || EggReady(today) || EggWins >= 3) return false; EggWins++; return true; }
        // ---- günün oyunu: ikinci takvim gününden başlar, her gün bir kez; kaçıran bir şey kaybetmez ----
        public string DailyDay = ""; public int DailyN;
        public bool DailyReady(string today) => DailyDay != "" && DailyDay != today;
        public int DailyKind = 2; public int DailyGame => DailyKind + 5 * (DailyKind == (int)Special.FewCuts ? 2 + DailyN % 3 : Math.Min(2, DailyN / 4));
        /// <summary>Yarının oyunu: oynanmış ve sıradaki özel bölümlerden en uzak olanı.</summary>
        public void PlanDaily() { int k = (Specials + (Specials == 0 ? 4 : 3)) % 5; if (DailyN > 0 && k == DailyLast) k = Specials == 0 ? 3 : (Specials + 2) % 5; DailyKind = k; }
        /// <summary>0 jeton, 1 çılgın bıçak, 2 dev zili, 3 devin eşyası (raf dolunca jeton).</summary>
        public int DailyLast = -1; public int DailyPrize { get { int z = new[] { 3, 1, 3, 2 }[DailyN % 4]; return z == 3 && Album >= Config.AlbumSize ? 0 : z; } } public int DailyCoins => Config.Round(Math.Max(60, LastEarn) * .8);
        /// <summary>Ödül her durumda gelir, madalya yalnız jetonu artırır.</summary>
        public int FinishDaily(SpecialSim s, string today) { int c = FinishSpecial(s, true, out _), z = DailyPrize; if (z == 0) { int k = DailyCoins; Coins += k; c += k; } else if (z == 3) Album++; else Tools[z - 1] += 2; DailyDay = today; DailyLast = DailyKind; DailyN++; return c; }
        public bool EggReady(string today) => Egg >= 0 && EggDay != today;
        public int Hatch() { int e = Egg; if (e < 0) return -1; Pets |= 1 << e; Egg = -1; return e; }
        /// <summary>Yoldaki en yakın büyük ödül: yeni bıçak (kaç galibiyet sonra) ya da ada sonu düellosu.</summary>
        public (Blade? blade, int days) NextPrize { get { int boss = Config.Floors[TopFloor].Days - Front(TopFloor); for (int i = 1; i < BladeAt.Length; i++) if (Specials < BladeAt[i]) { int n = Math.Max(0, SpecialSim.AfterDay(BladeAt[i] - 1) - DaysWon); if (n <= boss || boss < 0) return ((Blade)i, n); break; } return (null, Math.Max(0, boss)); } }
        public int DaysWonOn(int f) => Stars[f].Count(x => x > 0); public int AllWon => DaysWon;
        public int SceneFrom; public Scene[] ScenesOf(int abs) => Scenes.For(abs, SceneFrom);
        public int StarSum(int f) => Stars[f].Sum();
        /// <summary>Kattaki ilk kazanılmamış gün (hepsi kazanıldıysa son gün).</summary>
        public int Front(int f) { int i = Array.IndexOf(Stars[f], 0); return i < 0 ? Config.Floors[f].Days : i + 1; }
        public bool BossWon(int f) => Stars[f][Config.Floors[f].Days - 1] > 0;
        /// <summary>Dev gününü kazanan bir sonraki yere geçer. Yıldız kapısı yok: yıldız sahili kurar, oyuncuyu durdurmaz.</summary>
        public bool FloorOpen(int f) => f == 0 || BossWon(f - 1);
        public bool CanPlay(int f, int day) => FloorOpen(f) && day >= 1 && day <= Front(f);
        public int TopFloor { get { int f = 0; while (f + 1 < Config.Floors.Length && FloorOpen(f + 1)) f++; return f; } }
        public int TopDay => Config.FirstDay(TopFloor) + Front(TopFloor);
        /// <summary>Sıradaki yeni gün (mutlak); içerik bittiyse null.</summary>
        public int? NextDay { get { int f = TopFloor, d = Front(f); return !BossWon(f) && CanPlay(f, d) ? Config.FirstDay(f) + d : (int?)null; } }

        // ---- kurulan sahil ----
        public int Built(int f) { int n = 0; while (n < Config.Builds && StarSum(f) >= Config.BuildStars(f, n)) n++; return n; }
        public int NextBuildIn(int f) { int n = Built(f); return n >= Config.Builds ? 0 : Config.BuildStars(f, n) - StarSum(f); }
        public int FriendCount(int f) { int w = Stars[f].Count(x => x > 0), n = 0; while (n < Config.Friends && w >= Config.FriendDay(f, n)) n++; return n; }
        public int[] ShownBuilds = new int[Config.Floors.Length], ShownFriends = new int[Config.Floors.Length]; public bool RivalFlag; public int[] AdShown = new int[Config.AdKinds], AdSeen = new int[Config.AdKinds], OfferShown = new int[Config.ItemKinds], Bought = new int[Config.ItemKinds]; public int Piggy, LastOffer = -1, OfferDay, AdPlayDay = -9, Dress; public bool NewBlade; public static bool Forever(Item i) => i <= Item.Costume || i >= Item.PetWear; public int SinceBetween;
        public bool Owns(string k) => Taught.Contains("own-" + k);
        /// <summary>Ödüllü teklif gösterilebilir mi: bağlantı değil, günlük tavan.</summary>
        public bool CanAd(string today) => AdsLeft(today) > 0;
        public void SawAd(AdPlace a, string today) { CountAd(today); AdSeen[(int)a]++; AdPlayDay = TopDay; SinceBetween = 0; }
        /// <summary>Arka arkaya reklam çıkmasın: son reklamın üstünden en az bir gün oynanmış olmalı.</summary>
        public bool AdRested => TopDay - AdPlayDay >= 2;
        /// <summary>Geçiş reklamı: reklamsız alana, kayıptan sonra ya da o akşam ödüllü izleyene asla. 13 altında yarı sıklıkta ve yalnız çocuk güvenli.</summary>
        public bool BetweenDue(DayResult r, bool sawTonight) { if (!r.Won || r.Day < Config.BetweenFrom || Owns("noads")) return false; if (++SinceBetween < (Band == AgeBand.Under13 ? Config.BetweenKid : Config.BetweenEvery) || sawTonight) return false; SinceBetween = 0; return true; }
        public static string Key(Item i) => new[] { "starter", "noads", "skin", "costume", "bag", "piggy", "bagbig", "deal", "card", "petwear", "cupknife" }[(int)i]; public static Item? ItemOf(string key) { for (int i = 0; i < Config.ItemKinds; i++) if (Key((Item)i) == key) return (Item)i; return null; } public bool Has(Item i) => Forever(i) && Owns(Key(i));
        public int PiggyNeed => Config.PiggyCap(Floor) * 3 / 4; public bool PiggyFull => Piggy >= PiggyNeed;
        /// <summary>İhtiyaç anı: akşam başına en çok bir teklif, aynı ürün üst üste iki akşam çıkmaz. between: az önce geçiş reklamı izlendi.</summary>
        public Item? OfferFor(DayResult r, string today = "")
        {
            if (r.Day < 3 || !r.Won) return null; /* kaybedilen akşam satış yok: "param için kaybettirildim" duygusu */ bool kid = Band == AgeBand.Under13; Item? o = null; int ads = 0; for (int i = 0; i < AdSeen.Length; i++) ads += AdSeen[i];
            if (r.Day - OfferDay < Config.OfferGap && OfferDay <= r.Day && OfferDay > 0) return null; void Try(bool when, Item i) { if (o == null && when && !Has(i) && LastOffer != (int)i && OfferShown[(int)i] < Config.OfferMax && !(kid && !Forever(i))) o = i; }
            bool foe = r.Won && Config.FoeOf(r.Day) != Foe.Chef; Try(Tools[0] + Tools[1] == 0 && r.Day >= 5, Item.Bag); Try(Tools[0] + Tools[1] == 0 && r.Day >= 8 && DealReady(today), Item.Deal); Try(DailyN >= 2 && r.Day >= 8 && CardLeft == 0, Item.Card); Try(Tools[0] + Tools[1] == 0 && r.Day >= 5, Item.Starter); Try(foe && r.Day >= 4, Item.Costume); Try(ads >= Config.OfferAds * (1 + OfferShown[(int)Item.NoAds]), Item.NoAds); Try(r.Day > 5 && (NewBlade || r.Record), Item.Skin); Try(PetTotal >= 3 && r.Day >= 7, Item.PetWear); Try(Cups.Sum() > 0, Item.CupKnife); Try(PiggyFull, Item.Piggy); Try(r.Won && r.Day >= 8, Item.Starter);
            if (r.Day > 5) NewBlade = false; LastOffer = o == null ? -1 : (int)o.Value; if (o != null) { OfferShown[(int)o.Value]++; OfferDay = r.Day; } return o;
        }
        /// <summary>Satın alma onaylanınca verilecekler.</summary>
        public void Grant(Item i) { Bought[(int)i]++; if (Forever(i)) Taught.Add("own-" + Key(i)); if (i == Item.Skin) KnifeSkin = 1; if (i == Item.CupKnife) KnifeSkin = 2; if (i == Item.Starter) for (int k = 0; k < 2; k++) Tools[k]++; if (i == Item.Bag) for (int k = 0; k < 2; k++) Tools[k] += Config.BagTools; if (i == Item.Piggy) { Coins += Piggy; Piggy = 0; } if (i == Item.BagBig) for (int k = 0; k < 2; k++) Tools[k] += Config.BigTools; if (i == Item.Deal) { for (int k = 0; k < 2; k++) Tools[k] += Config.DealTools; Coins += DealCoins; } if (i == Item.Card) CardLeft += Config.CardDays; }
        // ---- günlük fırsat ve 7 günlük kart (13+): içeriği satın almadan önce açıkça yazar, rastgelelik yok ----
        public string DealDay = "", CardDay = ""; public int CardLeft; public bool DealReady(string today) => DealDay != today; public int DealCoins => Config.Round(Math.Max(120, LastEarn * 1.5)); public int CardCoins => Config.Round(Math.Max(60, LastEarn * .6));
        /// <summary>Kartın günlük payı. Girilmeyen gün yanmaz: 7 pay, 7 ayrı günde alınır.</summary>
        public int ClaimCard(string today) { if (CardLeft <= 0 || CardDay == today) return -1; CardDay = today; CardLeft--; int c = CardCoins; Coins += c; for (int k = 0; k < 2; k++) Tools[k]++; return c; }
        /// <summary>Tükenen ürün: aynı mağaza işlemi ikinci kez gelirse verilmez.</summary>
        public List<string> Tx = new List<string>(); public bool FirstTime(string tx) { if (string.IsNullOrEmpty(tx)) return true; if (Tx.Contains(tx)) return false; Tx.Add(tx); if (Tx.Count > 60) Tx.RemoveAt(0); return true; }
        // ---- hatırlatma izni: 0 sorulmadı, 1 açık, 2 kapalı. Oyun içinde en çok 3 kez, 3 gün arayla sorulur ----
        public int PushOn, PushAsked; public string PushDay = "", FirstDay = "", LastDay = "", RateDay = "", DailyAdDay = ""; public int DaysPlayed;
        public bool AskPush(string today) { if (PushOn != 0 || PushAsked >= 3 || PushDay != "" && DayGap(PushDay, today) < 3) return false; PushDay = today; PushAsked++; return true; }
        public static int DayGap(string a, string b) => DateTime.TryParseExact(a, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var x) && DateTime.TryParseExact(b, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var y) ? (int)(y - x).TotalDays : 0;
        /// <summary>Yeni takvim günü başladıysa kaçıncı gün olduğunu döndürür (ilk gün 0), yoksa -1.</summary>
        public int NewDay(string today) { if (LastDay == today) return -1; if (FirstDay == "") FirstDay = today; if (LastDay != "" && DayGap(LastDay, today) >= Reminders.GiftAfter) GiftDays = DayGap(LastDay, today); LastDay = today; DaysPlayed++; return DayGap(FirstDay, today); }
        /// <summary>Mağaza puanı: 13+, ikinci günden sonra, 3 yıldızlı bir galibiyette, en çok 90 günde bir.</summary>
        public bool AskRate(DayResult r, string today) { if (Band == AgeBand.Under13 || !r.Won || r.Stars < 2 || r.Day < 5 || DaysPlayed < 2 || RateDay != "" && DayGap(RateDay, today) < 90) return false; RateDay = today; return true; }
        /// <summary>Günün oyunu bir kez daha: günde bir, ödüllü reklamla.</summary>
        public bool DailyAgain(string today) => DailyAdDay != today && (Owns("noads") || CanAd(today));
        /// <summary>Yetmeyen jeton: önerilen yükseltmeye az kaldıysa kaç jeton eksik (yoksa 0).</summary>
        public int CoinGap() { if (!(Recommended is Station st) || Lock(st) != LockState.Open) return 0; int m = Cost(st) - Coins; return m > 0 && m <= Cost(st) * Config.CoinGapMax ? m : 0; }
        // ---- özel günler ve bıçaklar ----
        public int Specials; public int[] SpecialBest = new int[5]; public Blade Blade; public string SpecialAdDay = "";
        private int DaysWon { get { int n = 0; foreach (var f in Stars) foreach (int x in f) if (x > 0) n++; return n; } }
        /// <summary>Sırada özel gün var mı: her iki galibiyette bir.</summary>
        public bool SpecialDue => DaysWon >= SpecialSim.AfterDay(Specials) && NextDay != null;
        public static readonly int[] BladeAt = { 0, 1, 3, 5 }; public bool HasBlade(Blade b) => Specials >= BladeAt[(int)b];
        /// <summary>Özel gün bitti: madalya, jeton; ilk kez bittiyse sıra ilerler ve yeni bıçak açılabilir. Tekrar oynamak yarım öder.</summary>
        public int FinishSpecial(SpecialSim s, bool replay, out Blade? unlocked)
        {
            unlocked = null; if (NextDay is int nx) SetFloor(Config.Locate(nx).floor); /* ödül, oynanacak adanın kasasına girer */ int k = (int)s.Kind; SpecialBest[k] = Math.Max(SpecialBest[k], s.Medal); double e = Math.Max(40, LastEarn); int c = Config.Round((e * (.15 + .15 * s.Medal) + Math.Min(e * .2, s.Bonus * 2)) * (replay ? .5 : 1)); Coins += c; League[0] += Math.Max(1, s.Medal);
            if (!replay) { Specials++; for (int i = 1; i < BladeAt.Length; i++) if (BladeAt[i] == Specials) { unlocked = (Blade)i; Blade = (Blade)i; } } return c;
        }
        /// <summary>Son oynanan özel gün bugün bir kez daha, ödüllü reklamla.</summary>
        public bool SpecialAgain(string today) => Specials > 0 && SpecialAdDay != today && (Owns("noads") || CanAd(today));
        public double Skill = 1; public int[] League = new int[Config.LeagueSize]; public int Best; public string Styles = ""; // yapıların seçilen rengi: her kat ve parça için bir karakter
        public int Style(int f, int i) { int k = f * Config.Builds + i; return k < Styles.Length ? Styles[k] - '0' : 0; }
        public void SetStyle(int f, int i, int v) { int k = f * Config.Builds + i; Styles = Styles.PadRight(k + 1, '0'); Styles = Styles.Substring(0, k) + v + Styles.Substring(k + 1); }

        public void SetFloor(int f) { if (f == Floor) return; Tills[Floor] = Coins; Floor = f; Coins = Tills[f]; }

        public LockState Lock(Station s)
        {
            int l = Local(s); if (l >= Config.Floors[Floor].MaxLevel) return LockState.Max;
            return StarSum(Floor) < Config.StarsForLevel(l, Floor) ? LockState.NeedStars : LockState.Open;
        }
        public int Cost(Station s) => Config.Cost(Local(s), Floor);
        /// <summary>Fiyata %3 (en az 3 jeton) kala satıcı üstünü tamamlar.</summary>
        public bool CanAfford(Station s) { int c = Cost(s); return Coins >= c - Math.Max(3, Config.Round(c * .03)); }
        public bool Buy(Station s)
        {
            if (Lock(s) != LockState.Open || !CanAfford(s)) return false;
            Coins = Math.Max(0, Coins - Cost(s)); Levels[Floor][(int)s]++; if (Tag == s) Tag = null; return true;
        }
        /// <summary>Akşam parlayan tek kart: darboğaz, yoksa en düşük seviye.</summary>
        public Station? Recommended
        {
            get
            {
                var open = new[] { Station.Knife, Station.Cook, Station.Serve }.Where(s => Lock(s) == LockState.Open).ToList();
                if (open.Count == 0) return null;
                return Tag != null && open.Contains(Tag.Value) ? Tag : open.OrderBy(Local).First();
            }
        }

        public int AdsLeft(string today) { if (AdDay != today) { AdDay = today; AdCount = 0; } return Config.AdCap[(int)Band] - AdCount; }
        public void CountAd(string today) { AdsLeft(today); AdCount++; }
        public int MissingCoinGift => Math.Max(Config.GiftMin, Config.Round(LastEarn * Config.GiftShare));
        public int OfflineEarn(long now) => Config.Round(LastEarn * Config.OfflinePerHour * Math.Min(Config.OfflineMaxHours, Math.Max(0, now - SeenUnix) / 3600.0));

        /// <summary>Aynı günde üst üste kayıp: devin yardımı buna göre artar.</summary>
        public int FailsOn(int abs) => Math.Max(Lose, FailDay == abs ? FailCount : 0);

        /// <summary>Günün sonucunu işler: yıldız, seri, hediyeler, öneri.</summary>
        public void Finish(DayResult r)
        {
            var (d, f) = Config.Locate(r.Day); int old = Stars[f][d - 1];
            r.FirstWin = r.Won && old == 0; if (r.Stars > old) Stars[f][d - 1] = r.Stars;
            Coins += r.CrateCoins + r.AlbumCoins; Piggy = Math.Min(Config.PiggyCap(Floor), Piggy + (int)(r.Total * Config.PiggyShare)); LastEarn = r.Total; RivalFlag = !r.Won; { var foe = (int)Config.FoeOf(r.Day) + 1; if (r.Won) { League[0] += WinPoints; Chase(); } else League[foe] = Math.Min(6, League[foe] + 2); /* yenildiğin rakip o hafta biraz öne geçer */ }
            Skill = Math.Max(.45, Math.Min(2.6, Skill * (r.Won ? Math.Min(1.7, Math.Pow(Math.Max(1, r.Score) / (double)Math.Max(1, r.Rival), r.Day < 3 ? .42 : .75)) : .72))); r.Record = r.Won && Best > 0 && r.Score > Best; Best = Math.Max(Best, r.Score); Tag = r.Missed > 1 ? r.Bottleneck : null; if (r.Rule != null) Taught.Add(r.Rule);
            if (old == 0) Streak = r.Won ? Streak + 1 : 0;
            if (r.Won)
            {
                Lose = 0; if (FailDay == r.Day) FailCount = 0;
                r.ToolGift = old == 0 && Config.Kind(r.Day) == DayKind.Hard;
                if (r.ToolGift) for (int i = 0; i < Tools.Length; i++) Tools[i] = Math.Max(Tools[i], Math.Min(Config.ToolMax, Tools[i] + 1));
            }
            else { Lose++; if (FailDay == r.Day) FailCount++; else { FailDay = r.Day; FailCount = 1; } }
        }

        // ---- kayıt ----
        public Dictionary<string, object> ToJson() { var o = Fields(); SaveLeague(o); SavePush(o); return o; }
        private Dictionary<string, object> Fields() => new Dictionary<string, object>
        {
            ["v"] = 1, ["seq"] = Seq, ["coins"] = Coins, ["floor"] = Floor, ["lose"] = Lose, ["failDay"] = FailDay, ["failCount"] = FailCount,
            ["streak"] = Streak, ["giants"] = Giants, ["secrets"] = Secrets, ["album"] = Album, ["last"] = LastEarn, ["exS"] = ExtraShown, ["exT"] = ExtraTaken, ["age"] = Age == null ? -1 : (int)Age,
            ["feast"] = Feast, ["seen"] = SeenUnix, ["adDay"] = AdDay, ["adCount"] = AdCount, ["tag"] = Tag == null ? -1 : (int)Tag,
            ["stars"] = Stars.Select(a => (object)string.Concat(a)).ToList(), ["levels"] = Levels.Select(a => (object)a.Select(x => (object)x).ToList()).ToList(),
            ["tills"] = Tills.Select(x => (object)x).ToList(), ["shB"] = ShownBuilds.Select(x => (object)x).ToList(), ["shF"] = ShownFriends.Select(x => (object)x).ToList(), ["flag"] = RivalFlag ? 1 : 0, ["best"] = Best, ["spN"] = Specials, ["spB"] = SpecialBest.Select(x => (object)x).ToList(), ["blade"] = (int)Blade, ["spA"] = SpecialAdDay, ["scF"] = SceneFrom, ["egg"] = Egg, ["eggD"] = EggDay, ["eggL"] = LastEggDay, ["pets"] = Pets, ["eggW"] = EggWins, ["dayD"] = DailyDay, ["dayN"] = DailyN, ["dayK"] = DailyKind, ["dayL"] = DailyLast, ["itS"] = ItemsShown, ["stS"] = StoryShown, ["adS"] = AdShown.Select(x => (object)x).ToList(), ["adT"] = AdSeen.Select(x => (object)x).ToList(), ["adB"] = SinceBetween, ["ofS"] = OfferShown.Select(x => (object)x).ToList(), ["ofB"] = Bought.Select(x => (object)x).ToList(), ["pig"] = Piggy, ["ofL"] = LastOffer, ["ofD"] = OfferDay, ["adP"] = AdPlayDay, ["dress"] = Dress, ["dealD"] = DealDay, ["cardD"] = CardDay, ["cardN"] = CardLeft, ["tx"] = Tx.Select(x => (object)x).ToList(), ["pu"] = PushOn, ["puN"] = PushAsked, ["puD"] = PushDay, ["d1"] = FirstDay, ["dz"] = LastDay, ["dn"] = DaysPlayed, ["rate"] = RateDay, ["dayA"] = DailyAdDay, ["league"] = League.Select(x => (object)x).ToList(), ["skill"] = (int)(Skill * 1000), ["styles"] = Styles, ["tools"] = Tools.Select(x => (object)x).ToList(), ["taught"] = Taught.OrderBy(x => x).Select(x => (object)x).ToList(),
        };

        public static Progress FromJson(Dictionary<string, object> j)
        {
            var p = new Progress();
            double N(string k, double d = 0) => j.TryGetValue(k, out var v) && v != null ? Convert.ToDouble(v) : d;
            List<object> A(string k) => j.TryGetValue(k, out var v) && v is List<object> l ? l : new List<object>();
            p.Seq = (long)N("seq"); p.Coins = (int)N("coins"); p.Floor = Math.Max(0, Math.Min(Config.Floors.Length - 1, (int)N("floor"))); p.Lose = (int)N("lose");
            p.FailDay = (int)N("failDay"); p.FailCount = (int)N("failCount"); p.Streak = (int)N("streak"); p.Giants = (int)N("giants"); p.Secrets = (int)N("secrets");
            p.Album = (int)N("album"); p.LastEarn = (int)N("last"); p.ExtraShown = (int)N("exS"); p.ExtraTaken = (int)N("exT"); int a = (int)N("age", -1); p.Age = a < 0 ? (AgeBand?)null : (AgeBand)a;
            p.Feast = N("feast"); p.SeenUnix = (long)N("seen"); p.AdDay = j.TryGetValue("adDay", out var ad) ? ad as string ?? "" : ""; p.AdCount = (int)N("adCount");
            int t = (int)N("tag", -1); p.Tag = t < 0 ? (Station?)null : (Station)t;
            var st = A("stars"); for (int f = 0; f < p.Stars.Length && f < st.Count; f++) { var s = st[f] as string ?? ""; for (int i = 0; i < p.Stars[f].Length && i < s.Length; i++) p.Stars[f][i] = Math.Max(0, Math.Min(3, s[i] - '0')); }
            var lv = A("levels"); for (int f = 0; f < p.Levels.Length && f < lv.Count; f++) if (lv[f] is List<object> l) for (int i = 0; i < 3 && i < l.Count; i++) p.Levels[f][i] = Math.Max(0, Math.Min(Config.Floors[f].MaxLevel, Convert.ToInt32(l[i])));
            var tl = A("tills"); for (int i = 0; i < p.Tills.Length && i < tl.Count; i++) p.Tills[i] = Convert.ToInt32(tl[i]);
            var sb = A("shB"); for (int i = 0; i < p.ShownBuilds.Length && i < sb.Count; i++) p.ShownBuilds[i] = Convert.ToInt32(sb[i]); var sf = A("shF"); for (int i = 0; i < p.ShownFriends.Length && i < sf.Count; i++) p.ShownFriends[i] = Convert.ToInt32(sf[i]); p.RivalFlag = N("flag") > 0; p.Best = (int)N("best"); p.Specials = (int)N("spN"); p.SceneFrom = (int)N("scF"); p.Egg = (int)N("egg", -1); p.Pets = (int)N("pets"); p.EggWins = (int)N("eggW"); p.DailyN = (int)N("dayN"); p.DailyKind = Math.Max(0, Math.Min(4, (int)N("dayK", 2))); p.DailyLast = (int)N("dayL", -1); p.DailyDay = j.TryGetValue("dayD", out var dd) ? dd as string ?? "" : ""; p.ItemsShown = (int)N("itS"); p.StoryShown = (int)N("stS"); p.EggDay = j.TryGetValue("eggD", out var e1) ? e1 as string ?? "" : ""; p.LastEggDay = j.TryGetValue("eggL", out var e2) ? e2 as string ?? "" : ""; p.Blade = (Blade)(int)N("blade"); p.SpecialAdDay = j.TryGetValue("spA", out var spa) ? spa as string ?? "" : ""; var spb = A("spB"); for (int i = 0; i < 5 && i < spb.Count; i++) p.SpecialBest[i] = Convert.ToInt32(spb[i]); p.SinceBetween = (int)N("adB"); p.Piggy = (int)N("pig"); p.LastOffer = (int)N("ofL", -1); p.OfferDay = (int)N("ofD"); p.AdPlayDay = (int)N("adP", -9); p.Dress = (int)N("dress"); string Sx(string k) => j.TryGetValue(k, out var v) ? v as string ?? "" : ""; p.DealDay = Sx("dealD"); p.CardDay = Sx("cardD"); p.CardLeft = Math.Max(0, (int)N("cardN")); foreach (var x in A("tx")) if (x is string tx) p.Tx.Add(tx); p.PushOn = (int)N("pu"); p.PushAsked = (int)N("puN"); p.PushDay = Sx("puD"); p.FirstDay = Sx("d1"); p.LastDay = Sx("dz"); p.DaysPlayed = (int)N("dn"); p.RateDay = Sx("rate"); p.DailyAdDay = Sx("dayA"); var o1 = A("ofS"); var o2 = A("ofB"); for (int i = 0; i < Config.ItemKinds; i++) { if (i < o1.Count) p.OfferShown[i] = Convert.ToInt32(o1[i]); if (i < o2.Count) p.Bought[i] = Convert.ToInt32(o2[i]); } var a1 = A("adS"); var a2 = A("adT"); for (int i = 0; i < Config.AdKinds; i++) { if (i < a1.Count) p.AdShown[i] = Convert.ToInt32(a1[i]); if (i < a2.Count) p.AdSeen[i] = Convert.ToInt32(a2[i]); } var lg = A("league"); for (int i = 0; i < p.League.Length && i < lg.Count; i++) p.League[i] = Convert.ToInt32(lg[i]); p.Skill = j.ContainsKey("skill") ? N("skill") / 1000.0 : 1; p.Styles = j.TryGetValue("styles", out var sy) ? sy as string ?? "" : "";
            var to = A("tools"); for (int i = 0; i < p.Tools.Length && i < to.Count; i++) p.Tools[i] = Convert.ToInt32(to[i]);
            foreach (var x in A("taught")) if (x is string s) p.Taught.Add(s); p.LoadLeague(j); p.LoadPush(j);
            return p;
        }
    }

    public sealed class DayResult
    { /// <summary>Bugün ilk kez görülen kural.</summary>
        public string Rule;
       
        public int Day, Goal, Demand, Served, Score, Missed, Rival, Stars, Sales, SeedCoins, SpillCoins, CrateCoins, AlbumCoins;
        public bool Record; /* arka arkaya tam kesim */ public int Streak; public bool Won, FirstWin, ToolGift; public Station Bottleneck;
        public int Total => Sales + SeedCoins + SpillCoins + CrateCoins + AlbumCoins;
    }

    /// <summary>Kayıt: "DM1 crc32\njson", A/B iki dosya; sağlam olanların en yenisi okunur.</summary>
    public static class SaveCodec
    {
        public static string Encode(Progress p) { var j = MiniJson.Serialize(p.ToJson()); return $"DM1 {Crc32(j):x8}\n{j}"; }
        public static Progress Decode(string t)
        {
            if (string.IsNullOrEmpty(t) || !t.StartsWith("DM1 ", StringComparison.Ordinal)) return null;
            int nl = t.IndexOf('\n'); if (nl < 0) return null; var json = t.Substring(nl + 1);
            if (!uint.TryParse(t.Substring(4, nl - 4), System.Globalization.NumberStyles.HexNumber, null, out var crc) || crc != Crc32(json)) return null;
            try { return Progress.FromJson((Dictionary<string, object>)MiniJson.Parse(json)); } catch { return null; }
        }
        public static Progress Choose(string a, string b)
        {
            Progress x = Decode(a), y = Decode(b);
            return x != null && (y == null || x.Seq >= y.Seq) ? x : y ?? new Progress();
        }
        /// <summary>Son sağlam dosyanın üzerine yazılmaz.</summary>
        public static string NextSlot(Progress p) => p.Seq % 2 == 0 ? "A" : "B";
        public static uint Crc32(string s)
        {
            uint c = 0xFFFFFFFF; foreach (var b in Encoding.UTF8.GetBytes(s)) { c ^= b; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xEDB88320u : c >> 1; }
            return ~c;
        }
    }
}
