using System;
using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DevMutfak.Game
{
    // Haftalık lig, kupa finali ve dost büyütme ekranları.
    public sealed partial class Hud
    {
        public static string TierName(int t) => new[] { L.T("Bronz", "Bronze"), L.T("Gümüş", "Silver"), L.T("Altın", "Gold"), L.T("Elmas", "Diamond"), L.T("Dev", "Giant") }[t]; public static string LeagueName(int t) => new[] { L.T("Bronz Lig", "Bronze League"), L.T("Gümüş Lig", "Silver League"), L.T("Altın Lig", "Gold League"), L.T("Elmas Lig", "Diamond League"), L.T("Dev Lig", "Giant League") }[t];
        public static string CupName(int t) => new[] { L.T("Bronz Kupa", "Bronze Cup"), L.T("Gümüş Kupa", "Silver Cup"), L.T("Altın Kupa", "Gold Cup"), L.T("Elmas Kupa", "Diamond Cup"), L.T("Dev Kupa", "Giant Cup") }[t];
        public static string FaceName(int i) => FaceNames[i]; public void MyCup(int t) => Icon(_panel, "cup" + t, -80, 136, 38, 38, Mid);
        private static string[] FaceIcons => new[] { Cards.HeroFace, "face_rival", "face_mage", "face_knight", "face_pirate", "face_octo" };
        private static string[] FaceNames => new[] { L.T("Sen", "You"), L.T("Bıyık", "Stache"), L.T("Mor", "Violet"), L.T("Teneke", "Tin"), L.T("Kapkaç", "Swipe"), L.T("Ahtapot", "Octo") };
        private static int[] Order(int[] pts) { var o = new List<int> { 0, 1, 2, 3, 4, 5 }; o.Sort((a, b) => pts[b] != pts[a] ? pts[b] - pts[a] : a - b); return o.ToArray(); }
        /// <summary>Sıradaki hedef, tek cümle.</summary>
        private static string Goal(Progress p, string today, CupState st)
        {
            if (st == CupState.Open) return L.T("Kupa finali açık!", "Cup final is open!"); if (st == CupState.Tomorrow) return L.T("Kupa finali yarın yine", "Cup final again tomorrow");  int n = p.WinsToTop(today); if (st == CupState.Won || n <= 0 && p.TopDay >= Progress.CupFrom) return Race(p, today); if (n <= 0) return p.TopDay < Progress.CupFrom ? L.T("Kupa finali 5. bölümde", "Cup final at level 5") : L.T("İlk 2'desin!", "You're in the top 2!"); return n == 1 ? L.T("1 galibiyet: ilk 2!", "1 win: top 2!") : L.T($"{n} galibiyet: ilk 2!", $"{n} wins: top 2!");
        }
        private static string Race(Progress p, string today) { var (w, g) = p.Nearest(today); return FaceNames[w] + (g > 0 ? L.T($" {g} puan önde!", $" leads by {g}!") : g == 0 ? L.T(" ile berabere!", " is level with you!") : L.T($" {-g} puan geride", $" is {-g} behind")); }
        private RectTransform _cupPulse;
        /// <summary>Akşam ekranının üstündeki lig şeridi: kupa, sıra, hedef.</summary>
        public void LeagueStrip(Progress p, string today, Action open)
        {
            var st = p.CupNow(today); bool go = st == CupState.Open; var e = Btn(_panel, go ? Gold : Cream, go ? Art.Hex("#b87413") : Sand, 0, -108, 330, 50, TC, 20, open, out var c); _cupPulse = go ? e : null; Icon(c, "cup" + p.Tier, 8, 0, 42, 42, ML); int rk = p.Rank(today); var b = Img(c, rk <= 2 ? Green : Purple, 56, 0, 42, 30, 15, ML); Txt(b.transform, rk + ".", 18, 0, 0, 42, 28, Mid, TextAnchor.MiddleCenter, true, Color.white);
            string g = Goal(p, today, st); Txt(c, g, g.Length > 25 ? 14 : 17, 108, 0, 196, 40, ML, TextAnchor.MiddleLeft); Txt(c, "›", 28, -12, 2, 20, 40, MR, TextAnchor.MiddleRight, true, Teal);
        }
        public void PulseCup() { if (_cupPulse) _cupPulse.localScale = Vector3.one * (1 + .025f * Mathf.Sin(Time.unscaledTime * 6)); }
        public void PetsButton(Progress p, Action open) { if (p.PetTotal == 0) return; Btn(_panel, Cream, Sand, 0, 430, 66, 58, BC, 18, open, out var q); int f = 0; for (int i = 0; i < Progress.PetCount; i++) if (p.HasPet(i)) { f = i; break; } Icon(q, "pet" + f, 0, -2, 36, 36, TC); Txt(q, L.T("Dostlar", "Friends"), 11, 0, 4, 66, 16, BC, TextAnchor.LowerCenter); if (p.Treats > 0 && !p.AllGrown) { var d = Img(q, Red, 6, 8, 26, 22, 11, TR); Txt(d.transform, p.Treats.ToString(), 13, 0, 0, 26, 22, Mid, TextAnchor.MiddleCenter, true, Color.white); } }

        /// <summary>Lig tablosu. hello: ilk kez açılıyor ya da kupa finali yeni açıldı.</summary>
        public void LeaguePop(Progress p, string today, bool hello, Action cup, Action ad)
        {
            var st = p.CupNow(today); const float H = 596; var c = Pop(H, st == CupState.Open && hello ? L.T("Kupa finali açıldı!", "Cup final unlocked!") : LeagueName(p.Tier)); Fit(c, H);
            for (int i = 0; i < 5; i++) { bool on = i == p.Tier; float s = on ? 58 : 38; if (on) Img(c, Art.Hex("#fff1c9"), (i - 2) * 64, -56, 64, 64, 32, TC); var ic = Icon(c, "cup" + i, (i - 2) * 64, -(88 - s / 2), s, s, TC); if (i > p.Tier) ic.color = new Color(.25f, .15f, .2f, .28f); if (p.Cups[i] > 0) { var n = Img(c, Red, (i - 2) * 64 + 24, -52, 26, 20, 10, TC); Txt(n.transform, "x" + p.Cups[i], 12, 0, 0, 26, 20, Mid, TextAnchor.MiddleCenter, true, Color.white); } }
            int left = p.WeekLeft(today); Txt(c, left <= 1 ? L.T("Bu hafta yarın bitiyor", "This week ends tomorrow") : L.T($"{left} gün kaldı", $"{left} days left"), 14, 0, -124, 330, 22, TC, TextAnchor.MiddleCenter, false, Teal);
            var pts = p.Table(today); var o = Order(pts); float y = -150; var icn = FaceIcons; var nm = FaceNames; for (int i = 0; i < 6; i++)
            {
                int k = o[i]; bool me = k == 0; var r = Img(c, me ? Art.Hex("#ffe08a") : i < 2 ? Art.Hex("#dff5dc") : Art.Hex("#f4ead4"), 0, y, 330, 44, 16, TC).rectTransform; Txt(r, (i + 1) + ".", 19, 12, 0, 30, 36, ML, TextAnchor.MiddleLeft, true, i < 2 ? Green : Ink); Icon(r, icn[k], 46, 0, 38, 38, ML); Txt(r, nm[k], 18, 94, 0, 130, 34, ML, TextAnchor.MiddleLeft); Txt(r, pts[k].ToString(), 20, -16, 0, 60, 34, MR, TextAnchor.MiddleRight, true, me ? Ink : Teal); y -= 48;
                if (i == 1) { Img(c, Green, 0, y - 6, 330, 3, 1.5f, TC); var tg = Img(c, Green, 0, y + 3, 210, 20, 10, TC); Txt(tg.transform, p.Tier < 4 ? L.T("İlk 2 yükselir: ", "Top 2 move up: ") + TierName(p.Tier + 1) : L.T("İlk 2: kupa finali", "Top 2: cup final"), 12, 0, 0, 206, 20, Mid, TextAnchor.MiddleCenter, true, Color.white); y -= 20; }
            }
            bool open = st == CupState.Open, again = ad != null; string t = st == CupState.Won ? L.T("Kupa bu hafta senin!", "The cup is yours this week!") : open ? L.T("Kupa finaline çık!", "Play the cup final!") : again ? L.T("Bir hak daha", "One more try") : Goal(p, today, st); var bb = Btn(c, open || again ? Gold : Art.Hex("#ece2cd"), open || again ? Art.Hex("#b87413") : Sand, 0, 62, 326, 58, BC, 20, () => { if (open) { ClosePop(); cup(); } else if (again) { ClosePop(); ad(); } }, out var q); bb.GetComponent<Button>().interactable = open || again; Icon(q, st == CupState.Won ? "cup" + p.Tier : "cup" + p.Tier, 8, 0, 46, 46, ML); Txt(q, t, t.Length > 20 ? 17 : 21, 22, 0, 250, 44, Mid, TextAnchor.MiddleCenter); if (again) Film(q, 280, 26);
            Btn(c, Cream, Cream, 0, 12, 200, 44, BC, 14, ClosePop, out var x); Txt(x, L.T("Kapat", "Close"), 19, 0, 0, 200, 38, Mid, TextAnchor.MiddleCenter);
        }
        /// <summary>Hafta bitti: sıra, ödül ve varsa yeni lig.</summary>
        public void WeekPop(WeekReport w, Action ok)
        {
            var c = Pop(w.Promoted ? 440 : 372, w.Promoted ? L.T("Lig atladın!", "You moved up!") : L.T("Hafta bitti!", "Week complete!")); if (w.Promoted) { Icon(c, "cup" + w.Tier, -88, -72, 84, 84, TC); Txt(c, "›", 54, 0, -80, 40, 70, TC, TextAnchor.MiddleCenter, true, Green); var b = Icon(c, "cup" + (w.Tier + 1), 76, -56, 116, 116, TC); _gift.Add(b.rectTransform); Txt(c, LeagueName(w.Tier + 1), 23, 0, -180, 330, 32, TC, TextAnchor.MiddleCenter, true, Purple); } else { Icon(c, "cup" + w.Tier, 0, -58, 104, 104, TC); }
            float y = w.Promoted ? -218 : -170; Txt(c, w.Rank == 1 ? L.T("Haftayı birinci bitirdin!", "You finished the week first!") : L.T($"Haftayı {w.Rank}. bitirdin", $"You finished number {w.Rank}"), 18, 0, y, 330, 28, TC, TextAnchor.MiddleCenter); var pr = Img(c, Art.Hex("#fff1c9"), 0, y - 36, w.Promoted ? 220 : 150, 50, 25, TC).rectTransform; Icon(pr, "coin", 14, 0, 36, 36, ML); Txt(pr, "+" + Num(w.Coins), 22, 56, 0, 80, 40, ML, TextAnchor.MiddleLeft); if (w.Promoted) { Icon(pr, "treat", -52, 0, 38, 38, MR); Txt(pr, "+1", 22, -14, 0, 40, 40, MR, TextAnchor.MiddleRight); }
            if (!w.Promoted) Txt(c, L.T("Yeni hafta, yeni şans!", "New week, new chance!"), 15, 0, y - 90, 330, 24, TC, TextAnchor.MiddleCenter, false, Teal); Btn(c, Green, Art.Hex("#1d6337"), 0, 22, 240, 58, BC, 20, () => { ClosePop(); ok?.Invoke(); }, out var g); Txt(g, L.T("Süper!", "Awesome!"), 23, 0, 0, 230, 48, Mid, TextAnchor.MiddleCenter, true, Color.white); _giftT = 0; TickPop(0); if (w.Promoted) for (int k = 0; k < 4; k++) Burst(k);
        }
        /// <summary>Kupa yolu: üç rakip, geçilenler işaretli, sıradaki büyük.</summary>
        public void CupRoad(Progress p, Scene[] plan, Action go, Action later)
        {
            Clear(_panel); Show(_panel, true); DropCard(); _dim.color = new Color(.05f, .1f, .25f, .72f); var c = Img(_panel, Purple, 0, 26, 372, 430, 30, Mid).rectTransform; c.GetComponent<Image>().raycastTarget = true; Icon(c, "cup" + p.Tier, 0, 46, 108, 108, TC); string nm = CupName(p.Tier) + L.T(" finali", " final"); Txt(c, nm, nm.Length > 22 ? 22 : 27, 0, -68, 350, 36, TC, TextAnchor.MiddleCenter, true, Gold);
            Img(c, new Color(1, 1, 1, .25f), 0, -176, 250, 8, 4, TC); for (int i = 0; i < 3; i++)
            {
                bool done = i < p.CupRound, now = i == p.CupRound; float s = now ? 104 : 78, x = (i - 1) * 118; var f = Img(c, done ? Art.Hex("#a9dfae") : now ? Gold : new Color(1, 1, 1, .28f), x, -180 + s / 2, s, s, s / 2, TC); var im = Icon(f.transform, "face_" + Cards.Model[(int)p.CupFoe(i)], 0, 0, s * .88f, s * .88f, Mid); if (!now) im.color = new Color(1, 1, 1, done ? .5f : .8f); if (done) { var ok = Img(f.transform, Green, 0, 0, 38, 38, 19, Mid); Icon(ok.transform, "star", 0, 0, 28, 28, Mid); } Txt(c, i == 2 ? L.T("Final", "Final") : L.T($"{i + 1}. maç", $"Match {i + 1}"), 14, x, -238, 110, 22, TC, TextAnchor.MiddleCenter, true, now ? Gold : new Color(1, 1, 1, .8f));
            }
            Txt(c, SceneNames(plan), 15, 0, -262, 350, 22, TC, TextAnchor.MiddleCenter, false, Color.white); var pr = Img(c, new Color(1, 1, 1, .16f), 0, -290, 230, 44, 22, TC).rectTransform; Icon(pr, "coin", 16, 0, 32, 32, ML); Txt(pr, "+" + Num(p.CupPrize), 19, 54, 0, 80, 36, ML, TextAnchor.MiddleLeft, true, Color.white); Icon(pr, "treat", -50, 0, 34, 34, MR); Txt(pr, "+2", 19, -16, 0, 40, 36, MR, TextAnchor.MiddleRight, true, Color.white);
            Btn(c, Gold, Art.Hex("#b87413"), 0, 20, 250, 64, BC, 22, go, out var g); Txt(g, L.T("Maça çık!", "Start the match!"), 23, 0, 0, 240, 50, Mid, TextAnchor.MiddleCenter); if (later != null) { Btn(_panel, Cream, Sand, 0, -216, 150, 44, Mid, 16, later, out var l); Txt(l, L.T("Sonra", "Later"), 17, 0, 0, 140, 36, Mid, TextAnchor.MiddleCenter, false, Teal); }
        }
        /// <summary>Kupa maçı kaybedildi: tur korunur.</summary>
        public void CupLost(Progress p, int gap, Action ad, Action ok)
        {
            Clear(_panel); Show(_panel, true); _dim.color = Dim; var c = Img(_panel, Cream, 0, 0, 350, ad != null ? 360 : 290, 28, Mid).rectTransform; c.GetComponent<Image>().raycastTarget = true; Txt(c, gap < 6 ? L.T("Çok az kaldı!", "So close!") : L.T("Bu sefer olmadı", "Not this time"), 27, 0, -18, 330, 36, TC, TextAnchor.MiddleCenter); Icon(c, "face_" + Cards.Model[(int)p.CupFoe(p.CupRound)], 0, -60, 92, 92, TC); Wrap(Txt(c, L.T("Turun duruyor: yarın bu maçtan devam et", "Your round is saved: pick up here tomorrow"), 16, 0, -158, 300, 44, TC, TextAnchor.UpperCenter, false, Teal));
            if (ad != null) { Btn(c, Gold, Art.Hex("#b87413"), 0, 82, 290, 60, BC, 20, ad, out var a); Txt(a, L.T("Bir hak daha", "One more try"), 21, 16, 0, 250, 48, Mid, TextAnchor.MiddleCenter); Film(a, 16, 30); } Btn(c, ad != null ? Cream : Green, ad != null ? Cream : Art.Hex("#1d6337"), 0, 18, 220, 52, BC, 18, ok, out var g); Txt(g, L.T("Yarın gelirim", "See you tomorrow"), 18, 0, 0, 220, 44, Mid, TextAnchor.MiddleCenter, true, ad != null ? Teal : Color.white);
        }
        /// <summary>Kupa sahile dikildi.</summary>
        public void CupWon(Progress p, int coins, Action ok)
        {
            DropCard(); Clear(_panel); Show(_panel, true); Show(_safe, false); Show(_world, true); Hand(null); EggTag(null, null); _dim.color = new Color(0, 0, 0, 0); var b = Img(_panel, Purple, 0, -84, 372, 96, 26, TC).rectTransform; Txt(b, CupName(p.Tier), 32, 0, -8, 360, 44, TC, TextAnchor.MiddleCenter, true, Gold); Txt(b, L.T("artık senin!", "is all yours!"), 20, 0, 10, 360, 28, BC, TextAnchor.MiddleCenter, true, Color.white);
            var c = Img(_panel, Cream, 0, 30, 360, 196, 28, BC).rectTransform; c.GetComponent<Image>().raycastTarget = true; var pr = Img(c, Art.Hex("#fff1c9"), 0, -16, 260, 56, 28, TC).rectTransform; Icon(pr, "coin", 16, 0, 40, 40, ML); Txt(pr, "+" + Num(coins), 23, 62, 0, 90, 44, ML, TextAnchor.MiddleLeft); Icon(pr, "treat", -58, 0, 42, 42, MR); Txt(pr, "+2", 23, -18, 0, 40, 44, MR, TextAnchor.MiddleRight); bool first = p.Cups[p.Tier] == 1; if (first) { var nt = Img(c, Art.Hex("#efe6ff"), 0, -78, 300, 34, 17, TC).rectTransform; Icon(nt, "knife", 10, 0, 28, 28, ML); Txt(nt, L.T("Bıçağına yeni iz geldi!", "New trail for your knife!"), 15, 14, 0, 250, 30, Mid, TextAnchor.MiddleCenter, true, Purple); } else Txt(c, p.Tier < 4 ? L.T("Gelecek hafta: ", "Next week: ") + LeagueName(p.Tier + 1) : L.T("Ligin en büyüğü sensin!", "You rule the league!"), 16, 0, -80, 340, 26, TC, TextAnchor.MiddleCenter, false, Teal); Btn(c, Green, Art.Hex("#1d6337"), 0, 16, 260, 60, BC, 20, ok, out var g); Txt(g, L.T("Süper!", "Awesome!"), 25, 0, 0, 240, 50, Mid, TextAnchor.MiddleCenter, true, Color.white);
        }

        // ---------- dostlar ----------
        public void HideBars() => Show(_safe, false);
        private int _petSel;
        public static string WearName(int w) => new[] { L.T("Kendi hâli", "Just me"), L.T("Parti şapkası", "Party hat"), L.T("Güneş gözlüğü", "Sunglasses"), L.T("Süper pelerin", "Super cape") }[w];
        /// <summary>Sekiz dost: seç, mama ver, kostüm giydir.</summary>
        public void Pets(Progress p, Action<int> feed, Action<int> wear)
        {
            if (!p.HasPet(_petSel)) for (int i = 0; i < Progress.PetCount; i++) if (p.HasPet(i)) { _petSel = i; break; } const float H = 540; var c = Pop(H, L.T("Dostların", "Your friends")); Fit(c, H); var tr = Img(c, Art.Hex("#ffe0ee"), -14, -14, 70, 34, 17, TR).rectTransform; Icon(tr, "treat", 5, 0, 28, 28, ML); Txt(tr, p.Treats.ToString(), 18, -12, 0, 30, 30, MR, TextAnchor.MiddleRight);
            for (int i = 0; i < Progress.PetCount; i++) { int k = i; bool on = p.HasPet(i), sel = i == _petSel; int s = p.PetStage(i); var e = Btn(c, sel ? Art.Hex("#cdeffb") : on ? Color.white : Art.Hex("#ece2cd"), sel ? Teal : Sand, (i % 4 - 1.5f) * 84, -62 - i / 4 * 98, 78, 90, TC, 18, () => { if (!on) return; _petSel = k; Pets(p, feed, wear); }, out var q); float z = s == 3 ? 62 : s == 2 ? 54 : 46; var im = Icon(q, on ? "pet" + i : "egg", 0, 8, z, z, Mid); if (!on) im.color = new Color(.2f, .12f, .2f, .25f); if (on) for (int j = 0; j < 3; j++) { var st = Icon(q, "star", (j - 1) * 18, 4, 17, 17, BC); if (j >= s) st.color = new Color(.2f, .1f, .15f, .22f); } }
            int n = _petSel, sg = p.PetStage(n); var d = Img(c, Art.Hex("#fff1c9"), 0, -262, 336, 128, 22, TC).rectTransform; Icon(d, "pet" + n, 10, 12, 82, 82, ML); Txt(d, PetName(n), 21, 102, -10, 220, 28, TL, TextAnchor.MiddleLeft); Wrap(Txt(d, PetPower(n, sg), 14, 102, -40, 222, 38, TL, TextAnchor.UpperLeft, false, Teal)); int need = Progress.StageAt[Mathf.Min(2, sg)], was = Progress.StageAt[Mathf.Max(0, sg - 1)]; if (sg < 3) { var bar = Img(d, Color.white, 102, 18, 150, 14, 7, BL); Img(bar.transform, Green, 0, 0, Mathf.Max(14, 150f * (p.Fed[n] - was) / (need - was)), 14, 7, ML); Txt(d, (p.Fed[n] - was) + "/" + (need - was), 15, 262, 13, 60, 24, BL, TextAnchor.MiddleLeft); } else Txt(d, L.T("Kocaman oldu!", "All grown up!"), 16, 102, 12, 220, 26, BL, TextAnchor.MiddleLeft, true, Green);
            bool can = p.Treats > 0 && sg < 3; var fb = Btn(c, can ? Green : Art.Hex("#ece2cd"), can ? Art.Hex("#1d6337") : Sand, -86, 66, 160, 58, BC, 18, () => feed(n), out var fq); fb.GetComponent<Button>().interactable = can; Icon(fq, "treat", 10, 0, 40, 40, ML); Txt(fq, L.T("Mama ver", "Feed"), 18, 18, 0, 110, 40, Mid, TextAnchor.MiddleCenter, true, can ? Color.white : Ink);
            bool own = p.WearMax > 1; Btn(c, own ? Purple : Art.Hex("#ece2cd"), own ? Art.Hex("#46278f") : Sand, 86, 66, 160, 58, BC, 18, () => wear(n), out var wq); Icon(wq, "petwear", 8, 0, 42, 42, ML); Txt(wq, L.T("Kostüm", "Outfit"), 17, 18, 0, 110, 40, Mid, TextAnchor.MiddleCenter, true, own ? Color.white : Ink); if (p.Treats == 0 && sg < 3) Txt(c, L.T("Mama, kupa ve lig ödülünden gelir", "Treats come from cup and league prizes"), 13, 0, 128, 336, 20, BC, TextAnchor.MiddleCenter, false, Teal);
            Btn(c, Cream, Cream, 0, 14, 200, 44, BC, 14, ClosePop, out var x); Txt(x, L.T("Kapat", "Close"), 19, 0, 0, 200, 38, Mid, TextAnchor.MiddleCenter);
        }

        // ---------- gece bölümü: ekran kararır, yalnız meyvenin çevresi aydınlık ----------
        private RawImage _dark; private float _darkA;
        private void TickDark(DaySim s, Kitchen k, float dt)
        {
            bool on = s.Staged && !s.Over && s.SceneAt >= 0 && s.Now.Var == Variant.Night && s.Mini == null && !PanelOpen; _darkA = Mathf.MoveTowards(_darkA, on ? 1 : 0, dt * 2.2f); if (_darkA <= 0) { if (_dark) Show(_dark.rectTransform, false); return; }
            if (!_dark) { _dark = Icon(_world, "dark", 0, 0, 100, 100, Mid); _dark.rectTransform.SetAsFirstSibling(); } Show(_dark.rectTransform, true); var c = k.FruitOnScreen(); _dark.rectTransform.anchoredPosition = Local(new Vector2(c.x, c.y)); float z = Mathf.Max(Screen.height, Screen.width) / Unit * 2.4f; _dark.rectTransform.sizeDelta = new Vector2(z, z); _dark.color = new Color(1, 1, 1, _darkA);
        }
    }
}
