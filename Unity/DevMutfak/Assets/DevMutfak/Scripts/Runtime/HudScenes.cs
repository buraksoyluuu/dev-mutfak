using System;
using DevMutfak.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DevMutfak.Game
{
    /// <summary>Sahneli gün arayüzü: yarış çubuğu, süre, eldeki bardak. Başka gösterge yok.</summary>
    public sealed partial class Hud
    {
        public static string SceneName(Scene s)
        {
            if (s.Kind == SceneKind.Final) return s.Var == Variant.Crown ? L.T("Taçlı final", "Royal finale") : s.Var == Variant.Thief ? L.T("Hırsızlı final", "Thief finale") : L.T("Final", "Finale"); switch (s.Var)
            {
                case Variant.Monkey: return L.T("Hırsız maymun", "Thief monkey"); case Variant.Ice: return L.T("Buzlu meyve", "Icy fruit"); case Variant.Night: return L.T("Gece kesimi", "Night slicing"); case Variant.Bomb: return L.T("Bombalı kes", "Bomb slicing"); case Variant.Gold: return L.T("Altın kes", "Golden slicing"); case Variant.Giant: return L.T("Dev Meyve", "Giant Fruit"); case Variant.Dance: return L.T("Kazan Dansı", "Pot Dance"); case Variant.Thief: return L.T("Hırsızlı dağıt", "Serve vs thief"); case Variant.Crown: return L.T("Taçlı misafir", "Royal guests"); case Variant.Throw: return L.T("Fırlat", "Fling"); case Variant.Boss: return L.T("Dev Rakip", "Giant Rival");
                default: return s.Kind == SceneKind.Cut ? L.T("Kes", "Slice") : s.Kind == SceneKind.Cook ? L.T("Pişir", "Cook") : s.Kind == SceneKind.Serve ? L.T("Dağıt", "Serve") : L.T("Final", "Finale");
            }
        }
        public static string SceneNames(Scene[] p) { var n = new string[p.Length]; for (int i = 0; i < n.Length; i++) n[i] = SceneName(p[i]); return string.Join(" · ", n); }
        private static string SceneHint(Scene s)
        {
            if (s.Kind == SceneKind.Final) return L.T("Savur! Her bardak x2", "Swoosh! Every cup x2"); switch (s.Var)
            {
                case Variant.Monkey: return L.T("Maymuna vur, meyveyi kaptırma!", "Swat the monkey, save the fruit!"); case Variant.Ice: return L.T("Buzu ovala, eritip kes", "Rub the ice off, then slice"); case Variant.Night: return L.T("Dönen çizgiden tam kes!", "Slice right on the turning line!"); case Variant.Bomb: return L.T("Meyveyi kes, bombaya dokunma!", "Slice fruit, not bombs!"); case Variant.Gold: return L.T("Altın meyve iki kat su verir", "Golden fruit gives double juice"); case Variant.Giant: return L.T("Parlayan çizgi boyunca kes", "Slice along the glowing line"); case Variant.Dance: return L.T("Halka kazana değince dokun", "Tap when the ring hits the pot"); case Variant.Thief: return L.T("Savur, hırsızı da vur!", "Swoosh, and tap the thief!"); case Variant.Crown: return L.T("Taçlı müşteri 3 bardak içer", "Crowned guest drinks 3 cups"); case Variant.Throw: return L.T("Bardağı uzaktaki misafire fırlat", "Fling cups to faraway guests"); case Variant.Boss: return L.T("Attığı meyveleri kesip geri yolla", "Slice his fruit right back at him");
                default: return s.Kind == SceneKind.Cut ? L.T("Kaydır, kazanı doldur", "Swipe to fill the pot") : s.Kind == SceneKind.Cook ? L.T("Kazanda parmağını döndür", "Spin your finger in the pot") : s.Kind == SceneKind.Serve ? L.T("Müşterilerin üstünden kaydır", "Swipe across the guests") : "";
            }
        }
        private string SceneIcon(Scene s) => s.Kind == SceneKind.Final ? "serve" : s.Var == Variant.Boss ? _foe : s.Var == Variant.Monkey ? "monkey" : s.Var == Variant.Ice ? "food10" : s.Var == Variant.Night ? "moon" : s.Var == Variant.Giant ? "food0" : s.Var == Variant.Throw ? "serve" : s.Var == Variant.Thief ? _foe : s.Var == Variant.Crown ? "star" : s.Kind == SceneKind.Cut ? "knife" : s.Kind == SceneKind.Cook ? "cook" : s.Kind == SceneKind.Serve ? "serve" : "rage";
        private static readonly string[] SceneColor = { "#2f9152", "#e4622e", "#1f7a80", "#c2183a" };

        private RectTransform _band; private float _bandT; private const float BandLife = 1.45f; private RectTransform _cups; private Text _cupsN; private int _cupsV = -1; private float _cupsK = 1; private readonly RectTransform[] _cutMark = new RectTransform[4];
        /// <summary>Sahne açılışı: ekranı boydan geçen renkli şerit, tek kelime, tek ipucu.</summary>
        public void SceneBand(Scene s)
        {
            DropBand(); DropCard(); _later = null; _sayT = 0; _sayBox.gameObject.SetActive(false); foreach (var t in _tags) t.Age = Mathf.Max(t.Age, t.Life * .95f); var b = Img(_world, Art.Hex(SceneColor[(int)s.Kind]), 0, 40, 440, 128, 4, Mid); _band = b.rectTransform; Icon(_band, SceneIcon(s), 40, 4, 82, 82, ML); string n = SceneName(s).ToUpper(L.Turkish ? new System.Globalization.CultureInfo("tr-TR") : System.Globalization.CultureInfo.InvariantCulture) + "!";
            Txt(_band, n, n.Length > 14 ? 27 : n.Length > 10 ? 33 : 42, 132, 16, 270, 54, ML, TextAnchor.MiddleLeft, true, Color.white); Txt(_band, SceneHint(s), 16, 133, -27, 270, 26, ML, TextAnchor.MiddleLeft, true, Art.Hex("#fff2c4")); _bandT = 0; TickBand(0);
        }
        private void DropBand() { if (_band) UnityEngine.Object.Destroy(_band.gameObject); _band = null; }
        private void TickBand(float dt) { if (!_band) return; _band.SetAsLastSibling(); _bandT += dt; float a = Mathf.Clamp01(_bandT / .18f), o = Mathf.Clamp01((_bandT - BandLife + .2f) / .2f); a = 1 - (1 - a) * (1 - a); _band.anchoredPosition = new Vector2((1 - a) * -460 + o * o * 460, 40); if (_bandT >= BandLife) DropBand(); }

        private void Staged(DaySim s, float dt)
        {
            TickBand(dt); bool on = s.Staged; Show((RectTransform)_coins.transform.parent.parent, !on); Show((RectTransform)_day.transform.parent.parent, !on); if (!on) { if (_cups) Show(_cups, false); foreach (var m in _cutMark) if (m) Show(m, false); return; }
            if (!_cups) { var p = Pill(_safe, -12, 14, 118, 58, BR); _cups = (RectTransform)p.parent; Icon(p, "serve", -28, 0, 44, 44, Mid); _cupsN = Txt(p, "", 32, 26, 1, 64, 48, Mid, TextAnchor.MiddleCenter); }
            bool show = !s.Over && !(s.Mini != null && s.Mini.Kind == Core.Special.Boss); Show(_cups, show); int c = s.Mini != null && s.Mini.Kind == Core.Special.Throw ? s.Mini.Glasses : s.Cups; if (c != _cupsV) { if (c > _cupsV) _cupsK = 1.22f; _cupsV = c; _cupsN.text = c.ToString(); } _cupsK = Mathf.Lerp(_cupsK, 1, Mathf.Min(1, dt * 8)); _cups.localScale = Vector3.one * _cupsK;
            // tek süre çubuğu: ince çizgiler sahne sınırlarıdır
            double all = 0, left = 0, at = 0; for (int i = 0; i < s.Plan.Length; i++) all += s.Plan[i].Time; for (int i = s.Plan.Length - 1; i > s.SceneAt; i--) left += s.Plan[i].Time; if (s.SceneAt >= 0) left += s.Now.Time * Math.Min(1, s.SceneLeft / Math.Max(1, s.SceneTime)); _sun.sizeDelta = new Vector2(226 * Mathf.Clamp01((float)(left / all)), 6); _sunImg.color = s.On == SceneKind.Final && Mathf.Sin(Time.unscaledTime * 10) > -.2f ? Red : Gold;
            for (int i = 0; i < 4; i++) { bool v = i < s.Plan.Length - 1; if (v && !_cutMark[i]) _cutMark[i] = Img(_sun.parent, Ink, 0, 0, 2.5f, 12, 1, ML).rectTransform; if (!_cutMark[i]) continue; Show(_cutMark[i], v); if (v) { at += s.Plan[s.Plan.Length - 1 - i].Time; _cutMark[i].anchoredPosition = new Vector2(3 + 226 * (float)(at / all), 0); } }
        }
    }
}
