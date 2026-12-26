using System;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DevMutfak.Game
{
    /// <summary>Arayüzün özel gün parçası: hedef çubuğu, kalan hak, sonuç; ayrıca meyve seçimi ve bıçak seçimi.</summary>
    public sealed partial class Hud
    {
        // ---------- günün meyveleri: istediğine dokun, sıradaki o gelsin ----------
        public Action<int> OnPick; private readonly RectTransform[] _pick = new RectTransform[3]; private readonly RawImage[] _pickI = new RawImage[3]; private readonly Image[] _pickB = new Image[3]; private int[] _pickF;
        private void Pick(DaySim s, bool on)
        {
            for (int i = 0; i < 3; i++)
            {
                bool v = on && i < s.Foods.Length; if (v && _pick[i] == null) { int k = i; _pick[i] = Btn(_safe, Cream, Sand, 10, -92 - i * 62, 56, 56, TL, 18, () => { if (_pickF != null && k < _pickF.Length) OnPick?.Invoke(_pickF[k]); }, out var c); _pickB[i] = c.GetComponent<Image>(); _pickI[i] = Icon(c, "food0", 0, 0, 44, 44, Mid); }
                if (_pick[i] == null) continue; Show(_pick[i], v); if (!v) continue; bool next = s.NextFood == s.Foods[i]; _pickI[i].texture = Tex("food" + s.Foods[i]); _pickB[i].color = next ? Gold : Cream; _pick[i].localScale = Vector3.one * Mathf.Lerp(_pick[i].localScale.x, next ? 1.1f : .94f, .2f);
            }
            _pickF = s.Foods;
        }
        /// <summary>Seçim düğmesinin ekrandaki yeri; yoksa null.</summary>
        public Vector2? PickPx(int food) { int i = _pickF == null ? -1 : Array.IndexOf(_pickF, food); if (i < 0 || !_pick[0] || !_pick[0].gameObject.activeSelf) return null; var a = Screen.safeArea; return new Vector2(a.xMin + 40 * Unit, a.yMax - (120 + 62 * i) * Unit); }
        private bool Picking => _safe.gameObject.activeSelf && _pick[0] && _pick[0].gameObject.activeSelf;
        /// <summary>Kesik bu düğmelerin üstünden de başlayabilir.</summary>
        public bool OverPick(Vector2 p) { if (!Picking || _pickF == null) return false; var a = Screen.safeArea; float x = (p.x - a.xMin) / Unit, y = (a.yMax - p.y) / Unit; return x < 72 && y > 88 && y < 92 + 62 * _pickF.Length; }
        private Transform _bladeBox;
        public static string BladeIcon(Blade b) => new[] { "knife", "chain", "boomerang", "magnet" }[(int)b];
        public static string BladeName(Blade b) => new[] { L.T("Düz bıçak", "Plain knife"), L.T("Zincir bıçak", "Chain knife"), L.T("Bumerang bıçak", "Boomerang knife"), L.T("Mıknatıs bıçak", "Magnet knife") }[(int)b];
        public static string BladeText(Blade b) => new[] { "", L.T("Kısa çizgi bile boydan keser", "Even a short line cuts all the way"), L.T("Geri döner, bir daha su sıçratır", "Comes back for a second splash"), L.T("Parçalar kazana uçar", "Pieces fly to the pot") }[(int)b];
        /// <summary>Güç ekranının üstünde bıçak sırası; kazanılmayan soluk durur.</summary>
        public void Blades(Progress p, Action<Blade> pick)
        {
            if (_bladeBox) UnityEngine.Object.Destroy(_bladeBox.gameObject); var box = Pill(_panel, 0, 306, 286, 66, Mid); _bladeBox = box.parent;
            for (int i = 0; i < 4; i++) { var b = (Blade)i; bool has = p.HasBlade(b), on = p.Blade == b; Btn(box, on ? Gold : Color.white, on ? Art.Hex("#b87413") : Sand, (i - 1.5f) * 68, 0, 58, 52, Mid, 16, () => { if (has) pick(b); }, out var c); var ic = Icon(c, BladeIcon(b), 0, 0, 40, 40, Mid); if (!has) ic.color = new Color(.25f, .15f, .2f, .28f); }
        }

        // ---------- özel gün ----------
        private RectTransform _sp, _spFill, _spTime; private Text _spN; private RawImage _spI; private readonly RawImage[] _spStar = new RawImage[3]; private readonly RawImage[] _spLife = new RawImage[6]; private float _spK = 1; private int _spMedal, _spLast; private const float SpW = 268;
        public static string SpecialIcon(Special s) => new[] { "food0", "serve", "knife", "cook", "face_rival" }[(int)s];
        public static string SpecialName(Special s) => new[] { L.T("Dev Meyve", "Giant Fruit"), L.T("Fırlat!", "Fling it!"), L.T("Az Kes, Çok Böl", "Few Cuts"), L.T("Kazan Dansı", "Pot Dance"), L.T("Dev Rakip", "Giant Rival") }[(int)s];
        public static string SpecialText(Special s) => new[] { L.T("Kat kat soy, hazineye in!", "Peel it down to the treasure!"), L.T("Bardağı uzaktaki misafire fırlat", "Fling cups to faraway guests"), L.T("Az kesikle herkese dilim çıkar", "A slice for everyone, few cuts"), L.T("Halka kazana değince dokun", "Tap when the ring hits the pot"), L.T("Attığı meyveleri kesip geri yolla", "Slice his fruit right back at him") }[(int)s];
        public void OpenSpecial(SpecialSim s, string foe)
        {
            foreach (var t in _tags) UnityEngine.Object.Destroy(t.R.gameObject); _tags.Clear(); HidePanel(); Show(_safe, false); Show(_world, true); Hand(null); Show(_guide, false); Show(_bubble, false); foreach (var b in _bub.Values) b.R.gameObject.SetActive(false); if (_sp) UnityEngine.Object.Destroy(_sp.gameObject); _sp = Full("ozel", _root); _sp.SetSiblingIndex(_panel.GetSiblingIndex()); _sp.offsetMin = _safe.offsetMin; _sp.offsetMax = _safe.offsetMax; _sp.anchorMin = _safe.anchorMin; _sp.anchorMax = _safe.anchorMax; _spMedal = 0; _spLast = -1;
            var p = Pill(_sp, 10, -8, 310, 58, TL); bool boss = s.Kind == Special.Boss; var tr = Img(p, Art.Hex("#ecdcbc"), 14, -16, SpW, 16, 8, TL); _spFill = Img(tr.transform, boss ? Purple : Green, 0, 0, 16, 16, 8, BL).rectTransform;
            for (int i = 0; i < 3; i++) { _spStar[i] = null; if (boss) continue; float x = SpW * (i + 1) / 3.12f; _spStar[i] = Icon(p, "star", 14 + x, -24, 30, 30, TL); _spStar[i].rectTransform.pivot = Mid; } if (boss) { var f = Icon(p, foe, 14 + SpW, -24, 46, 46, TL); f.rectTransform.pivot = Mid; }
            var tm = Img(p, Art.Hex("#ecdcbc"), 14, 9, SpW, 7, 3.5f, BL); _spTime = Img(tm.transform, Teal, 0, 0, SpW, 7, 3.5f, BL).rectTransform; Show(tm.rectTransform, s.TotalTime > 0 && !boss);
            Btn(_sp, Cream, Sand, -10, -8, 46, 46, TR, 15, () => OnPause?.Invoke(), out var pb); foreach (int k in new[] { -1, 0, 1 }) Img(pb, Ink, 0, k * 8, 22, 3.5f, 1.7f, Mid);
            _spN = null; if (s.Kind == Special.Throw || s.Kind == Special.FewCuts) { var q = Pill(_sp, 0, 26, 128, 60, BC); _spI = Icon(q, SpecialIcon(s.Kind), -28, 0, 44, 44, Mid); _spN = Txt(q, "", 34, 28, 1, 64, 50, Mid, TextAnchor.MiddleCenter); }
            for (int i = 0; i < 6; i++) { _spLife[i] = null; if (i < s.Hearts) _spLife[i] = Icon(_sp, "heart", 14 + i * 34, -76, 32, 32, TL); }
        }
        /// <summary>Yıldızlar çubukta eşit aralıklı durur; dolum eşikler arasında orantılanır.</summary>
        private static float Fill(SpecialSim s) { float v = s.Score + (s.Kind == Special.Giant && !s.Core ? 1 - (float)(s.Hp / s.LayerHp) : 0), a = 0; for (int i = 0; i < 3; i++) { float b = s.Medals[i]; if (v < b) return (i + (v - a) / (b - a)) / 3.12f; a = b; } return 1; }
        public void TickSpecial(float dt, SpecialSim s)
        {
            Common(dt); if (s == null || !_sp) return; bool boss = s.Kind == Special.Boss; float full = boss ? s.BossHp / (float)s.BossMax : Fill(s); _spFill.sizeDelta = new Vector2(Mathf.Lerp(_spFill.sizeDelta.x, Mathf.Max(16, SpW * full), Mathf.Min(1, dt * 9)), 16);
            if (s.TotalTime > 0) _spTime.sizeDelta = new Vector2(Mathf.Max(7, SpW * (float)(s.TimeLeft / s.TotalTime)), 7); if (s.Medal != _spMedal) { _spMedal = s.Medal; _spK = 1.8f; } _spK = Mathf.Lerp(_spK, 1, Mathf.Min(1, dt * 5));
            for (int i = 0; i < 3; i++) if (_spStar[i]) { bool on = i < s.Medal; _spStar[i].color = on ? Color.white : new Color(.35f, .22f, .2f, .5f); _spStar[i].rectTransform.localScale = Vector3.one * (on && i == s.Medal - 1 ? _spK : 1); } for (int i = 0; i < 6; i++) if (_spLife[i]) _spLife[i].color = i < s.Hearts ? Color.white : new Color(.2f, .1f, .1f, .35f);
            if (_spN) { int n = s.Kind == Special.Throw ? s.Glasses : s.CutsLeft; if (n != _spLast) { _spLast = n; _spN.text = n.ToString(); _spN.color = n <= 1 ? Red : Ink; } }
        }
        /// <summary>Ekranda kesilecek yönü gösteren kesikli çizgi.</summary>
        public void GuideAt(Vector2 at, float angle, float half) { Show(_guide, half > 0); if (half <= 0) return; _guide.anchoredPosition = Local(at); _guide.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg); float w = half * 2 / Unit / 12, r = Time.unscaledTime * 2 % 1; for (int i = 0; i < 12; i++) { _dash[i].rectTransform.anchoredPosition = new Vector2((i - 5.5f) * w, 0); _dash[i].rectTransform.sizeDelta = new Vector2(w * .62f, 8 + 5 * Mathf.Max(0, 1 - Mathf.Abs(i / 12f - r) * 5)); } }
        public static string PrizeIcon(int z) => z == 0 ? "coin" : z == 1 ? "rage" : z == 2 ? "bell" : "shelf"; public static string PrizeName(int z) => z == 0 ? L.T("Jeton yağmuru", "Coin shower") : z == 1 ? L.T("2 çılgın bıçak", "2 frenzy knives") : z == 3 ? L.T("Devin bir eşyası", "A giant's keepsake") : L.T("2 dev zili", "2 giant bells");
        public void CloseSpecial() { if (_sp) UnityEngine.Object.Destroy(_sp.gameObject); _sp = null; Show(_guide, false); }
        public void SpecialResult(SpecialSim s, int coins, Blade? blade, bool again, Action go, Action retry, int gift = -1)
        {
            Clear(_panel); Show(_panel, true); DropCard(); Hand(null); Show(_guide, false); _dim.color = new Color(.05f, .1f, .2f, .5f); int m = s.Medal; bool b = blade != null, gf = gift >= 0; var c = Img(_panel, Cream, 0, 0, 342, b || gf ? 470 : 360, 30, Mid).rectTransform; c.GetComponent<Image>().raycastTarget = true;
            Txt(c, m == 3 ? L.T("Muhteşem!", "Amazing!") : m == 2 ? L.T("Harika!", "Great!") : m == 1 ? L.T("Güzel!", "Nice!") : L.T("Az kaldı!", "Almost!"), 38, 0, -14, 320, 50, TC, TextAnchor.MiddleCenter, true, m > 0 ? Ink : Purple);
            for (int i = 0; i < 3; i++) { var st = Icon(c, "medal", (i - 1) * 92, i == 1 ? -66 : -78, 86, 86, TC); if (i >= m) st.color = new Color(.3f, .2f, .2f, .22f); } var cp = Pill(c, 0, -172, 150, 44, TC); Icon(cp, "coin", 12, 0, 30, 30, ML); Txt(cp, "+" + Num(coins), 23, 14, 0, 100, 36, Mid, TextAnchor.MiddleCenter);
            if (gf) { var gx = Img(c, Purple, 0, -228, 310, 96, 22, TC).rectTransform; Icon(gx, PrizeIcon(gift), 14, 0, 70, 70, ML); Txt(gx, L.T("Günün ödülü!", "Today's prize!"), 17, 96, -16, 206, 24, TL, TextAnchor.MiddleLeft, true, Gold); Txt(gx, PrizeName(gift), 21, 96, -44, 210, 30, TL, TextAnchor.MiddleLeft, true, Color.white); }
            if (b) { var bl = blade.Value; var bx = Img(c, Purple, 0, -228, 310, 96, 22, TC).rectTransform; Icon(bx, BladeIcon(bl), 14, 0, 70, 70, ML); Txt(bx, L.T("Yeni bıçak!", "New knife!"), 15, 96, -8, 206, 20, TL, TextAnchor.MiddleLeft, true, Gold); Txt(bx, BladeName(bl), 21, 96, -29, 210, 28, TL, TextAnchor.MiddleLeft, true, Color.white); var t = Txt(bx, BladeText(bl), 14, 96, -57, 206, 34, TL, TextAnchor.UpperLeft, false, Color.white); t.horizontalOverflow = HorizontalWrapMode.Wrap; }
            Btn(c, Red, Art.Hex("#a42a23"), 0, again ? 70 : 32, 300, 62, BC, 20, go, out var g); Txt(g, L.T("Devam", "Continue"), 26, 0, 1, 280, 50, Mid, TextAnchor.MiddleCenter, true, Color.white);
            if (again) { Btn(c, Cream, Gold, 0, 18, 220, 42, BC, 16, retry, out var r); Txt(r, L.T("Bir daha oyna", "Play again"), 17, 12, 0, 190, 34, Mid, TextAnchor.MiddleCenter, true, Art.Hex("#b87413")); Film(r, 14, 24); }
        }
    }
}
