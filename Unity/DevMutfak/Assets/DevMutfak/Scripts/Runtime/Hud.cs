using System;
using System.Collections.Generic;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DevMutfak.Game
{
    /// <summary>Arayüz (uGUI, koddan). 390 birim genişlik; güvenli alan içinde kalır.</summary>
    public sealed partial class Hud
    {
        public static readonly Color Ink = Art.Hex("#40272c"), Cream = Art.Hex("#fffaf0"), Red = Art.Hex("#e4473c"), Gold = Art.Hex("#f8c044"), Teal = Art.Hex("#1f7a80"), Green = Art.Hex("#2f9152"), Sand = Art.Hex("#e6d3b1");
        private readonly RectTransform _root, _world, _safe; private readonly Canvas _canvas; private readonly Font _display, _body; private static Sprite _round; private static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        private const float Track = 146; public static readonly Color Purple = Art.Hex("#6b3fd1"); private readonly RectTransform[] _lane = new RectTransform[2]; private readonly Text[] _laneN = new Text[2]; private readonly RectTransform _flagT, _bubble; private readonly Text _bubbleT; private float _bubbleA; private readonly RectTransform[] _face = new RectTransform[2]; private readonly RectTransform _mad, _count, _x2; private readonly Text _countT, _madT; private string _later; private float _laterT; private int _countN; private float _countK = 1; private readonly float[] _laneK = { 1, 1 }; private readonly int[] _laneV = new int[2];
        public float Unit => _canvas.scaleFactor > 0 ? _canvas.scaleFactor : 1;

        private readonly Text _day, _coins, _say; private readonly RectTransform _sayBox, _fz, _next, _panel, _guide; private readonly Image[] _dash = new Image[12]; private readonly RawImage _nextIcon; private readonly RectTransform[] _tool = new RectTransform[3]; private readonly Text[] _toolN = new Text[3]; private readonly Image[] _toolB = new Image[3]; private readonly Image _fzFill; private readonly RectTransform _paused, _sun; private readonly Image _sunImg, _sayImg; private float _sayT, _coinK = 1; private int _shownCoins = -1;
        private sealed class Bubble { public RectTransform R, Fill; public RawImage Icon; public Image Bar, Back; public Text N; public bool Used; public readonly RawImage[] Ex = new RawImage[2]; } private readonly Dictionary<int, Bubble> _bub = new Dictionary<int, Bubble>(); private readonly Stack<Bubble> _freeB = new Stack<Bubble>(); private readonly List<int> _drop = new List<int>();
        private sealed class Tag { public RectTransform R; public Text T; public float Age, Life; public Vector2 At; } private readonly List<Tag> _tags = new List<Tag>(); private readonly RectTransform[] _slash = new RectTransform[8]; private readonly float[] _slashT = new float[8]; private int _si;
        public Action OnFeast, OnRage, OnBell, OnPause; public Action<Station> OnBuy; public Action OnGo, OnRetry; public bool PanelOpen => _panel.gameObject.activeSelf;

        public Hud(Transform host)
        {
            _display = Resources.Load<Font>("fonts/DM-Display"); _body = Resources.Load<Font>("fonts/DM-Body");
            var g = new GameObject("Arayuz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); g.transform.SetParent(host, false); _canvas = g.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; var cs = g.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(390, 760); cs.matchWidthOrHeight = Screen.width / (float)Screen.height > .6f ? 1 : 0;
            if (!UnityEngine.Object.FindObjectOfType<EventSystem>()) { var es = new GameObject("Olaylar", typeof(EventSystem), typeof(StandaloneInputModule)); es.transform.SetParent(host, false); }
            _root = (RectTransform)g.transform; _world = Full("dunya", _root); _safe = Full("guvenli", _root); Safe();
            _guide = Box("kilavuz", _world, 0, 0, 0, 0, Mid, Mid); for (int i = 0; i < 12; i++) { _dash[i] = Img(_guide, Art.Hex("#fff27a"), (i - 5.5f) * 23, 0, 14, 7, 3, Mid); }
            for (int i = 0; i < 8; i++) { _slash[i] = Img(_world, Color.white, 0, 0, 10, 10, 4, Mid).rectTransform; _slash[i].gameObject.SetActive(false); _slashT[i] = 9; }
            // üst
            // yarış: biz ve rakip, tek bakışta kim önde
            var p = Pill(_safe, 10, -8, 232, 60, TL); for (int k = 0; k < 2; k++) { var fi = Icon(p, k == 0 ? "face_hero" : "face_rival", 18.5f, -16.5f - k * 27, 27, 27, TL); if (k == 1) _foeI = fi; else _heroI = fi; fi.rectTransform.pivot = Mid; _face[k] = fi.rectTransform; var tr = Img(p, Art.Hex("#ecdcbc"), 37, -10 - k * 27, Track, 13, 6.5f, TL); _lane[k] = Img(tr.transform, k == 0 ? Green : Purple, 0, 0, 0, 13, 6.5f, BL).rectTransform; _laneN[k] = Txt(p, "0", 21, -9, -3 - k * 27, 50, 27, TR, TextAnchor.MiddleRight, true, k == 0 ? Green : Purple); }
            _flagT = Img(p, Ink, 0, -6, 3, 48, 1.5f, TL).rectTransform; p = Pill(_safe, 249, -8, 82, 34, TL); Icon(p, "coin", 5, 0, 25, 25, ML); _coins = Txt(p, "0", 17, 34, 0, 46, 30, ML, TextAnchor.MiddleLeft); p = Pill(_safe, 249, -46, 82, 22, TL); _day = Txt(p, "", 13, 0, 0, 82, 20, Mid, TextAnchor.MiddleCenter);
            var dt = Pill(_safe, 10, -72, 232, 12, TL); _sunImg = Img(dt, Gold, 3, 0, 226, 6, 3, ML); _sun = _sunImg.rectTransform; // günün kalan süresi
            Btn(_safe, Cream, Sand, -10, -8, 46, 46, TR, 15, () => OnPause?.Invoke(), out var pb); foreach (int k in new[] { -1, 0, 1 }) Img(pb, Ink, 0, k * 8, 22, 3.5f, 1.7f, Mid);
            var mi = Img(_safe, Purple, 0, 26, 300, 50, 25, Mid); _mad = mi.rectTransform; _madI = Icon(_mad, "face_rival", 4, 0, 46, 46, ML); _madT = Txt(_mad, "", 19, 56, 0, 236, 40, ML, TextAnchor.MiddleLeft, true, Color.white); _mad.gameObject.SetActive(false);
            var ci = Img(_safe, Red, -12, -92, 76, 76, 32, TR); _count = ci.rectTransform; Img(_count, Color.white, 0, 0, 64, 64, 32, Mid); _countT = Txt(_count, "", 40, 0, 1, 70, 60, Mid, TextAnchor.MiddleCenter, true, Red); var xi = Img(_count, Gold, 0, -20, 88, 28, 14, BC); _x2 = xi.rectTransform; Txt(_x2, L.T("bardak x2", "cups x2"), 15, 0, 0, 88, 26, Mid, TextAnchor.MiddleCenter); _count.gameObject.SetActive(false);
            _next = Pill(_safe, 10, -90, 58, 66, TL); _nextIcon = Icon(_next, "food0", 0, 7, 44, 44, Mid); Txt(_next, L.T("Sırada", "Next"), 12, 0, 3, 58, 16, BC, TextAnchor.LowerCenter);
            _perkBox = Pill(_safe, 74, -90, 46, 46, TL); _perkI = Icon(_perkBox, "star", 0, 0, 36, 36, Mid); Show((RectTransform)_perkBox.parent, false); var pb2 = Pill(_safe, 74, -140, 46, 46, TL); _perkI2 = Icon(pb2, "star", 0, 0, 36, 36, Mid); Show((RectTransform)pb2.parent, false);
            // bıçak keskinliği
            _fz = Pill(_safe, -10, 40, 30, 150, MR); var ft = Img(_fz, Art.Hex("#d8cdb6"), 0, 10, 14, 104, 7, BC); _fzFill = Img(ft.transform, Teal, 0, 0, 14, 104, 7, BC); Icon(_fz, "knife", 0, -4, 28, 28, TC);
            // altta araçlar
            string[] ti = { "feast", "rage", "bell" }, tn = { L.T("Ziyafet", "Feast"), L.T("Çılgın", "Frenzy"), L.T("Dev zili", "Giant bell") }; Action[] ta = { () => OnFeast?.Invoke(), () => OnRage?.Invoke(), () => OnBell?.Invoke() };
            for (int i = 0; i < 3; i++) { _tool[i] = Btn(_safe, Cream, Sand, 12 + i * 78, -10, 70, 68, BL, 20, ta[i], out var c); _toolB[i] = c.GetComponent<Image>(); Icon(c, ti[i], 0, -5, 40, 40, TC); Txt(c, tn[i], 13, 0, 5, 72, 18, BC, TextAnchor.LowerCenter); var bd = Img(c, Red, 6, 8, 40, 23, 11.5f, TR); _toolN[i] = Txt(bd.transform, "", 13, 0, 0, 40, 23, Mid, TextAnchor.MiddleCenter, true, Color.white); }
            _sayImg = Img(_safe, Teal, 0, 26, 200, 42, 18, Mid); _sayBox = _sayImg.rectTransform; _say = Txt(_sayBox, "", 20, 0, 0, 340, 42, Mid, TextAnchor.MiddleCenter, true, Color.white); _sayBox.gameObject.SetActive(false);
            var bi = Img(_world, Color.white, 0, 0, 120, 38, 16, Mid); _bubble = bi.rectTransform; _bubble.pivot = new Vector2(.35f, 0); var tl = Img(_bubble, Color.white, 34, -5, 14, 14, 2, BL); tl.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); _bubbleT = Txt(_bubble, "", 16, 0, 0, 120, 34, Mid, TextAnchor.MiddleCenter, true, Purple); _bubble.gameObject.SetActive(false);
            _panel = Full("panel", _root); _dim = _panel.gameObject.AddComponent<Image>(); _dim.color = new Color(.05f, .16f, .2f, .74f); _panel.gameObject.SetActive(false);
            _paused = Full("ara", _root); _paused.gameObject.AddComponent<Image>().color = new Color(.05f, .16f, .2f, .74f); Btn(_paused, Red, Art.Hex("#a42a23"), 0, 70, 240, 64, Mid, 20, () => OnPause?.Invoke(), out var rc); Txt(rc, L.T("Devam et", "Resume"), 24, 0, 2, 220, 60, Mid, TextAnchor.MiddleCenter, true, Color.white);
            for (int i = 0; i < 3; i++) { int k = i; Btn(_paused, Cream, Sand, (i - 1) * 84, -14, 78, 74, Mid, 18, () => OnToggle?.Invoke(k), out var tc); _togI[i] = tc.GetComponent<Image>(); Txt(tc, new[] { L.T("Ses", "Sound"), L.T("Müzik", "Music"), L.T("Titreşim", "Haptics") }[i], 14, 0, 12, 78, 20, Mid, TextAnchor.MiddleCenter); _togT[i] = Txt(tc, "", 15, 0, -12, 78, 20, Mid, TextAnchor.MiddleCenter, true, Teal); }
            _test = Txt(_paused, "", 13, 0, -80, 330, 20, Mid, TextAnchor.MiddleCenter, false, new Color(1, 1, 1, .7f)); _paused.gameObject.SetActive(false);
            for (int i = 0; i < _ring.Length; i++) { _ring[i] = Img(_world, new Color(1, .95f, .5f, .5f), 0, 0, 100, 100, 32, Mid); _ring[i].gameObject.SetActive(false); _ringT[i] = 9; }
            for (int i = 0; i < _dot.Length; i++) { _dot[i] = Img(_world, new Color(1, 1, 1, .8f), 0, 0, 14, 14, 7, Mid); _dot[i].gameObject.SetActive(false); _dotT[i] = 9; }
            _hand = Box("el", _world, 0, 0, 84, 84, Mid, new Vector2(.36f, .93f)); var hi = _hand.gameObject.AddComponent<RawImage>(); hi.texture = Tex("hand"); hi.raycastTarget = false; _hand.gameObject.SetActive(false);
        }

        // ---------- yapı taşları ----------
        private static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), TC = new Vector2(.5f, 1), BL = new Vector2(0, 0), BR = new Vector2(1, 0), BC = new Vector2(.5f, 0), ML = new Vector2(0, .5f), MR = new Vector2(1, .5f), Mid = new Vector2(.5f, .5f);
        private static RectTransform Full(string n, Transform p) { var r = (RectTransform)new GameObject(n, typeof(RectTransform)).transform; r.SetParent(p, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        private static RectTransform Box(string n, Transform p, float x, float y, float w, float h, Vector2 a, Vector2 pivot) { var r = (RectTransform)new GameObject(n, typeof(RectTransform)).transform; r.SetParent(p, false); r.anchorMin = r.anchorMax = a; r.pivot = pivot; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
        private static Sprite Round
        {
            get
            {
                if (_round) return _round; const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "round", wrapMode = TextureWrapMode.Clamp }; var c = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)); c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(32 - d)); } t.SetPixels(c); t.Apply(); _round = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31)); return _round;
            }
        }
        private static Image Img(Transform p, Color c, float x, float y, float w, float h, float radius, Vector2 a) { var i = Box("k", p, x, y, w, h, a, a).gameObject.AddComponent<Image>(); i.sprite = Round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 32 / Mathf.Max(1, radius); i.color = c; i.raycastTarget = false; return i; }
        private static RectTransform Pill(Transform p, float x, float y, float w, float h, Vector2 a) { float r = Mathf.Min(18, Mathf.Min(w, h) / 2); var b = Img(p, new Color(.16f, .08f, .05f, .22f), x, y - 3, w, h, r, a); var f = Img(b.transform, Cream, 0, 3, w, h, r, Mid); return f.rectTransform; }
        private RectTransform Btn(Transform p, Color face, Color edge, float x, float y, float w, float h, Vector2 a, float r, Action act, out RectTransform inner)
        {
            var e = Img(p, edge, x, y, w, h, r, a); e.raycastTarget = true; var f = Img(e.transform, face, 0, 2.5f, w, h - 5, r, Mid); inner = f.rectTransform; var b = e.gameObject.AddComponent<Button>(); b.targetGraphic = f; b.onClick.AddListener(() => act()); return e.rectTransform;
        }
        private Text Txt(Transform p, string s, int size, float x, float y, float w, float h, Vector2 a, TextAnchor al, bool bold = true, Color? c = null) { var t = Box("y", p, x, y, w, h, a, a).gameObject.AddComponent<Text>(); t.font = bold ? _display : _body; t.text = s; t.fontSize = size; t.alignment = al; t.color = c ?? Ink; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; return t; }
        private static Texture2D Tex(string n) { if (!Icons.TryGetValue(n, out var t)) Icons[n] = t = Resources.Load<Texture2D>("ui/" + n); return t; }
        private static RawImage Icon(Transform p, string n, float x, float y, float w, float h, Vector2 a) { var i = Box("i", p, x, y, w, h, a, a).gameObject.AddComponent<RawImage>(); i.texture = Tex(n); i.raycastTarget = false; return i; }
        private void Safe() { var s = Screen.safeArea; float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height); if (s.width < 1) return; _safe.anchorMin = new Vector2(s.xMin / w, s.yMin / h); _safe.anchorMax = new Vector2(s.xMax / w, s.yMax / h); }
        private Vector2 Local(Vector2 screen) => new Vector2((screen.x - Screen.width / 2f) / Unit, (screen.y - Screen.height / 2f) / Unit);
        public static string Num(int n) { string d = L.Comma; return n < 10000 ? n.ToString() : n < 1000000 ? (n / 1000f).ToString(n < 100000 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture).Replace(".", d) + (L.Turkish ? "B" : "K") : (n / 1e6f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace(".", d) + "M"; }

        // ---------- oyun içi ----------
        private readonly Image _dim; private static readonly Color Dim = new Color(.05f, .16f, .2f, .74f);
        /// <summary>Rakip konuşur.</summary>
        public bool Quiet; public void Taunt(string t) { if (Quiet) return; _bubbleT.text = t; _bubble.sizeDelta = new Vector2(30 + t.Length * 9.5f, 38); _bubbleA = 1.8f; Show(_bubble, true); }
        // ---------- gün başı: rakip ve iki güç kartı ----------
        public Color BladeTint = Color.white; private string _foe = "face_rival"; private RawImage _heroI, _perkI2, _foeI, _madI, _perkI; private RectTransform _perkBox;
        public void Foe(string face) { _foe = face; _heroI.texture = Tex(Cards.HeroFace); _foeI.texture = _madI.texture = Tex(face); }
        public void PerkIcon(string icon, string two = null) { Show((RectTransform)_perkBox.parent, icon != null); if (icon != null) _perkI.texture = Tex(icon); Show((RectTransform)_perkI2.transform.parent.parent, two != null); if (two != null) _perkI2.texture = Tex(two); }
        public void Choose(string day, string mission, Foe foe, Perk a, Perk b, Action<Perk> pick, string scenes = null)
        {
            Clear(_panel); Show(_panel, true); DropCard(); _dim.color = new Color(.05f, .16f, .2f, .62f); var top = Img(_panel, Purple, 0, 172, 372, 176, 30, Mid).rectTransform; Txt(top, day + " · " + mission, 21, 0, -10, 360, 30, TC, TextAnchor.MiddleCenter, true, Gold); Icon(top, Cards.HeroFace, 22, -14, 92, 92, ML); Icon(top, _foe, -22, -14, 104, 104, MR); Txt(top, "VS", 40, -6, -2, 80, 50, Mid, TextAnchor.MiddleCenter, true, Color.white);
            Txt(top, scenes ?? Cards.Name(foe) + ": " + Cards.Trick(foe), scenes != null && scenes.Length > 44 ? 13 : 16, 0, 7, 366, 24, BC, TextAnchor.LowerCenter, true, Color.white); Txt(_panel, L.T("Gücünü seç", "Pick your power"), 26, 0, 56, 360, 34, Mid, TextAnchor.MiddleCenter, true, Color.white);
            for (int i = 0; i < 2; i++) { var pk = i == 0 ? a : b; var (ic, nm, tx) = Cards.Of(pk); Btn(_panel, Cream, Gold, (i * 2 - 1) * 93, -80, 174, 216, Mid, 26, () => pick(pk), out var c); Icon(c, ic, 0, -16, 92, 92, TC); Txt(c, nm, 20, 0, -114, 170, 28, TC, TextAnchor.MiddleCenter); var t = Txt(c, scenes != null ? Cards.Staged(pk) ?? tx : tx, 15, 0, -144, 150, 50, TC, TextAnchor.UpperCenter, false, Teal); t.horizontalOverflow = HorizontalWrapMode.Wrap; }
        }
        /// <summary>Mutfak ligi: oyunun kendi karakterleri, gerçek oyuncu gibi gösterilmez.</summary>
        public void League(int[] pts)
        {
            string[] ic = { Cards.HeroFace, "face_rival", "face_mage", "face_knight", "face_pirate", "serve" }, nm = { L.T("Sen", "You"), L.T("Bıyık", "Stache"), L.T("Mor", "Violet"), L.T("Teneke", "Tin"), L.T("Kapkaç", "Swipe"), L.T("Ahtapot", "Octo") }; var o = new List<int> { 0, 1, 2, 3, 4, 5 }; o.Sort((a, b) => pts[b] != pts[a] ? pts[b] - pts[a] : a - b);
            var box = Img(_panel, Cream, 0, 8, 372, 134, 26, BC).rectTransform; Txt(box, L.T("Mutfak Ligi", "Kitchen League"), 17, 0, -6, 360, 24, TC, TextAnchor.MiddleCenter, true, Purple);
            for (int i = 0; i < 6; i++) { int k = o[i]; var c = Img(box, k == 0 ? Art.Hex("#ffe08a") : Art.Hex("#f4e7cb"), (i - 2.5f) * 60, 8, 56, 94, 16, BC).rectTransform; Txt(c, (i + 1) + ".", 15, 0, -2, 56, 20, TC, TextAnchor.MiddleCenter, true, i == 0 ? Red : Ink); Icon(c, ic[k], 0, 2, 38, 38, Mid); Txt(c, nm[k], 11, 0, 17, 56, 14, BC, TextAnchor.MiddleCenter); Txt(c, pts[k].ToString(), 14, 0, 2, 56, 16, BC, TextAnchor.MiddleCenter, true, Teal); }
        }
        /// <summary>Rakip çıldırdı: mor şerit, güç düğmeleri yanar.</summary>
        public void Mad(string t) { _madT.text = t; }
        private RectTransform _card; private float _cardT;
        /// <summary>Gün başı kartı: bugünün görevi, bir bakışta.</summary>
        public void Intro(string day, string title, string sub, string icon)
        {
            DropCard(); var c = Img(_world, Cream, 0, 60, 318, 128, 26, Mid); _card = c.rectTransform; Img(_card, Purple, 0, 0, 318, 34, 17, TC); Txt(_card, day, 16, 0, -4, 300, 26, TC, TextAnchor.MiddleCenter, true, Color.white); Icon(_card, icon, 16, -8, 66, 66, ML); Txt(_card, title, 27, 92, -44, 215, 34, TL, TextAnchor.MiddleLeft); var t = Txt(_card, sub, 16, 92, -78, 215, 40, TL, TextAnchor.UpperLeft, false); t.horizontalOverflow = HorizontalWrapMode.Wrap; _cardT = 2.4f;
        }
        private void DropCard() { if (_card) UnityEngine.Object.Destroy(_card.gameObject); _card = null; }
        /// <summary>Kazandın / kaybettin anı: skor, yüzler, üç yıldızın nedeni.</summary>
        public void Result(DayResult r, bool sprint, bool staged = false)
        {
            Clear(_panel); Show(_panel, true); _dim.color = new Color(0, 0, 0, .12f); DropCard(); DropBand(); var bar = Img(_panel, r.Won ? Gold : Purple, 0, 96, 420, 176, 4, Mid).rectTransform; Txt(bar, r.Won ? L.T("KAZANDIN!", "YOU WIN!") : L.T("RAKİP KAZANDI", "RIVAL WINS"), r.Won ? 50 : 40, 0, -8, 400, 58, TC, TextAnchor.MiddleCenter, true, r.Won ? Ink : Color.white);
            Icon(bar, Cards.HeroFace, -118, -2, r.Won ? 74 : 56, r.Won ? 74 : 56, Mid); Icon(bar, _foe, 118, -2, r.Won ? 56 : 74, r.Won ? 56 : 74, Mid); Txt(bar, r.Score + " – " + r.Rival, 38, 0, -4, 160, 46, Mid, TextAnchor.MiddleCenter, true, r.Won ? Ink : Color.white);
            int gap = Math.Abs(r.Score - r.Rival); string note = r.Record ? L.T("YENİ REKOR: ", "NEW RECORD: ") + r.Score : !r.Won ? gap < 4 ? staged ? L.T($"Yalnız {Math.Max(1, gap)} puan!", $"Just {Math.Max(1, gap)} points!") : L.T($"Yalnız {Math.Max(1, gap)} bardak!", $"Just {Math.Max(1, gap)} short!") : L.T("Bir dahaki sefere!", "Next time!") : gap >= 12 ? L.T("Ezip geçtin!", "Crushed it!") : gap <= 3 ? L.T("Kıl payı!", "So close!") : null; if (note != null) { var nb = Img(_panel, r.Won ? Red : Gold, 0, -14, 60 + note.Length * 12, 46, 23, Mid).rectTransform; Txt(nb, note, 22, 0, 1, 330, 40, Mid, TextAnchor.MiddleCenter, true, r.Won ? Color.white : Ink); }
            string[] w = { L.T("Rakibi geç", "Beat rival"), staged ? L.T("Farkı aç", "Pull ahead") : sprint ? L.T("Hızlı bitir", "Be fast") : L.T("Herkesi doyur", "Serve all"), sprint ? L.T("Çok hızlı!", "Super fast") : L.T("Açık ara", "Big lead") }; for (int i = 0; i < 3; i++) { bool on = i < r.Stars; Img(bar, on ? Color.white : new Color(1, 1, 1, .35f), (i - 1) * 126, 8, 122, 32, 16, BC); var s = Icon(bar, "star", (i - 1) * 126 - 44, 11, 26, 26, BC); if (!on) s.color = new Color(.2f, .1f, .15f, .4f); Txt(bar, w[i], 12, (i - 1) * 126 + 16, 12, 88, 24, BC, TextAnchor.MiddleLeft, false, Ink); }
        }
        public void Warn(string s, float time = 1.6f) { Say(s, time); _sayImg.color = Red; }
        public void Say(string s, float time = 1.6f) { if (_card) { _later = s; _laterT = time; return; } _sayImg.color = Teal; _say.text = s; _sayT = time; foreach (var g in _tags) if (g.T.fontSize >= 28) g.Age = Mathf.Max(g.Age, g.Life * .8f); _sayBox.sizeDelta = new Vector2(Mathf.Min(360, 40 + s.Length * 10.5f), 42); _sayBox.gameObject.SetActive(true); }
        public void Float(Vector2 screen, string s, Color c, int size = 22, float life = .95f) { if (size >= 28 && size < 46 && (_card || _sayBox.gameObject.activeSelf)) size = 24; if (size >= 30) foreach (var g in _tags) if (g.T.fontSize >= 30 && g.Age < g.Life) { if (size <= g.T.fontSize && g.Age < .35f) return; g.Age = g.Life * .8f + g.Age * .2f; } // aynı anda tek büyük yazı
            var t = Txt(_world, s, size, 0, 0, 200, 30, Mid, TextAnchor.MiddleCenter, true, c); var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(.25f, .15f, .17f, 1); o.effectDistance = new Vector2(2, -2); var at = Local(screen); float hw = Mathf.Min(180, s.Length * size * .29f + 6), lim = Screen.width / (2 * Unit) - hw - 4; at.x = Mathf.Clamp(at.x, size >= 30 && Picking ? Mathf.Min(lim, 72 - Screen.width / (2 * Unit) + hw) : -lim, _count.gameObject.activeSelf && size >= 28 ? Mathf.Max(0, lim - 84) : lim); if (size >= 30 && _safe.gameObject.activeSelf && !PanelOpen) at.y = Mathf.Min(at.y, Screen.height / (2 * Unit) - (Picking ? 300 : 265)); // üst göstergelerin altında kalır
            if (_bubble.gameObject.activeSelf && size >= 24) { var bp = _bubble.anchoredPosition; if (Mathf.Abs(at.y - bp.y - 19) < 44 && at.x - hw < bp.x + _bubble.sizeDelta.x * .65f && at.x + hw > bp.x - _bubble.sizeDelta.x * .35f) at.y = bp.y - 34; }
            for (int q = 0; q < 4; q++) { bool hit = false; foreach (var g in _tags) if (g.Age < .7f && Mathf.Abs(g.At.y + 46 * g.Age / g.Life - at.y) < 32 && Mathf.Abs(g.At.x - at.x) < hw + g.T.text.Length * g.T.fontSize * .29f) { hit = true; break; } if (!hit) break; at.y += 34; } // yazılar üst üste binmesin
            _tags.Add(new Tag { R = t.rectTransform, T = t, Life = life, At = at }); }
        private readonly Image[] _togI = new Image[3], _ring = new Image[4]; private readonly float[] _ringT = new float[4]; private int _ri; private readonly Text[] _togT = new Text[3]; private readonly Text _test; private readonly RectTransform _hand; private float _handT; private Vector2[] _path; private bool _loop; public Action<int> OnToggle;
        public void ShowPause(bool on) => _paused.gameObject.SetActive(on);
        public void ShowToggles(bool sound, bool music, bool haptic, string test) { bool[] v = { sound, music, haptic }; for (int i = 0; i < 3; i++) { _togT[i].text = v[i] ? L.T("Açık", "On") : L.T("Kapalı", "Off"); _togI[i].color = v[i] ? Art.Hex("#d6f5cf") : Art.Hex("#e4dccb"); } _test.text = test; }
        /// <summary>Yazı yerine işaret: bakılacak yerde genişleyen halka.</summary>
        public void Ring(Vector2 screen) { int i = _ri++ % _ring.Length; _ringT[i] = 0; _ring[i].rectTransform.anchoredPosition = Local(screen); _ring[i].gameObject.SetActive(true); }
        /// <summary>El, verilen yolu tekrar tekrar çizer (kaydır, çevir, savur). null: gizle.</summary>
        public void Hand(Vector2[] path) { if (path == null) { _path = null; Show(_hand, false); return; } if (_path == null) _handT = 0; _path = path; Show(_hand, true); }
        /// <summary>Savuran parmağın izi.</summary>
        public void Trail(Vector2 a, Vector2 b) { Vector2 p = Local(a), q = Local(b); float l = (q - p).magnitude; if (l < 3) return; int i = _di++ % _dot.Length; _dotT[i] = 0; var r = _dot[i].rectTransform; r.anchoredPosition = (p + q) * .5f; r.sizeDelta = new Vector2(l + 14, 14); r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg); _dot[i].gameObject.SetActive(true); }
        private readonly Image[] _dot = new Image[14]; private readonly float[] _dotT = new float[14]; private int _di;
        public bool HandShown => _path != null;
        private void TickHand(float dt)
        {
            for (int i = 0; i < _ring.Length; i++) { if (_ringT[i] > 1) continue; _ringT[i] += dt / .6f; float a = Mathf.Clamp01(_ringT[i]); _ring[i].rectTransform.localScale = Vector3.one * (.5f + a * 1.6f); var c = _ring[i].color; c.a = .55f * (1 - a); _ring[i].color = c; if (a >= 1) _ring[i].gameObject.SetActive(false); }
            for (int i = 0; i < _dot.Length; i++) { if (_dotT[i] > 1) continue; _dotT[i] += dt / .28f; float a = Mathf.Clamp01(_dotT[i]); _dot[i].rectTransform.localScale = new Vector3(1, 1 - a, 1); if (a >= 1) _dot[i].gameObject.SetActive(false); }
            if (_path == null) return; _handT = (_handT + dt / 1.5f) % 1; float u = Mathf.Clamp01(_handT / .8f); u = u * u * (3 - 2 * u); float f = u * (_path.Length - 1); int k = Mathf.Min(_path.Length - 2, (int)f); _hand.anchoredPosition = Local(Vector2.Lerp(_path[k], _path[k + 1], f - k)); _hand.localScale = Vector3.one * (_handT > .85f ? 1.15f : 1);
        }
        /// <summary>"Az kaldı" teklifi. Test sürümünde bedava; 4. aşamada ödüllü reklama bağlanır.</summary>
        public void Offer(int missing, int seconds, Action yes, Action no)
        {
            Clear(_panel); Show(_panel, true); _dim.color = Dim; var card = Img(_panel, Cream, 0, 0, 330, 330, 28, Mid).rectTransform; card.GetComponent<Image>().raycastTarget = true; Icon(card, "serve", 0, 26, 92, 92, TC);
            Txt(card, L.T("Az kaldı! Yetiş!", "So close! Catch up!"), 27, 0, -74, 320, 40, TC, TextAnchor.MiddleCenter); Txt(card, L.T($"Rakip {missing} bardak önde", $"Rival is {missing} ahead"), 17, 0, -116, 320, 24, TC, TextAnchor.MiddleCenter, false);
            Btn(card, Gold, Art.Hex("#b87413"), 0, 88, 280, 72, BC, 22, yes, out var y); Film(y, 18, 34); Txt(y, L.T($"+{seconds} saniye", $"+{seconds} seconds"), 28, 14, 1, 280, 60, Mid, TextAnchor.MiddleCenter); Btn(card, Cream, Cream, 0, 24, 220, 46, BC, 16, no, out var n); Txt(n, L.T("Günü bitir", "End the day"), 17, 0, 0, 220, 40, Mid, TextAnchor.MiddleCenter, false, Teal);
        }
        /// <summary>Ekranda bıçak izi; yön parmağın yönüdür.</summary>
        public void Slash(Vector2 center, float angle, float len, int blades, float gap, bool blunt)
        {
            var c = Local(center); for (int q = 0; q < blades && q < 8; q++) { int i = _si++ % 8; float o = (q - (blades - 1) / 2f) * gap / Unit; _slash[i].anchoredPosition = c + new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * o; _slash[i].sizeDelta = new Vector2(len / Unit, 7); _slash[i].localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg); _slash[i].GetComponent<Image>().color = blunt ? Art.Hex("#aab3bd") : BladeTint; _slash[i].gameObject.SetActive(true); _slashT[i] = 0; }
        }

        public void Tick(float dt, DaySim s, Progress p, Kitchen k)
        {
            var (dd, f) = Config.Locate(s.Day); _day.text = (f > 0 ? L.T("K", "F") + (f + 1) + " · " : "") + L.T("Gün ", "Day ") + dd; int[] v = { s.Score, s.Rival }; bool sprint = s.Mission == Mission.Sprint; float full = sprint ? s.Goal : Mathf.Max(s.Goal * 1.1f, Mathf.Max(v[0], v[1])); for (int q = 0; q < 2; q++) { if (v[q] > _laneV[q]) _laneK[q] = 1.35f; _laneV[q] = v[q]; _laneK[q] = Mathf.Lerp(_laneK[q], 1, Mathf.Min(1, dt * 9)); _lane[q].sizeDelta = new Vector2(Mathf.Lerp(_lane[q].sizeDelta.x, Mathf.Max(13, Track * Mathf.Min(1, v[q] / full)), Mathf.Min(1, dt * 8)), 13); _laneN[q].text = v[q].ToString(); _laneN[q].rectTransform.localScale = Vector3.one * _laneK[q]; }
            for (int q = 0; q < 2; q++) { bool up = v[q] > v[1 - q]; _face[q].localScale = Vector3.one * Mathf.Lerp(_face[q].localScale.x, up ? 1.42f + .08f * Mathf.Sin(Time.unscaledTime * 6) : .92f, Mathf.Min(1, dt * 8)); } if (_later != null && !_card) { var ls = _later; _later = null; Say(ls, _laterT); }
            Show(_mad, s.Surging && !_card && _sayT <= 0); /* aynı anda tek şerit */ if (s.Surging) _mad.localScale = Vector3.one * (1 + .03f * Mathf.Sin(Time.unscaledTime * 14)); int left = Mathf.CeilToInt((float)s.TimeLeft); bool cd = s.FinalRush && !s.Over && left > 0; Show(_count, cd); if (cd) { if (left != _countN) { _countN = left; _countT.text = left.ToString(); _countK = 1.35f; } _countK = Mathf.Lerp(_countK, 1, Mathf.Min(1, dt * 7)); _count.localScale = Vector3.one * _countK; }
            Show(_flagT, sprint); if (sprint) _flagT.anchoredPosition = new Vector2(37 + Track - 2, -6); if (_bubbleA > 0) { _bubbleA -= dt; var bp = k.Stage.Cam.WorldToScreenPoint(k.RivalHead); _bubble.anchoredPosition = Local(new Vector2(bp.x, bp.y)) + new Vector2(Picking ? 62 : 20, 6); _bubble.localScale = Vector3.one * Mathf.Min(1, Mathf.Min((1.8f - _bubbleA) * 7, _bubbleA * 7)); if (_bubbleA <= 0) Show(_bubble, false); }
            if (p.Coins != _shownCoins) { if (p.Coins > _shownCoins && _shownCoins >= 0) _coinK = 1.25f; _shownCoins = p.Coins; _coins.text = Num(p.Coins); } _coinK = Mathf.Lerp(_coinK, 1, Mathf.Min(1, dt * 9)); _coins.rectTransform.localScale = Vector3.one * _coinK;
            bool nx = !s.Staged && s.Foods.Length > 1 && s.NextFood != null && !s.Over; Pick(s, nx && s.Day >= Config.PickDay); nx &= s.Day < Config.PickDay; Show((RectTransform)_next.parent, nx); if (nx) _nextIcon.texture = Tex("food" + s.NextFood.Value);
            float sh = s.Frenzy > 0 ? (float)(s.Frenzy / Config.FrenzySeconds) : (float)s.Sharp; _fzFill.rectTransform.sizeDelta = new Vector2(14, Mathf.Max(0, 104 * Mathf.Clamp01(sh))); _fzFill.color = s.Frenzy > 0 ? Gold : sh < .25f ? Red : Teal;
            bool st0 = s.Staged, fin = s.On == SceneKind.Final, cutS = !st0 || fin || s.On == SceneKind.Cut && s.Mini == null; Show((RectTransform)_fz.parent, cutS && !s.Swapping); Show(_tool[0], p.TopDay >= Config.FeastDay && (!st0 || s.FeastReady && (fin || s.On == SceneKind.Serve && s.Mini == null))); if (st0 && fin && s.Ahead) cutS = false; /* finalde güç yalnız gerideyken görünür */ Show(_tool[1], p.TopDay >= Config.RageDay && cutS); Show(_tool[2], p.TopDay >= Config.BellDay && cutS); for (int q = 1; q < 3; q++) _tool[q].anchoredPosition = new Vector2(12 + (q - (st0 && !_tool[0].gameObject.activeSelf ? 1 : 0)) * 78, -10); _toolN[0].text = s.FeastReady ? L.T("Hazır", "Go!") : Mathf.FloorToInt((float)s.FeastCharge) + "/" + s.FeastNeed; _toolB[0].color = s.FeastReady ? Gold : Cream; _tool[0].localScale = Vector3.one * (s.FeastReady ? 1 + .05f * Mathf.Sin(Time.unscaledTime * 8) : 1); for (int q = 1; q < 3; q++) { bool hot = s.Surging && p.Tools[q - 1] > 0; _toolB[q].color = hot ? Gold : Cream; _tool[q].localScale = Vector3.one * (hot ? 1.1f + .06f * Mathf.Sin(Time.unscaledTime * 10) : 1); } for (int q = 1; q < 3; q++) _toolN[q].text = p.Tools[q - 1] > 0 ? p.Tools[q - 1].ToString() : ToolAd ? "\u25B6" : "0";
            bool gd = s.GuideAngle != null && s.FoodOn && s.Landed; if (s.Mini == null) Show(_guide, gd); else gd = false; if (gd) { var c = k.FruitOnScreen(); _guide.anchoredPosition = Local(new Vector2(c.x, c.y)); _guide.localRotation = Quaternion.Euler(0, 0, -(float)s.GuideAngle.Value * Mathf.Rad2Deg); float w = c.z * 2.4f / Unit / 12; for (int i = 0; i < 12; i++) { _dash[i].rectTransform.anchoredPosition = new Vector2((i - 5.5f) * w, 0); _dash[i].rectTransform.sizeDelta = new Vector2(w * .6f, 6); } }
            float lf = Mathf.Clamp01(1 - (float)(s.DayTime / Config.DaySeconds)); bool last = lf * Config.DaySeconds < 10 && !s.Over; _sun.sizeDelta = new Vector2(226 * lf, 6); _sunImg.color = last && Mathf.Sin(Time.unscaledTime * 10) > -.2f ? Red : Gold; Staged(s, dt); Common(dt); Bubbles(s, k);
        }
        /// <summary>Her sahnede çalışan katman: kart, şerit, iz, uçan yazı.</summary>
        private void Common(float dt)
        {
            TickHand(dt); if (_card) { _cardT -= dt; _card.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min((2.4f - _cardT) * 6, _cardT * 6)); if (_cardT <= 0) DropCard(); } if (_sayT > 0 && (_sayT -= dt) <= 0) _sayBox.gameObject.SetActive(false);
            for (int i = 0; i < 8; i++) { if (_slashT[i] > 1) continue; _slashT[i] += dt / .22f; float a = Mathf.Clamp01(_slashT[i]); _slash[i].localScale = new Vector3(1, 1 - a, 1); if (a >= 1) _slash[i].gameObject.SetActive(false); }
            for (int i = _tags.Count - 1; i >= 0; i--) { var t = _tags[i]; t.Age += dt; float a = t.Age / t.Life; t.R.anchoredPosition = t.At + new Vector2(0, 46 * a); t.R.localScale = Vector3.one * Mathf.Min(1, .5f + a * 5); var c = t.T.color; c.a = Mathf.Clamp01((1 - a) * 3); t.T.color = c; if (a >= 1) { UnityEngine.Object.Destroy(t.R.gameObject); _tags.RemoveAt(i); } }
        }
        private static void Show(RectTransform r, bool on) { if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); }
        private void Bubbles(DaySim s, Kitchen k)
        {
            foreach (var b in _bub.Values) b.Used = false; if (!s.Over) foreach (var c in s.Customers)
            {
                if (!c.AtCounter) continue; if (!_bub.TryGetValue(c.Id, out var b))
                {
                    if (_freeB.Count > 0) b = _freeB.Pop(); else { b = new Bubble { R = Box("balon", _world, 0, 0, 52, 62, Mid, new Vector2(.5f, 0)) }; var tail = Img(b.R, Color.white, 0, 9, 14, 14, 2, BC); tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); b.Back = Img(b.R, Color.white, 0, 0, 52, 50, 18, TC); b.Icon = Icon(b.Back.transform, "food0", 0, 0, 42, 42, Mid); var bg = Img(b.R, new Color(.25f, .15f, .17f, .5f), 0, -4, 46, 8, 4, BC); b.Bar = Img(bg.transform, Green, 1, 0, 44, 6, 3, ML); b.Fill = b.Bar.rectTransform; }
                    b.Icon.texture = Tex("food" + c.Want); if (b.N == null) b.N = Txt(b.Back.transform, "", 19, 6, -2, 34, 24, BR, TextAnchor.LowerRight, true, Red); b.R.gameObject.SetActive(true); _bub[c.Id] = b;
                }
                b.Used = true; b.N.text = c.Crown ? "x" + c.Need : ""; int left = c.Mix ? c.Need - 1 : 0; b.Back.rectTransform.sizeDelta = new Vector2(52 + left * 32, 50); b.Icon.rectTransform.anchoredPosition = new Vector2(-left * 16, 0); b.Icon.texture = Tex("food" + c.Want);
                for (int i = 0; i < 2; i++) { bool on = i < left; if (on && b.Ex[i] == null) b.Ex[i] = Icon(b.Back.transform, "food0", 0, 0, 27, 27, Mid); if (b.Ex[i] == null) continue; Show(b.Ex[i].rectTransform, on); if (on) { b.Ex[i].texture = Tex("food" + c.Order[c.Order.Length - left + i]); b.Ex[i].rectTransform.anchoredPosition = new Vector2(-left * 16 + 36 + i * 31, -2); } } var sp = k.Stage.Cam.WorldToScreenPoint(k.GuestWorld(c) + Vector3.up * (c.Crown ? 2.85f : c.Mix ? 2.2f : 1.75f)); var lp = Local(new Vector2(sp.x, sp.y)); float edge = Screen.width / (2 * Unit) - (52 + left * 32) / 2f - 6; lp.x = Mathf.Clamp(lp.x, -edge, edge); b.R.anchoredPosition = lp; float q = Mathf.Clamp01((float)(c.Patience / (Config.Patience * (c.Mix ? Config.MixPatience : 1)))); b.Fill.sizeDelta = new Vector2(44 * q, 6); b.Bar.color = q < .4f ? Red : Green; bool can = s.CanServe && s.CanFill(c); b.Back.color = can ? Art.Hex("#d6f5cf") : Color.white; b.R.localScale = Vector3.one * (can ? 1.08f + .05f * Mathf.Sin(Time.unscaledTime * 8) : 1);
            }
            _drop.Clear(); foreach (var e in _bub) if (!e.Value.Used) _drop.Add(e.Key); foreach (int i in _drop) { _bub[i].R.gameObject.SetActive(false); _freeB.Push(_bub[i]); _bub.Remove(i); }
        }

        // ---------- akşam: kendi sahilin, sıradaki parça, yükseltmeler, yarının görevi ----------
        private Text _growT; private RectTransform _growBar; private float _growW, _growTo;
        public void Evening(Progress p, DayResult r, int shown, string nextDay, string mission, string face, string deal, bool special = false)
        {
            Clear(_panel); Show(_panel, true); Show(_paused, false); Show(_safe, false); Show(_world, true); _dim.color = new Color(0, 0, 0, 0); int f = p.Floor, sum = p.StarSum(f); var c = Img(_panel, Cream, 0, -30, 390, 432, 30, BC).rectTransform; c.GetComponent<Image>().raycastTarget = true;
            var cp = Pill(_panel, 104, -58, 104, 44, TC); Icon(cp, "coin", 8, 0, 28, 28, ML); Txt(cp, Num(p.Coins), 20, 42, 0, 60, 34, ML, TextAnchor.MiddleLeft); var top = Pill(_panel, -62, -58, 214, 44, TC); string bt = L.T("Sahilim ", "My beach ") + shown + "/" + Config.Builds; Txt(top, bt, bt.Length > 14 ? 15 : 18, 14, 0, 140, 40, ML, TextAnchor.MiddleLeft); Icon(top, "star", -40, 0, 26, 26, MR); Txt(top, sum.ToString(), 18, -12, 0, 26, 30, MR, TextAnchor.MiddleRight);
            bool all = shown >= Config.Builds; int from = shown == 0 ? 0 : Config.BuildStars(f, shown - 1), to = all ? sum : Config.BuildStars(f, shown); var g = Img(c, Art.Hex("#ecdcbc"), 0, -46, 340, 20, 10, TC); _growW = 340; _growTo = all ? 1 : Mathf.Clamp01((sum - from) / (float)Mathf.Max(1, to - from)); _growBar = Img(g.transform, Gold, 0, 0, 20, 20, 10, BL).rectTransform; _growBar.sizeDelta = new Vector2(Mathf.Max(20, _growW * _growTo), 20);
            Txt(c, all ? L.T("Sahilin tamam!", "Your beach is complete!") : L.T("Sıradaki: ", "Next: ") + L.T(Island.Tr[shown], Island.En[shown]), 18, 26, -14, 230, 28, TL, TextAnchor.MiddleLeft); if (!all) { bool now = to <= sum; Txt(c, now ? L.T("Kuruluyor!", "Building!") : to - sum + L.T(" kaldı", " to go"), 18, -26, -14, 90, 28, TR, TextAnchor.MiddleRight, true, Art.Hex("#b87413")); if (!now) Icon(c, "star", -94, -15, 24, 24, TR); }
            var rec = p.Recommended; if (rec != null && !p.CanAfford(rec.Value)) { Station? alt = null; for (int i = 0; i < 3; i++) if (p.Lock((Station)i) == LockState.Open && p.CanAfford((Station)i) && (alt == null || p.Cost((Station)i) < p.Cost(alt.Value))) alt = (Station)i; rec = alt; } // parası yetmeyen öne çıkarılmaz
            string[] ic = { "knife", "cook", "serve" }, nm = { L.T("Bıçak", "Knife"), L.T("Kazan", "Pot"), L.T("Servis", "Serving") };
            for (int i = 0; i < 3; i++)
            {
                var st = (Station)i; int l = p.Level(st); var lk = p.Lock(st); bool open = lk == LockState.Open, can = open && p.CanAfford(st); var b = Btn(c, rec == st && open ? Art.Hex("#ffe9ad") : Color.white, rec == st && open ? Gold : Sand, (i - 1) * 118, -78, 110, 142, TC, 18, () => OnBuy?.Invoke(st), out var q); b.GetComponent<Button>().interactable = can; Icon(q, ic[i], 0, -5, 42, 42, TC); Txt(q, nm[i] + " " + (l + 1), 16, 0, -46, 110, 22, TC, TextAnchor.MiddleCenter);
                var fx = Txt(q, lk == LockState.Max ? L.T("En üst", "Max") : Effect(st, l), 12, 0, -67, 98, 34, TC, TextAnchor.UpperCenter, false, Teal); fx.horizontalOverflow = HorizontalWrapMode.Wrap; if (open) { Icon(q, "coin", 20, 8, 20, 20, BL); Txt(q, Num(p.Cost(st)), 18, 44, 4, 60, 28, BL, TextAnchor.MiddleLeft, true, can ? Ink : Art.Hex("#a9614f")); } else if (lk == LockState.NeedStars) { Icon(q, "star", 20, 8, 20, 20, BL); Txt(q, Config.StarsForLevel(p.Local(st), p.Floor).ToString(), 18, 44, 4, 60, 28, BL, TextAnchor.MiddleLeft); }
            }
            bool kid = p.Band == AgeBand.Under13; if (deal != null) { var ab = Btn(c, Gold, Art.Hex("#b87413"), 0, kid ? 62 : 136, kid ? 250 : 346, kid ? 46 : 60, BC, 20, () => OnDeal?.Invoke(), out var ad); Txt(ad, deal, kid ? 17 : 23, 12, 1, 300, 40, Mid, TextAnchor.MiddleCenter); Film(ad, kid ? 14 : 18, kid ? 26 : 34); }
            var sh = Btn(_panel, Cream, Gold, -10, 466, 76, 70, BR, 20, () => OnShop?.Invoke(), out var si); Icon(si, "coin", 0, -5, 34, 34, TC); Txt(si, L.T("Mağaza", "Shop"), 13, 0, 5, 76, 18, BC, TextAnchor.LowerCenter);
            Btn(c, special ? Art.Hex("#ff5fa8") : r.Won ? Red : Purple, special ? Art.Hex("#b8306f") : r.Won ? Art.Hex("#a42a23") : Art.Hex("#46278f"), 0, deal != null && !kid ? 62 : kid && deal != null ? 116 : 90, 346, 66, BC, 22, () => (r.Won && p.NextDay != null ? OnGo : OnRetry)?.Invoke(), out var go); Txt(go, r.Won ? nextDay : L.T("Rövanş!", "Rematch!"), 25, 0, 9, 330, 34, Mid, TextAnchor.MiddleCenter, true, Color.white); Icon(go, face, 12, 0, 50, 50, ML); Txt(go, mission, mission.Length > 44 ? 11 : mission.Length > 34 ? 12 : 14, mission.Length > 34 ? 26 : 0, -16, 330, 20, Mid, TextAnchor.MiddleCenter, false, Color.white);
            if (r.Won && r.Stars < 3) { var t = Btn(c, Cream, Cream, 0, 32, 220, 30, BC, 12, () => OnRetry?.Invoke(), out var rt); Txt(rt, L.T("3 yıldız için tekrar oyna", "Replay for 3 stars"), 14, 0, 0, 220, 28, Mid, TextAnchor.MiddleCenter, false, Teal); }
        }
        /// <summary>Yeni kurulan parçanın rengini oyuncu seçer.</summary>
        public void Styles(string name, int now, Color[] cols, Action<int> pick) { var b = Pill(_panel, 0, 410, 330, 54, BC); b.GetComponent<Image>().raycastTarget = true; Txt(b, L.T("Rengini seç", "Pick a colour"), 17, 18, 0, 130, 40, ML, TextAnchor.MiddleLeft); for (int i = 0; i < cols.Length; i++) { int k = i; Btn(b, cols[i], i == now ? Ink : Sand, -14 - (cols.Length - 1 - i) * 54, 0, 46, 46, MR, 23, () => pick(k), out var q); if (i == now) Img(q, Color.white, 0, 0, 14, 14, 7, Mid); } }
        // ---------- reklam ve mağaza (test sürümünde temsili; gerçek SDK aynı yere bağlanır) ----------
        public bool ToolAd; public Action OnDress, OnDeal, OnShop, OnBoth; private RectTransform _ad; private Text _adT; private Image _adBar; private float _adLeft, _adLen; private Action _adDone; public bool AdOpen => _ad != null;
        private void Film(Transform p, float x, float s) { var f = Img(p, Ink, x, 1, s * 1.25f, s, 6, ML); Txt(f.transform, "\u25B6", (int)(s * .55f), 1, 0, s, s, Mid, TextAnchor.MiddleCenter, true, Color.white); }
        public void PlayAd(string what, float sec, Action done)
        {
            _adLeft = _adLen = sec; _adDone = done; _ad = Full("reklam", _root); var bg = _ad.gameObject.AddComponent<Image>(); bg.color = Art.Hex("#141a2e"); bg.raycastTarget = true; Txt(_ad, L.T("REKLAM", "AD"), 46, 0, 60, 380, 60, Mid, TextAnchor.MiddleCenter, true, Color.white); Txt(_ad, L.T("test sürümü: temsili reklam", "test build: placeholder"), 16, 0, 16, 380, 24, Mid, TextAnchor.MiddleCenter, false, new Color(1, 1, 1, .6f)); _adT = Txt(_ad, what, 20, 0, -40, 370, 30, Mid, TextAnchor.MiddleCenter, true, Gold); var tr = Img(_ad, new Color(1, 1, 1, .15f), 0, -84, 280, 12, 6, Mid); _adBar = Img(tr.transform, Gold, 0, 0, 12, 12, 6, BL);
        }
        public void TickAd(float dt) { _adLeft -= dt; _adBar.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(12, 280, 1 - Mathf.Clamp01(_adLeft / _adLen)), 12); if (_adLeft > 0) return; UnityEngine.Object.Destroy(_ad.gameObject); _ad = null; var d = _adDone; _adDone = null; d?.Invoke(); }
        private RectTransform _pop; public bool PopOpen => _pop != null; public void ClosePop() { if (_pop) UnityEngine.Object.Destroy(_pop.gameObject); _pop = null; }
        private RectTransform Pop(float h, string title) { ClosePop(); _pop = Full("pencere", _root); var d = _pop.gameObject.AddComponent<Image>(); d.color = Dim; d.raycastTarget = true; var c = Img(_pop, Cream, 0, 0, 360, h, 28, Mid).rectTransform; Txt(c, title, 25, 0, -16, 340, 34, TC, TextAnchor.MiddleCenter); return c; }
        /// <summary>13 altı: reklamdan önce sade bir soru.</summary>
        public void AskAd(string what, Action yes) { var c = Pop(230, what); Txt(c, L.T("Kısa bir reklam izlenecek.", "A short ad will play."), 17, 0, -62, 330, 24, TC, TextAnchor.MiddleCenter, false); Btn(c, Gold, Art.Hex("#b87413"), 84, 26, 150, 62, BC, 20, () => { ClosePop(); yes(); }, out var y); Txt(y, L.T("İzle", "Watch"), 22, 0, 0, 150, 50, Mid, TextAnchor.MiddleCenter); Btn(c, Color.white, Sand, -84, 26, 150, 62, BC, 20, ClosePop, out var n); Txt(n, L.T("Vazgeç", "No thanks"), 20, 0, 0, 150, 50, Mid, TextAnchor.MiddleCenter); }
        /// <summary>İlk açılış: yalnız yaş grubu saklanır.</summary>
        public void AskAge(Action<int> pick) { var c = Pop(470, L.T("Kaç yaşındasın?", "How old are you?")); for (int i = 0; i < 16; i++) { int a = i + 3; Btn(c, Color.white, Sand, (i % 4 - 1.5f) * 82, -70 - i / 4 * 94, 74, 84, TC, 20, () => { ClosePop(); pick(a); }, out var q); Txt(q, a < 18 ? a.ToString() : "18+", a < 18 ? 30 : 25, 0, 0, 74, 60, Mid, TextAnchor.MiddleCenter); } }
        /// <summary>Ebeveyn kapısı.</summary>
        public void AskParent(Action ok) { int a = UnityEngine.Random.Range(12, 20), b = UnityEngine.Random.Range(6, 10), k = UnityEngine.Random.Range(0, 6); var c = Pop(318, L.T("Bir büyüğüne sor", "Ask a grown-up")); Txt(c, $"{a} × {b} = ?", 34, 0, -64, 330, 44, TC, TextAnchor.MiddleCenter); for (int i = 0; i < 6; i++) { bool t = i == k; int v = a * b + (i - k) * b; Btn(c, Color.white, Sand, (i % 3 - 1) * 108, 134 - i / 3 * 68, 98, 60, BC, 18, () => { ClosePop(); if (t) ok(); }, out var q); Txt(q, v.ToString(), 24, 0, 0, 90, 50, Mid, TextAnchor.MiddleCenter); } Btn(c, Cream, Cream, 0, 14, 160, 40, BC, 14, ClosePop, out var n); Txt(n, L.T("Kapat", "Close"), 17, 0, 0, 160, 36, Mid, TextAnchor.MiddleCenter, false, Teal); }
        public static string ItemIcon(Item i) => new[] { "rage", "star", "dragon", "face_knight", "bell", "coin" }[(int)i];
        public static string ItemName(Item i) => i == Item.Starter ? L.T("Başlangıç paketi", "Starter pack") : i == Item.NoAds ? L.T("Reklamsız", "No ads") : i == Item.Skin ? L.T("Ejder bıçağı", "Dragon knife") : i == Item.Costume ? L.T("Rakip kostümleri", "Rival costumes") : i == Item.Bag ? L.T("Güç çantası", "Power bag") : L.T("Kumbara", "Piggy bank");
        private static string ItemText(Item i, int pig) => i == Item.Starter ? L.T("Her gün 1 Çılgın + 1 Dev zili. Tek ödeme, süresiz.", "1 Frenzy + 1 Giant bell daily. Pay once, forever.") : i == Item.NoAds ? L.T("Her akşam 2 kat, izlemeden. Tek ödeme.", "Double every evening, no watching. Pay once.") : i == Item.Skin ? L.T("Her kesikte ateş patlar", "Fire bursts with every cut") : i == Item.Costume ? L.T("Şövalye, Sihirbaz ve Kapkaç ol", "Be the Knight, the Mage or Swipe") : i == Item.Bag ? L.T("5 Çılgın + 5 Dev zili", "5 Frenzy + 5 Giant bells") : L.T("Oynadıkça doldu: ", "Filled as you played: ") + Num(pig);
        public void Shop(Progress p, Action<Item> buy)
        {
            var l = new List<Item> { Item.Costume, Item.Skin, Item.NoAds, Item.Starter }; if (p.Band != AgeBand.Under13) { l.Add(Item.Bag); l.Add(Item.Piggy); } float rh = l.Count > 4 ? 76 : 96, H = 178 + l.Count * (rh + 8); var c = Pop(H, L.T("Mağaza", "Shop"));
            for (int i = 0; i < l.Count; i++) { var k = l[i]; bool own = p.Has(k); var row = Img(c, i == 0 ? Art.Hex("#ffe9ad") : Color.white, 0, -62 - i * (rh + 8), 336, rh, 20, TC).rectTransform; Icon(row, ItemIcon(k), 10, 0, 52, 52, ML); Txt(row, ItemName(k), 18, 72, -12, 160, 26, TL, TextAnchor.MiddleLeft); var t = Txt(row, ItemText(k, p.Piggy), 13, 72, -40, 158, 46, TL, TextAnchor.UpperLeft, false, Teal); t.horizontalOverflow = HorizontalWrapMode.Wrap; Btn(row, own ? Art.Hex("#d6f5cf") : Green, own ? Sand : Art.Hex("#1d6337"), -8, 0, 96, 50, MR, 16, () => { if (!own) buy(k); else if (k == Item.Costume) OnDress?.Invoke(); }, out var q); if (own && k == Item.Costume) Icon(q, Cards.HeroFace, 0, 0, 42, 42, Mid); else Txt(q, own ? L.T("Senin", "Yours") : Store.Price(k), 16, 0, 0, 96, 40, Mid, TextAnchor.MiddleCenter, true, own ? Ink : Color.white); }
            Txt(c, L.T("Test sürümü: ücret alınmaz", "Test build: no charge"), 12, 0, 62, 330, 18, BC, TextAnchor.MiddleCenter, false, Teal); Btn(c, Cream, Cream, 0, 14, 200, 44, BC, 14, ClosePop, out var n); Txt(n, L.T("Kapat", "Close"), 19, 0, 0, 200, 40, Mid, TextAnchor.MiddleCenter);
        }
        /// <summary>İhtiyaç anında tek teklif: neden şimdi, ne verir, kaça.</summary>
        public void Offer(Item i, int pig, Action<Item> buy)
        {
            string why = i == Item.Bag ? L.T("Rakip zor mu geldi?", "Tough rival?") : i == Item.NoAds ? L.T("Reklam beklemek yok", "No more waiting for ads") : i == Item.Starter ? L.T("Güçlerin hiç bitmesin", "Never run out of powers") : i == Item.Skin ? L.T("Bıçağın ateş saçsın!", "Set your knife on fire!") : i == Item.Costume ? L.T("Onu yendin! Kıyafetini giy", "You beat them! Wear their outfit") : L.T("Kumbaran doldu!", "Your piggy bank is full!");
            var c = Pop(352, why); if (i == Item.Costume) for (int q = 0; q < 3; q++) Icon(c, new[] { "face_mage", "face_knight", "face_pirate" }[q], (q - 1) * 96, -54, 88, 88, TC); else Icon(c, ItemIcon(i), 0, -54, 88, 88, TC); Txt(c, ItemName(i), 21, 0, -144, 330, 28, TC, TextAnchor.MiddleCenter, true, Purple); var t = Txt(c, ItemText(i, pig), 16, 0, -172, 306, 64, TC, TextAnchor.UpperCenter, false, Teal); t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Btn(c, Green, Art.Hex("#1d6337"), 0, 54, 230, 56, BC, 20, () => buy(i), out var y); Txt(y, Store.Price(i), 24, 0, 0, 220, 46, Mid, TextAnchor.MiddleCenter, true, Color.white); Btn(c, Cream, Cream, 0, 10, 200, 40, BC, 14, ClosePop, out var n); Txt(n, L.T("Şimdi değil", "Not now"), 17, 0, 0, 200, 36, Mid, TextAnchor.MiddleCenter, false, Teal);
        }
        /// <summary>Güç seçiminde üçüncü yol: ikisi birden.</summary>
        public void BothButton() { Btn(_panel, Gold, Art.Hex("#b87413"), 0, -216, 260, 46, Mid, 18, () => OnBoth?.Invoke(), out var c); Txt(c, L.T("İkisini de al", "Take both"), 19, 14, 0, 220, 36, Mid, TextAnchor.MiddleCenter); Film(c, 16, 26); }
        public void HidePanel() { Show(_safe, true); Clear(_panel); Show(_panel, false); }
        private static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }
        private static string Effect(Station s, int l)
        {
            switch (s)
            {
                case Station.Knife: if (Cards.Tier(l + 1) > Cards.Tier(l)) return Cards.BladeName(l + 1); return Config.Blades(l + 1) > Config.Blades(l) ? L.T(Config.Blades(l + 1) + " bıçak birden", Config.Blades(l + 1) + " blades at once") : L.T($"{Config.Wear(l)} yerine {Config.Wear(l + 1)} kesik dayanır", $"Lasts {Config.Wear(l + 1)} cuts, not {Config.Wear(l)}");
                case Station.Cook: return Config.CookTaps(l + 1) < Config.CookTaps(l) ? L.T(Config.CookTaps(l + 1) + " dokunuşta pişer", "Cooks in " + Config.CookTaps(l + 1) + " taps") : l % 2 == 1 ? L.T("Yeni renk, büyük kazan", "New look, bigger pot") : L.T("Daha büyük kazan", "Bigger pot");
                default: return Config.FillTaps(l + 1) < Config.FillTaps(l) ? L.T(Config.FillTaps(l + 1) + " dokunuşta dolar", "Fills in " + Config.FillTaps(l + 1) + " taps") : L.T("Ahtapota +1 kol", "+1 octopus arm");
            }
        }
    }
}
