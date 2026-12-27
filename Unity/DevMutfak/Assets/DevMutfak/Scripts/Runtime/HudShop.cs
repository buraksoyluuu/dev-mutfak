using System;
using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DevMutfak.Game
{
    // Mağaza, izin, güncelleme pencereleri ve hatırlatma metinleri.
    public sealed partial class Hud
    {
        public static string ItemIcon(Item i) => new[] { "rage", "star", "dragon", "face_knight", "bell", "coin", "rage", "feast", "sun", "petwear", "cupknife" }[(int)i];
        public static string ItemName(Item i)
        {
            switch (i) { case Item.Starter: return L.T("Başlangıç paketi", "Starter pack"); case Item.NoAds: return L.T("Reklamsız", "No ads"); case Item.Skin: return L.T("Ejder bıçağı", "Dragon knife"); case Item.Costume: return L.T("Rakip kostümleri", "Rival costumes"); case Item.Bag: return L.T("Joker paketi", "Power pack"); case Item.BagBig: return L.T("Büyük joker paketi", "Big power pack"); case Item.Deal: return L.T("Günlük fırsat", "Daily deal"); case Item.Card: return L.T("7 günlük kart", "7-day card"); case Item.PetWear: return L.T("Dost kostümleri", "Friend outfits"); case Item.CupKnife: return L.T("Kupa bıçağı", "Champion knife"); default: return L.T("Kumbara", "Piggy bank"); }
        }
        private static string ItemText(Item i, Progress p)
        {
            switch (i)
            {
                case Item.Starter: return L.T("Her gün 1 Çılgın + 1 Dev zili. Tek ödeme, süresiz.", "1 Frenzy + 1 Giant bell daily. Pay once, forever."); case Item.NoAds: return L.T("Reklam yok, ödüller hemen senin. Tek ödeme.", "No ads, rewards right away. Pay once."); case Item.Skin: return L.T("Her kesikte ateş patlar", "Fire bursts with every cut"); case Item.PetWear: return L.T("Şapka, gözlük, pelerin: 8 dosta da", "Hat, shades, cape for all 8 friends"); case Item.CupKnife: return L.T("Her kesikte yıldızlar saçılır", "Stars fly with every cut"); case Item.Costume: return L.T("Şövalye, Sihirbaz ve Kapkaç ol", "Be the Knight, the Mage or Swipe");
                case Item.Bag: return L.T("5 Çılgın + 5 Dev zili", "5 Frenzy + 5 Giant bells"); case Item.BagBig: return L.T("18 Çılgın + 18 Dev zili", "18 Frenzy + 18 Giant bells"); case Item.Deal: return L.T("3 Çılgın + 3 Dev zili + ", "3 Frenzy + 3 Giant bells + ") + Num(p.DealCoins) + L.T(" jeton", " coins"); case Item.Card: return L.T("7 gün, her gün: 1 Çılgın + 1 Dev zili + ", "7 days, each day: 1 Frenzy + 1 Giant bell + ") + Num(p.CardCoins) + L.T(" jeton", " coins"); default: return (p.PiggyFull ? L.T("Oynadıkça doldu: ", "Filled as you played: ") : L.T("Oynadıkça doluyor", "Fills up as you play")) + (p.PiggyFull ? Num(p.Piggy) : "");
            }
        }
        private void Fit(RectTransform c, float h) { float room = Screen.height / Unit - 40; if (h > room) c.localScale = Vector3.one * (room / h); }
        private Text Wrap(Text t) { t.horizontalOverflow = HorizontalWrapMode.Wrap; return t; }
        /// <summary>Üstte günlük şeyler (13+), altta kalıcılar ve jokerler. 13 altı yalnız kalıcı ürünleri görür.</summary>
        public void Shop(Progress p, string today, Action<Item> buy, Action restore)
        {
            bool kid = p.Band == AgeBand.Under13; var grid = kid ? new List<Item> { Item.NoAds, Item.Starter, Item.Costume, Item.PetWear, Item.Skin, Item.CupKnife } : new List<Item> { Item.NoAds, Item.Starter, Item.Bag, Item.BagBig, Item.Costume, Item.PetWear, Item.Skin, Item.CupKnife }; int rows = grid.Count / 2, top = kid ? 0 : 3; float H = 62 + top * 90 + rows * 122 + 92; var c = Pop(H, L.T("Mağaza", "Shop")); Fit(c, H); float y = -60;
            void Bar(Item i, Color bg, Color ink, bool open, string shut)
            {
                var r = Img(c, bg, 0, y, 340, 82, 20, TC).rectTransform; y -= 90; Icon(r, ItemIcon(i), 10, 0, 54, 54, ML); Txt(r, ItemName(i), 18, 72, -9, 160, 26, TL, TextAnchor.MiddleLeft, true, ink); Wrap(Txt(r, ItemText(i, p), 12, 72, -35, 160, 44, TL, TextAnchor.UpperLeft, false, ink));
                Btn(r, open ? Green : Art.Hex("#d9d2c2"), open ? Art.Hex("#1d6337") : Sand, -8, 0, 94, 50, MR, 16, () => { if (open) buy(i); }, out var q); Txt(q, open ? Store.Price(i) : shut, open ? 16 : 13, 0, 0, 92, 40, Mid, TextAnchor.MiddleCenter, true, open ? Color.white : Ink);
            }
            if (!kid) { Bar(Item.Deal, Art.Hex("#ffe08a"), Ink, p.DealReady(today), L.T("Yarın yenisi", "New one tomorrow")); Bar(Item.Card, Purple, Color.white, p.CardLeft == 0, L.T("Kalan: ", "Left: ") + p.CardLeft); Bar(Item.Piggy, Art.Hex("#ffd3e4"), Ink, p.PiggyFull, Num(p.Piggy) + " / " + Num(p.PiggyNeed)); if (!p.PiggyFull) { var bar = Img(c, Color.white, -8, y + 24, 172, 8, 4, TC).rectTransform; Img(bar, Art.Hex("#e2447f"), 0, 0, Mathf.Max(8, 172f * p.Piggy / p.PiggyNeed), 8, 4, ML); } }
            for (int n = 0; n < grid.Count; n++)
            {
                var k = grid[n]; bool own = p.Has(k); var r = Img(c, Color.white, (n % 2 - .5f) * 174, y - n / 2 * 122, 166, 114, 20, TC).rectTransform; if (k == Item.Costume) for (int q = 0; q < 3; q++) Icon(r, new[] { "face_mage", "face_knight", "face_pirate" }[q], (q - 1) * 34, -4, 34, 34, TC); else if (k == Item.BagBig) { Icon(r, "rage", -17, -4, 34, 34, TC); Icon(r, "bell", 17, -4, 34, 34, TC); } else Icon(r, ItemIcon(k), 0, -4, 34, 34, TC);
                Txt(r, ItemName(k), 14, 0, -37, 162, 20, TC, TextAnchor.MiddleCenter); Wrap(Txt(r, ItemText(k, p), 11, 0, -55, 156, 28, TC, TextAnchor.UpperCenter, false, Teal)); Btn(r, own ? Art.Hex("#d6f5cf") : Green, own ? Sand : Art.Hex("#1d6337"), 0, 5, 120, 28, BC, 13, () => { if (!own) buy(k); else if (k == Item.Costume) OnDress?.Invoke(); else if (k == Item.Skin || k == Item.CupKnife) OnKnife?.Invoke(); }, out var b); if (own && k == Item.Costume) Icon(b, Cards.HeroFace, 0, 0, 28, 28, Mid); else Txt(b, own ? k == Item.Skin && p.KnifeSkin == 1 || k == Item.CupKnife && p.KnifeSkin == 2 ? L.T("Takılı", "In use") : k == Item.Skin || k == Item.CupKnife ? L.T("Tak", "Use") : L.T("Senin", "Yours") : Store.Price(k), 16, 0, 0, 116, 28, Mid, TextAnchor.MiddleCenter, true, own ? Ink : Color.white);
            }
            if (App.TestBuild) Txt(c, L.T("Test sürümü: ücret alınmaz", "Test build: no charge"), 11, 0, 58, 330, 16, BC, TextAnchor.MiddleCenter, false, Teal); Btn(c, Cream, Cream, -84, 12, 164, 42, BC, 14, restore, out var rs); Txt(rs, L.T("Satın almayı geri yükle", "Restore purchases"), 13, 0, 0, 164, 36, Mid, TextAnchor.MiddleCenter, false, Teal); Btn(c, Cream, Sand, 84, 12, 150, 42, BC, 14, ClosePop, out var x); Txt(x, L.T("Kapat", "Close"), 18, 0, 0, 150, 36, Mid, TextAnchor.MiddleCenter);
        }
        /// <summary>İhtiyaç anında tek teklif: neden şimdi, ne verir, kaça.</summary>
        public void Offer(Item i, Progress p, Action<Item> buy)
        {
            string why; switch (i) { case Item.Bag: why = L.T("Rakip zor mu geldi?", "Tough rival?"); break; case Item.NoAds: why = L.T("Reklam beklemek yok", "No more waiting for ads"); break; case Item.Starter: why = L.T("Güçlerin hiç bitmesin", "Never run out of powers"); break; case Item.Skin: why = L.T("Bıçağın ateş saçsın!", "Set your knife on fire!"); break; case Item.Costume: why = L.T("Onu yendin! Kıyafetini giy", "You beat them! Wear their outfit"); break; case Item.PetWear: why = L.T("Dostların süslensin!", "Dress up your friends!"); break; case Item.CupKnife: why = L.T("Şampiyona yakışır!", "Fit for a champion!"); break; case Item.Deal: why = L.T("Bugüne özel", "Just for today"); break; case Item.Card: why = L.T("Her gün bir hediye", "A gift every day"); break; default: why = L.T("Kumbaran doldu!", "Your piggy bank is full!"); break; }
            var c = Pop(362, why); if (i == Item.Costume) for (int q = 0; q < 3; q++) Icon(c, new[] { "face_mage", "face_knight", "face_pirate" }[q], (q - 1) * 96, -54, 88, 88, TC); else Icon(c, ItemIcon(i), 0, -54, 88, 88, TC); Txt(c, ItemName(i), 21, 0, -144, 330, 28, TC, TextAnchor.MiddleCenter, true, Purple); Wrap(Txt(c, ItemText(i, p), 16, 0, -172, 306, 70, TC, TextAnchor.UpperCenter, false, Teal));
            Btn(c, Green, Art.Hex("#1d6337"), 0, 54, 230, 56, BC, 20, () => buy(i), out var y); Txt(y, Store.Price(i), 24, 0, 0, 220, 46, Mid, TextAnchor.MiddleCenter, true, Color.white); Btn(c, Cream, Cream, 0, 10, 200, 40, BC, 14, ClosePop, out var n); Txt(n, L.T("Şimdi değil", "Not now"), 17, 0, 0, 200, 36, Mid, TextAnchor.MiddleCenter, false, Teal);
        }
        /// <summary>Ödeme penceresi kapanınca "near" ile yeniden çağrılır: oyuncu artık mağazayı değil ürününü bekler.</summary>
        public void Wait(bool near = false) { var c = Pop(150, near ? L.T("Az kaldı…", "Almost there…") : L.T("Mağaza açılıyor", "Opening the store")); Txt(c, "· · ·", 40, 0, 26, 200, 50, BC, TextAnchor.MiddleCenter, true, Teal); }
        public void Toast(string t) => Float(new Vector2(Screen.width * .5f, Screen.height * .62f), t, Color.white, 23, 2.6f);
        /// <summary>Alınan şeyin ödül anı: ne geldiyse tek tek, büyük ve sayısıyla ortaya düşer.</summary>
        public void Gift(Item i, int rage, int bell, int coins, Action ok)
        {
            var l = new List<(string icon, string n)>(); if (coins > 0) l.Add(("coin", "+" + Num(coins))); if (rage > 0) l.Add(("rage", "+" + rage)); if (bell > 0) l.Add(("bell", "+" + bell)); if (l.Count == 0) { if (i == Item.Costume) foreach (var f in new[] { "face_mage", "face_knight", "face_pirate" }) l.Add((f, "")); else l.Add((ItemIcon(i), "")); }
            GiftBox(l, L.T("Hepsi senin!", "All yours!"), ItemName(i), ok);
        }
        /// <summary>Uzun aradan dönene karşılama hediyesi.</summary>
        public void BackGift(bool pets, int coins, int tools, int treats, Action ok) { var l = new List<(string icon, string n)> { ("coin", "+" + Num(coins)), ("rage", "+" + tools), ("bell", "+" + tools) }; if (treats > 0) l.Add(("treat", "+" + treats)); GiftBox(l, L.T("Hoş geldin!", "Welcome back!"), pets ? L.T("Dostların sana bunları ayırdı", "Your friends saved these for you") : L.T("Mutfakta seni bunlar bekliyordu", "These were waiting in the kitchen"), ok); }
        private void GiftBox(List<(string icon, string n)> l, string title, string sub, Action ok)
        {
            bool num = l[0].n != ""; float h = num ? 330 : 300; var c = Pop(h, title); Txt(c, sub, 18, 0, -52, 330, 26, TC, TextAnchor.MiddleCenter, true, Purple); float step = l.Count == 1 ? 0 : l.Count > 3 ? 84 : 108; for (int k = 0; k < l.Count; k++) { float x = (k - (l.Count - 1) / 2f) * step, s = l.Count == 1 ? 118 : l.Count > 3 ? 74 : 90; var b = Img(c, Art.Hex("#fff1c9"), x, -88, s, s, s / 2, TC).rectTransform; Icon(b, l[k].icon, 0, 0, s * .72f, s * .72f, Mid); _gift.Add(b); if (num) { var t = Txt(c, l[k].n, 25, x, -88 - s - 4, 106, 32, TC, TextAnchor.MiddleCenter); _gift.Add(t.rectTransform); } }
            Btn(c, Green, Art.Hex("#1d6337"), 0, 22, 240, 58, BC, 20, () => { ClosePop(); ok?.Invoke(); }, out var y); Txt(y, L.T("Süper!", "Awesome!"), 23, 0, 0, 230, 48, Mid, TextAnchor.MiddleCenter, true, Color.white); _giftT = 0; TickPop(0); for (int k = 0; k < 4; k++) Burst(k);
        }
        public Action OnKnife; /* büyüyen dostun kutlaması */ public void PetGrew() { _giftT = 0; for (int k = 0; k < 4; k++) Burst(k); }
        private readonly List<RectTransform> _gift = new List<RectTransform>(); private readonly List<(RectTransform r, Vector2 v)> _conf = new List<(RectTransform, Vector2)>(); private float _giftT;
        private void Burst(int seed) { for (int k = 0; k < 9; k++) { float a = (k + seed * .27f) / 9f * Mathf.PI * 2; var r = Img(_pop, new[] { Gold, Red, Purple, Green }[seed], 0, 30, 11, 11, 3, Mid).rectTransform; r.localRotation = Quaternion.Euler(0, 0, k * 37); _conf.Add((r, new Vector2(Mathf.Cos(a) * (170 + seed * 55), Mathf.Sin(a) * (190 + seed * 60) + 120))); } }
        /// <summary>Pencere açıkken oyun durur, yalnız bu canlanır.</summary>
        public void TickPop(float dt)
        {
            if (_pop == null || _gift.Count + _conf.Count == 0) return; _giftT += dt; for (int k = 0; k < _gift.Count; k++) { if (!_gift[k]) continue; float t = Mathf.Clamp01((_giftT - .08f - k * .13f) / .38f), u = t - 1, s = t <= 0 ? 0 : 1 + 2.7f * u * u * u + 1.7f * u * u; _gift[k].localScale = Vector3.one * (t >= 1 ? 1 + .03f * Mathf.Sin(_giftT * 5 + k) : s); }
            float q = _giftT / 1.3f; foreach (var (r, v) in _conf) { if (!r) continue; r.anchoredPosition = new Vector2(v.x * q, 30 + v.y * q - 420 * q * q); r.localScale = Vector3.one * Mathf.Max(0, 1 - q); }
        }
        /// <summary>Bildirim izni: ne haber vereceğini söyler, "sonra" demek serbest.</summary>
        public void AskPush(Action yes, Action no)
        {
            var c = Pop(400, L.T("Haber vereyim mi?", "Want a heads-up?")); Icon(c, "egg", 0, -56, 120, 120, TC); Txt(c, L.T("Yumurtan çatlayınca söylerim", "I'll tell you when your egg hatches"), 18, 0, -184, 340, 28, TC, TextAnchor.MiddleCenter, true, Purple); Wrap(Txt(c, L.T("Günde en çok bir haber, gece hiç. İstediğin an ayarlardan kapatırsın.", "One message a day at most, never at night. Turn it off in settings anytime."), 15, 0, -214, 316, 60, TC, TextAnchor.UpperCenter, false, Teal));
            Btn(c, Green, Art.Hex("#1d6337"), 0, 66, 260, 58, BC, 20, () => { ClosePop(); yes(); }, out var y); Txt(y, L.T("Haber ver", "Yes, tell me"), 22, 0, 0, 250, 48, Mid, TextAnchor.MiddleCenter, true, Color.white); Btn(c, Cream, Cream, 0, 14, 200, 42, BC, 14, () => { ClosePop(); no(); }, out var n); Txt(n, L.T("Sonra", "Later"), 18, 0, 0, 200, 36, Mid, TextAnchor.MiddleCenter, false, Teal);
        }
        /// <summary>Zorunlu güncellemede kapatma düğmesi yok.</summary>
        public void Update(bool force, Action open, Action later)
        {
            var c = Pop(force ? 330 : 380, L.T("Yeni sürüm hazır!", "New version is ready!")); Icon(c, "star", 0, -56, 104, 104, TC); Wrap(Txt(c, force ? L.T("Devam etmek için oyunu güncelle. İlerlemen aynen duruyor.", "Update the game to continue. Your progress is safe.") : L.T("Yenilikler seni bekliyor. İlerlemen aynen duruyor.", "Fresh stuff is waiting. Your progress is safe."), 17, 0, -170, 312, 60, TC, TextAnchor.UpperCenter, false, Teal));
            Btn(c, Green, Art.Hex("#1d6337"), 0, force ? 24 : 70, 260, 60, BC, 20, open, out var y); Txt(y, L.T("Güncelle", "Update"), 23, 0, 0, 250, 48, Mid, TextAnchor.MiddleCenter, true, Color.white); if (force) return; Btn(c, Cream, Cream, 0, 14, 200, 44, BC, 14, () => { ClosePop(); later?.Invoke(); }, out var n); Txt(n, L.T("Sonra", "Later"), 18, 0, 0, 200, 38, Mid, TextAnchor.MiddleCenter, false, Teal);
        }

        // ---------- hatırlatma metinleri: oyunun içinden bir ses, kısa ve samimi; satış ve suçlama yok ----------
        public static string FoeName(Foe f) => new[] { L.T("Bıyık Usta", "Chef Moustache"), L.T("Sihirbaz Mor", "Violet the Mage"), L.T("Şövalye Teneke", "Sir Tin"), L.T("Kapkaç", "Swipe") }[(int)f];
        public static (string title, string text) NoteText(Note n, int arg)
        {
            bool alt = arg >= Reminders.Alt; if (alt) arg -= Reminders.Alt; switch (n)
            {
                case Note.Food: return (PetName(arg) + L.T(" acıktı, maman hazır", " is hungry and a treat is ready") + " \U0001F37C", L.T("Bir mama ver, büyüsün. Sana daha çok yardım eder!", "Feed your friend to help them grow. Bigger friends help you more!"));
                case Note.League: return arg > 0 ? (L.T("Lig bu gece bitiyor", "The league ends tonight") + " \U0001F3C1", L.T($"İlk ikiye kalan puan: {arg}", $"Points to the top two: {arg}")) : (L.T("Lig bu gece bitiyor", "The league ends tonight") + " \U0001F3C1", L.T("İlk ikidesin! Yerini korumaya ne dersin?", "You're in the top two! Want to hold your place?"));
                case Note.Stuck: return (FoeName((Foe)arg) + L.T(" yoruldu, rövanş zamanı", " is tired. Time for a rematch") + " \U0001F4AA", L.T("Bu kez daha yavaş. Sıra sende!", "Slower this time. It's your turn!"));
                case Note.NewKind: return arg == 0 ? (L.T("Hırsız maymun ortalıkta", "A thief monkey is about") + " \U0001F412", L.T("Sıradaki bölümde meyveni ondan koru!", "Protect your fruit in the next level!")) : arg == 1 ? (L.T("Sıradaki meyve buz tutmuş", "The next fruit is frozen") + " \U0001F9CA", L.T("Ov, erit, sonra kes!", "Rub it, melt it, slice it!")) : (L.T("Bir sonraki bölüm gece", "The next level is at night") + " \U0001F319", L.T("Parlayan meyveleri karanlıkta kes!", "Slice glowing fruit in the dark!"));
                case Note.Gift: return arg < 0 ? (L.T("Mutfakta sana bir hediye var", "There's a gift for you in the kitchen") + " \U0001F381", L.T("Ne zaman istersen gel, seni bekliyor.", "Come by any time. It's waiting for you.")) : (L.T("Dostların sana hediye ayırdı", "Your friends saved you a gift") + " \U0001F381", L.T("Ne zaman istersen gel, seni bekliyor.", "Come by any time. It's waiting for you."));
                case Note.Cup: return arg == 1 ? (L.T("Kupaya tek maç kaldı", "One match left to win the cup") + " \U0001F3C6", L.T("Bıyık Usta finalde seni bekliyor!", "Chef Moustache is waiting in the final!")) : (L.T("Kupa finali seni bekliyor", "The cup final is waiting") + " \U0001F3C6", L.T("Kaldığın maçtan devam. Kupa sahilinde çok güzel durur!", "Pick up right where you left off. That cup would look great on your beach!"));
                case Note.Daily when alt: return (L.T("Bugün oynadın mı? ", "Today's quick game: ") + SpecialName((Special)arg) + " \U0001F349", L.T("Bir dakikalık eğlence, sonunda ödül var.", "One minute of fun with a prize at the end."));
                case Note.Rival when alt: return (FoeName((Foe)arg) + L.T(" yeni bir numara çalıştı", " practised a new trick") + " \U0001F3AF", L.T("Göstermek için seni bekliyor.", "Waiting to show you."));
                case Note.Pets when alt && arg >= 0: return (PetName(arg) + L.T(" sahilde sıkıldı", " wants to play") + " \U0001F43E", L.T("Birlikte bir meyve keselim mi?", "Shall we slice some fruit together?"));
                case Note.Egg: return (L.T("Tık tık! Yumurtan çatlıyor", "Knock knock! Your egg is hatching") + " \U0001F95A", L.T("İçinden iki göz sana bakıyor. Kim olduğunu görmeye gel!", "Two eyes are peeking at you. Come see who it is!"));
                case Note.Card: return (L.T("Bugünkü hediyen hazır", "Today's gift is ready") + " \U0001F381", L.T("Güçlerin ve jetonların tezgâhta duruyor.", "Your powers and coins are on the counter."));
                case Note.Daily: return (L.T("Günün oyunu: ", "Game of the day: ") + SpecialName((Special)arg) + " \U0001F349", L.T("Bir dakikalık eğlence, sonunda ödül var.", "One minute of fun with a prize at the end."));
                case Note.Rival: return (FoeName((Foe)arg) + L.T(" tezgâhı kurdu", " set up the stand") + " \U0001F60F", L.T("“Bugün beni geçemezsin!” diyor. Ne dersin?", "“You can't beat me today!” What do you say?"));
                case Note.Blade: return (BladeName((Blade)arg) + L.T(" çok yakın", " is so close") + " \u2728", L.T("Birkaç bölüm daha, sonra senin.", "A few more levels and it's yours."));
                case Note.Pets: return arg < 0 ? (L.T("Misafirler seni soruyor", "The guests are asking for you") + " \U0001F43E", L.T("Kazan ısındı, gel bir şeyler pişirelim.", "The pot is warm. Let's cook something.")) : (PetName(arg) + L.T(" kazanın başında bekliyor", " is waiting by the pot") + " \U0001F43E", L.T("Kazan ısındı, gel bir şeyler pişirelim.", "The pot is warm. Let's cook something."));
                default: return (L.T("Devin rafında bir şey kıpırdadı", "Something moved on the giant's shelf") + " \U0001F440", L.T("Canın isterse gel bak, bıraktığın gibi duruyor.", "Come look whenever you like. All is as you left it."));
            }
        }
    }
}
