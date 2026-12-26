using System;
using System.Collections.Generic;

namespace DevMutfak.Core
{
    public enum DayKind { Normal, Hard, Bonus, Boss }
    /// <summary>Günün görevi: her gün başka bir kural öne çıkar. Race: yarış, Thief: rakip bardak çalar, Sprint: ilk varan kazanır, Vip: taçlı dev müşteri, Golden: ödül günü, Boss: hepsi bir arada.</summary>
    public enum Mission { Race, Thief, Sprint, Vip, Golden, Boss }
    /// <summary>Rakipler: her birinin kendi hamlesi var. Chef coşar, Mage meyveyi zırha çevirir, Knight bomba yollar, Pirate bardak çalar; Boss günü Chef hepsini yapar.</summary>
    public enum Foe { Chef, Mage, Knight, Pirate }
    /// <summary>Gün başında seçilen güç: iki karttan biri.</summary>
    public enum Perk { None, Big, Gold, Calm, Sharp, Final, Giant }
    /// <summary>Reklamın akıştaki yeri. Double: akşam 2 kat, Both: iki gücü birden al, Extra: +15 sn, Coins: eksik jeton, Between: geçiş (yalnız 13+).</summary>
    public enum AdPlace { Double, Both, Extra, Coins, Between, Tool, Special, Egg, Daily, Cup }
    /// <summary>Satılanlar. İlk dördü kalıcıdır ve herkese; ötekiler tükenir ve yalnız 13+.</summary>
    public enum Item { Starter, NoAds, Skin, Costume, Bag, Piggy, BagBig, Deal, Card, PetWear, CupKnife }
    public enum Twist { None, Armor, Bomb, Pinata, Ice }
    public enum Station { Knife, Cook, Serve }
    public enum AgeBand { Under13 = 0, Teen = 1, Adult = 2 }
    public enum Tool { Rage, Bell }

    public sealed class Floor
    {
        public readonly string Id; public readonly int Days, MaxLevel; public readonly double Base, Growth, CostMul;
        public Floor(string id, int days, double b, double g, int max, double cm) { Id = id; Days = days; Base = b; Growth = g; MaxLevel = max; CostMul = cm; }
    }

    /// <summary>Yiyecek kuralı. Görünüş (renk, doku) Unity katmanındadır. Family: aynı renkten iki meyve aynı gün gelmez.</summary>
    public sealed class Food
    {
        public readonly string Id; public readonly int Family, FromDay;
        public Food(string id, int family, int from) { Id = id; Family = family; FromDay = from; }
    }

    /// <summary>Oyunun bütün sayıları. Denge değişikliği yalnızca burada yapılır (kaynak: web prototipi v7).</summary>
    public static class Config
    {
        public static readonly Floor[] Floors =
        {
            new Floor("beach", 10, 40, 1.065, 8, 1),
            new Floor("forest", 20, 42, 1.07, 10, 1.6),
            new Floor("snow", 30, 44, 1.05, 12, 2.5),
        };

        public static readonly Food[] Foods =
        {
            new Food("watermelon", 0, 1), new Food("orange", 1, 1), new Food("melon", 1, 2), new Food("kiwi", 2, 3),
            new Food("dragonfruit", 3, 5), new Food("tomato", 0, 7), new Food("galaxy", 4, 9), new Food("pineapple", 1, 11),
            new Food("mango", 1, 16), new Food("coconut", 3, 23), new Food("snowfruit", 4, 31), new Food("pomegranate", 0, 38),
            new Food("blueberry", 5, 46), new Food("golden", 9, int.MaxValue),
        };
        public static int GoldenFood => Foods.Length - 1;

        // Gün
        public const double DaySeconds = 55, RushFrom = .5, RushTo = .75, RushRate = 1.75, CalmRate = .75; // iskele boş kalmasın
        public const double DemandMul = .82, Under13Mul = .9, HardMul = 1.2, BonusMul = .85, BossMul = 1.15, BonusPay = 1.5;
        public const int DemandCap = 190, FirstDayDemand = 22;
        public const double Star2 = .9; public const int Star3MaxMiss = 1;
        public const double ReqTop = .5;
        public const double ExtraSeconds = 15, ExtraOfferRatio = .25; public const int ExtraOfferMin = 3;

        // Kes
        public const int PiecesPerFood = 112, MaxPieces = 420, HoneTaps = 3;
        public const double BladeGap = .46, CutCooldown = .1, FrenzySeconds = 6, PerfectMul = 1.5, GoldenMul = 3, MinCutShare = .07, CrumbShare = .14, StoneDrop = .45, StoneAuto = 7;
        // İnce kesim (sahneli gün): kesik yalnız parmağın geçtiği parçayı böler; parça lokma kadar kalınca düşer, el çekilince bant kalanları taşır.
        public static double Bite(AgeBand a) => a == AgeBand.Under13 ? .075 : .05; public const double FineMin = .002, FineGap = .115, FineWear = 2.6, FineStep = .05, StyleX = 1.5, StyleZ = 1.75, StyleStar = 2, SprayShare = .06; public const int FineSteps = 10;
        /// <summary>El çekildikten kaç saniye sonra kalan parçalar kazana gider.</summary>
        public static double IdleAfter(int cuts) => cuts < 3 ? 2.4 : 1.3;
        /// <summary>Çizginin parçayı bölmesi için geçmesi gereken pay.</summary>
        public static double Cover(AgeBand a) => a == AgeBand.Under13 ? .28 : .42;
        public static double Wear(int l) => 24 + 5 * l;
        public static int Blades(int l) => Math.Min(7, 1 + (l + 1) / 2);
        public static double BurstVolume(int l) => Math.Min(.24, .08 + .02 * l);

        // Pişir
        public const int PerGlass = 40, PotCapacity = 160, CookDay = 3, Batch = 3, CounterPerFood = 3;
        public const double AutoCook = .85, EasyCook = 1.25;
        public static double CookSeconds(int l) => 2.75 / Math.Pow(1.22, l);
        public static int CookTaps(int l) => Math.Max(2, 5 - l / 2);

        /// <summary>Karıştırma: parmağın kazanda atacağı tur. Köpük yükselince parmak çekilirse bir bardak altın olur.</summary>
        public static double StirTurns(int l) => .4 * CookTaps(l);
        public const int GoldMul = 2; public static double FoamSeconds(AgeBand a) => a == AgeBand.Under13 ? 1.1 : .8;

        // Servis
        /// <summary>Tek kaydırmada art arda doyurulan 2. ve 3. müşterinin ek ödülü (bardak fiyatı katı).</summary>
        public static int ChainPay(int n) => n == 2 ? 1 : n == 3 ? 2 : 0;
        public const int ServeDay = 2, Spots = 3;
        public const double Patience = 14, TapPatience = 1.2, AutoFill = 1.2;
        public static double ServeSeconds(int l) => 2.05 / Math.Pow(1.22, l);
        public static int FillTaps(int l) => l < 3 ? 3 : l < 6 ? 2 : 1;

        // Taşan meyve
        public const int CrateCapacity = 320; public const double CrateRefill = 26, CrateSale = .5, SpillSale = .25;

        // Jokerler
        public const int FeastDay = 3, RageDay = 4, BellDay = 5, FeastMin = 10, FeastEatMin = 4, ToolMax = 3, MercyMax = 6;
        public const double FeastShare = .22, FeastEatShare = .08, CalledFoodCharge = 1.5, FeastAutoUnder13 = 6, FeastAutoTeen = 9, AutoPick = .6;
        public const int SecretsPerDay = 2, SeedPrice = 2, AlbumSize = 12;

        // Reklam ve çevrimdışı
        public static readonly int[] AdCap = { 10, 20, 20 };
        public const double GiftShare = .4, OfflinePerHour = .06, OfflineMaxHours = 8; public const int GiftMin = 15, GiftPerNight = 2;

        /// <summary>JavaScript Math.round ile aynı: yarımlar yukarı.</summary>
        public static int Round(double x) => (int)Math.Floor(x + .5);

        public static int FirstDay(int floor) { int d = 0; for (int i = 0; i < floor; i++) d += Floors[i].Days; return d; }
        public static int TotalDays => FirstDay(Floors.Length);
        /// <summary>Mutlak günü (1..60) kat ve kat içi güne çevirir.</summary>
        public static (int day, int floor) Locate(int abs)
        {
            int f = 0; while (f < Floors.Length - 1 && abs > FirstDay(f) + Floors[f].Days) f++;
            return (abs - FirstDay(f), f);
        }
        public static DayKind Kind(int abs)
        {
            var (d, f) = Locate(abs);
            if (d == Floors[f].Days) return DayKind.Boss;
            if (d % 5 == 0) return DayKind.Hard;
            return d > 1 && d % 5 == 1 ? DayKind.Bonus : DayKind.Normal;
        }
        public static Mission MissionOf(int abs)
        {
            var (d, f) = Locate(abs); var k = Kind(abs); if (k == DayKind.Boss) return Mission.Boss; if (k == DayKind.Bonus) return Mission.Golden; if (k == DayKind.Hard) return Mission.Sprint;
            if (f == 0 && d < 4) return Mission.Race; switch (d % 5) { case 4: return d % 10 == 4 ? Mission.Thief : Mission.Sprint; case 2: return Mission.Vip; case 3: return Mission.Thief; default: return Mission.Race; }
        }

        // Rakip aşçı: kendi hızıyla satar, küsen her müşterinin yarısı ona gider. Fark açılınca biraz yavaşlar ya da hızlanır (yarış son ana kadar sürsün).
        public static double RivalPace(int abs, AgeBand a) => (a == AgeBand.Under13 ? .78 : .9) * (abs == 1 ? 1 : abs == 2 ? 1.1 : 1); public static double RivalSteal(AgeBand a) => a == AgeBand.Under13 ? .22 : .5;
        public const double RivalStun = 4, BandFast = 1.2; public const int BandLead = 4; public static double BandSlow(AgeBand a) => a == AgeBand.Under13 ? .3 : .55;
        /// <summary>Rakip, öndeki oyuncuya bu kadar bardak kalana dek hızlanarak yetişir; geçmesi için oyuncunun yavaşlaması gerekir.</summary>
        public static double ChaseGap(AgeBand a) => a == AgeBand.Under13 ? 9 : 10;
        /// <summary>Rakip günde iki kez çıldırır: kısa sürede öne geçmeye çalışır (güç kullanma anı). Son saniyelerde her bardak iki sayılır (geri dönüş anı).</summary>
        public static Foe FoeOf(int abs) { if (MissionOf(abs) == Mission.Boss) return Foe.Chef; if (MissionOf(abs) == Mission.Golden) return Foe.Chef; if (MissionOf(abs) == Mission.Thief) return Foe.Pirate; switch (Locate(abs).day % 5) { case 3: case 1: return abs < 3 ? Foe.Chef : Foe.Mage; case 0: case 2: return abs < 3 ? Foe.Chef : Foe.Knight; default: return Foe.Mage; } }
        /// <summary>Deplasman: ilk katta da gün gün başka mekân (0 sahil, 1 orman, 2 kar).</summary>
        public static int VenueOf(int abs) { var (d, f) = Locate(abs); return (f + (d % 10 == 4 || d % 10 == 5 ? 1 : d % 10 == 7 || d % 10 == 8 ? 2 : 0)) % 3; }
        public const double Star3Lead = 1.2; public const int LeagueSize = 6; // lig: biz, dört rakip, ahtapot
        // reklam: günlük tavan, geçiş reklamı kuralları (Burak onayladı, 21 Aralık)
        public static int BetweenFrom = 4, BetweenEvery = 2, BetweenKid = 4, OfferGap = 2; public const double GatherAfter = .8, GatherFrom = .4; public const int AdKinds = 10, ItemKinds = 11, BigTools = 18, DealTools = 3, CardDays = 7; public const double CoinGapMax = .4; public const double PiggyShare = .2; public const int BagTools = 5, OfferAds = 4, OfferMax = 3; public static int PiggyCap(int floor) => 1500 * (floor + 1);
        // Tarif: misafir üç bardaklık karışım ister, meyveyi oyuncu seçer
        public const int MixDay = 5, PickDay = 4, MixCups = 3, MixPay = 4; public const double MixEvery = 13, MixPatience = 1.7;
        // bıçaklar
        public const double BoomerangBack = .28, MagnetMul = 1.12;
        public const int PerkDay = 2; public const double PerkBig = 1.4, PerkFinal = 20, PerkGiantAt = .4;
        public static (Perk, Perk) PerksOf(int abs, int salt) { int k = abs * 2 + salt, a = k % 6, b = (k + 1 + abs / 3 % 2 * 2) % 6; return ((Perk)(a + 1), (Perk)(b + 1)); }
        /// <summary>Rakibin günlük formu: kimi gün zayıf, kimi gün çok iyi; fark ustalıkla açılır.</summary>
        public const double FormLow = .74, FormHigh = 1.1, ChaseRate = .13;
        public const double SurgeSeconds = 5, FinalSeconds = 10; public static double SurgeOver(AgeBand a) => a == AgeBand.Under13 ? 1.8 : 2.2; public const double SurgeMax = 2.4, ShockSeconds = 2.5;
        // Huylu meyveler: zırhlı iki darbede açılır, bombaya dokunulmaz, pinyata vurdukça jeton döker
        /// <summary>Buz: parmakla ovulan yol (meyve yarıçapı). Eriyen meyve daha sulu olur.</summary>
        public static double IceRub(AgeBand a) => a == AgeBand.Under13 ? 5 : 7; public const double IceMul = 1.35, MonkeyEvery = 4.2; public static double MonkeyWalk(AgeBand a) => a == AgeBand.Under13 ? 3.4 : 2.5;
        public const int ArmorHits = 2, PinataHits = 8; public const double BombSeconds = 2.3, PinataSeconds = 5, BoomPause = 1.4;
        public const int ThrowPoints = 2; public const double ThiefEvery = 9.5, ThiefWalk = 2.4; public const int ThiefPay = 3, VipCups = 3, VipPay = 3; public const double VipEvery = 11;

        // Kurulan sahil: yıldız toplandıkça sırayla on parça açılır. Her birkaç kazanılan günde bir hayvan dost yerleşir.
        public const int Builds = 10; private static readonly int[] BuildAt = { 1, 3, 5, 8, 11, 14, 17, 20, 24, 28 }; private static readonly int[] FriendAt = { 1, 3, 5, 7, 9, 10 }; public const int Friends = 6;
        public static int BuildStars(int floor, int i) => Round(BuildAt[i] * Floors[floor].Days / 10.0); public static int FriendDay(int floor, int i) => FriendAt[i] * Floors[floor].Days / 10;

        public static int Price(int abs, bool replayOfFullDay = false) =>
            Round(5 * Math.Pow(1.055, Locate(abs).day - 1) * (Kind(abs) == DayKind.Bonus ? BonusPay : 1) * (replayOfFullDay ? .5 : 1));
        public static int Demand(int abs, AgeBand age)
        {
            var (d, f) = Locate(abs); var q = Floors[f];
            double b = abs < 2 ? FirstDayDemand : q.Base * DemandMul * (abs == 2 ? .8 : abs == 3 ? .9 : 1);
            var k = Kind(abs);
            double m = k == DayKind.Boss ? BossMul : k == DayKind.Hard ? HardMul : k == DayKind.Bonus ? BonusMul : 1;
            return Math.Min(DemandCap, Round((age == AgeBand.Under13 ? Under13Mul : 1) * b * Math.Pow(q.Growth, d - 1) * m));
        }
        /// <summary>İlk beş gün yumuşak başlar: ilk izlenim kazanmak olmalı. Küçük yaşta hedef hep daha düşük; aynı günde her kayıp hedefi biraz indirir.</summary>
        private static readonly double[] Ease = { .7, .78, .82, .85, .9 }; public const double GoalUnder13 = .8, GoalPerFail = .08; public const int GoalFailMax = 3;
        public static int Goal(int abs, AgeBand age, int fails = 0) => (int)Math.Ceiling(Demand(abs, age) * Math.Min(.72, .55 + .02 * Locate(abs).day)
            * (abs <= Ease.Length ? Ease[abs - 1] : 1) * (age == AgeBand.Under13 ? GoalUnder13 : 1) * (1 - GoalPerFail * Math.Min(GoalFailMax, fails)) - 1e-9);
        public static int Cost(int level, int floor) =>
            Round((level > 2 ? 150 * Math.Pow(1.53, level) : level == 0 ? 60 : level == 1 ? 130 : 260) * Floors[floor].CostMul / 5) * 5;
        public static int StarsForLevel(int level, int floor) => level < 2 ? 0 :
            Round(Floors[floor].Days * 3 * ReqTop * Math.Pow((level - 1) / (double)(Floors[floor].MaxLevel - 2), 1.5));
        public static int FeastNeed(int abs, AgeBand age) => Math.Max(FeastMin, Round(Demand(abs, age) * FeastShare));
        public static int FeastEats(int abs, AgeBand age) => Math.Max(FeastEatMin, Round(Demand(abs, age) * FeastEatShare));

        /// <summary>Günün meyveleri: en yeniden geriye, her renk ailesinden bir tane, en çok 3.</summary>
        public static int[] DayFoods(int abs)
        {
            if (abs < 2) return new[] { 0 };
            int n = abs < 3 ? 2 : 3; var o = new List<int>(); var used = new HashSet<int>();
            for (int i = Foods.Length - 1; i >= 0 && o.Count < n; i--)
                if (Foods[i].FromDay <= abs && used.Add(Foods[i].Family)) o.Insert(0, i);
            return o.ToArray();
        }
    }

    /// <summary>Platformdan bağımsız, tohumlu rastgelelik (aynı tohum her cihazda aynı gün).</summary>
    public sealed class Rng
    {
        private ulong _s;
        public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; if (_s == 0) _s = 1; Next(); Next(); }
        public double Next() { _s ^= _s << 13; _s ^= _s >> 7; _s ^= _s << 17; return (_s >> 11) / (double)(1UL << 53); }
        public double Range(double a, double b) => a + Next() * (b - a);
        public int Index(int n) => (int)(Next() * n);
    }
}
