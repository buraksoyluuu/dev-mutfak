using System; using System.Collections.Generic; using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Yiyeceklerin görünüşü. Sıra Core.Config.Foods ile aynıdır; kurallar orada, renkler burada.</summary>
    public sealed class FoodLook
    {
        public string Tr, En, Move = ""; public float Z = 1, Seed, S0 = .3f, S1 = .6f, Stripes, Segments, Heart; public int Kind;
        public Color A, B, C, F1, F2, W, S; private Material _m;
        private static FoodLook L(string tr, string en, float z, string a, string b, string c, string f1, string f2, string w, string s) =>
            new FoodLook { Tr = tr, En = en, Z = z, A = Art.Hex(a), B = Art.Hex(b), C = Art.Hex(c), F1 = Art.Hex(f1), F2 = Art.Hex(f2), W = Art.Hex(w), S = Art.Hex(s) };
        private FoodLook Set(float seed = 0, float s0 = .3f, float s1 = .6f, float stripes = 0, float seg = 0, float heart = 0, int kind = 0, string move = "")
        { Seed = seed; S0 = s0; S1 = s1; Stripes = stripes; Segments = seg; Heart = heart; Kind = kind; Move = move; return this; }

        public static readonly FoodLook[] All =
        {
            L("karpuz", "watermelon", 1, "#5fcf57", "#3fae49", "#1d7d3c", "#ff7488", "#ff3f60", "#fff0dc", "#3a0f18").Set(.235f, .3f, .78f, 9),
            L("portakal", "orange", .74f, "#ffa62b", "#ff9416", "#ff8408", "#ffc04a", "#ff9d1c", "#fff3d6", "#fff3d6").Set(seg: 5, heart: .1f, kind: 1, move: "sway"),
            L("kavun", "melon", .86f, "#f7dd6a", "#e8c94a", "#fff3b0", "#ffb27a", "#ff9a5c", "#dff0a0", "#fff0c8").Set(.2f, 0, .4f, 11, kind: 2),
            L("kivi", "kiwi", .84f, "#a5763f", "#96682f", "#835523", "#b5e655", "#7cc72e", "#c9ee7a", "#26240f").Set(.17f, .24f, .55f, 0, 14, .24f, 3, "roll"),
            L("ejder meyvesi", "dragon fruit", .95f, "#ff4f9e", "#f0328a", "#7ed957", "#ffffff", "#fbf3fa", "#ff8cc0", "#2b1a33").Set(.13f, 0, .82f, 6, move: "hop"),
            L("domates", "tomato", .66f, "#ff4b3a", "#f23a2c", "#e02a20", "#ff8a70", "#ff5a45", "#ff7a60", "#ffe39a").Set(.2f, .35f, .7f, 0, 3, .2f, 5, "sway"),
            L("galaksi meyvesi", "galaxy fruit", 1, "#6a4be8", "#4c30c4", "#ff8bd8", "#7df0ea", "#2fb9d8", "#e8dcff", "#fff27a").Set(.2f, .1f, .82f, 7, move: "float"),
            L("ananas", "pineapple", 1, "#e0a52a", "#c98a1c", "#7a5a12", "#ffe46b", "#f8c044", "#fff3b8", "#c98a1c").Set(heart: .16f, kind: 4),
            L("mango", "mango", .9f, "#ff8f3a", "#ff5a3a", "#8fcf4a", "#ffc531", "#ffab1a", "#ffe07a", "#fff0c0").Set(stripes: 3, heart: .22f, move: "roll"),
            L("hindistan cevizi", "coconut", .82f, "#8a5a33", "#7a4c28", "#5e3a1c", "#ffffff", "#f1ebe0", "#e2cfb4", "#ffffff").Set(kind: 3, move: "hop"),
            L("kar meyvesi", "snow fruit", .95f, "#e8f6ff", "#cfeaff", "#9fd3ff", "#bfe6ff", "#7cc8ff", "#ffffff", "#ffffff").Set(.12f, .1f, .8f, 5, kind: 2, move: "float"),
            L("nar", "pomegranate", .92f, "#d92b3a", "#c21f30", "#a01525", "#ff5a6e", "#c2183a", "#ffe9c9", "#7a0c22").Set(.26f, .05f, .84f, 0, 6, kind: 1, move: "sway"),
            L("yaban mersini", "blueberry", .9f, "#3d4fc4", "#3040a8", "#22308a", "#b98ad8", "#7a4fb8", "#d9c2f0", "#f3e6ff").Set(.1f, .1f, .8f, move: "hop"),
            L("altın karpuz", "golden melon", 1, "#ffd93d", "#ffb81f", "#f0900c", "#ffd566", "#ffa91a", "#fff6d8", "#5a2a08").Set(.235f, .3f, .78f, 9),
        };
        /// <summary>Bardaktaki su: beyaz etli meyvelerde görünür bir renk.</summary>
        public Color Drink => Tr == "hindistan cevizi" ? Art.Hex("#5fd6c4") : Tr == "ejder meyvesi" ? Art.Hex("#ff7ab8") : F2;
        public Material Material
        {
            get
            {
                if (_m) return _m; _m = new Material(Resources.Load<Shader>("Shaders/DMFood"));
                _m.SetColor("_A", A.linear); _m.SetColor("_B", B.linear); _m.SetColor("_C", C.linear); _m.SetColor("_F1", F1.linear); _m.SetColor("_F2", F2.linear); _m.SetColor("_W", W.linear); _m.SetColor("_S", S.linear);
                _m.SetVector("_P", new Vector4(Stripes, Segments, Heart, Kind)); _m.SetVector("_Q", new Vector4(Seed, S0, S1, 0)); return _m;
            }
        }
    }

    /// <summary>Rakiplerin ve güç kartlarının görünen yüzü.</summary>
    public static class Cards
    {
        public static readonly string[] Model = { "rival", "mage", "knight", "pirate" };
        public static string Name(DevMutfak.Core.Foe f) => new[] { L.T("Bıyık Usta", "Chef Stache"), L.T("Sihirbaz Mor", "Violet the Mage"), L.T("Şövalye Teneke", "Sir Tin"), L.T("Kapkaç", "Swipe") }[(int)f];
        public static string Trick(DevMutfak.Core.Foe f) => new[] { L.T("Ara ara coşar", "Goes on hot streaks"), L.T("Meyveyi zırha çevirir", "Armors your fruit"), L.T("Bomba yollar", "Sends bombs"), L.T("Bardağını çalar", "Steals your cups") }[(int)f];
        public static (string icon, string name, string text) Of(DevMutfak.Core.Perk p) { switch (p) { case DevMutfak.Core.Perk.Big: return ("food0", L.T("Sulu meyve", "Juicy fruit"), L.T("Her meyveden 1,4 kat su", "1.4x juice from fruit")); case DevMutfak.Core.Perk.Gold: return ("star", L.T("Altın kazan", "Golden pot"), L.T("Her 3. pişirme altın bardak", "Every 3rd batch is golden")); case DevMutfak.Core.Perk.Calm: return ("serve", L.T("Sakin misafir", "Calm guests"), L.T("Misafirler çok daha uzun bekler", "Guests wait much longer")); case DevMutfak.Core.Perk.Sharp: return ("knife", L.T("Körelmez bıçak", "Ever-sharp"), L.T("Bugün bıçağın hiç körelmez", "Your knife never dulls")); case DevMutfak.Core.Perk.Final: return ("rage", L.T("Uzun final", "Long finale"), L.T("x2 bardak son 20 saniye", "x2 cups for the last 20 s")); default: return ("bell", L.T("Dev dost", "Giant friend"), L.T("Gün ortasında dev gelir", "A giant drops by midday")); } }
        /// <summary>Sahneli günde etkisi değişen güçler.</summary>
        public static (string icon, string name, string text) For(DevMutfak.Core.Perk p, bool staged)
        {
            var c = Of(p); if (!staged) return c; switch (p) { case DevMutfak.Core.Perk.Final: return (c.icon, c.name, L.T("Final 4 saniye uzar", "The finale lasts 4 s longer")); case DevMutfak.Core.Perk.Calm: return ("knife", L.T("Bol zaman", "Extra time"), L.T("Kesmeye 3 saniye fazla", "3 more seconds to slice")); case DevMutfak.Core.Perk.Sharp: return ("stone", c.name, c.text); case DevMutfak.Core.Perk.Giant: return (c.icon, c.name, L.T("Finale dev misafir gelir", "A giant guest joins the finale")); default: return c; }
        }
        /// <summary>Kostüm: yendiğin rakibin kıyafeti. 0 kendi kıyafetin.</summary>
        public static int Dress; public static string HeroModel => Dress == 0 ? "hero" : Model[Dress]; public static int Foe = -1; /* rakiple aynı kostümdeysek yüzümüz kendi yüzümüz kalır */ public static string HeroFace => Dress != 0 && Dress == Foe ? "face_hero" : "face_" + HeroModel;
        // bıçak kademeleri: gözle görülür
        private static readonly string[] Blade = { "#f4f9ff", "#ffcf3f", "#ff7a2a", "#5fd8ff", "#ff6fd0" }; public static int Tier(int l) => l < 2 ? 0 : l < 4 ? 1 : l < 6 ? 2 : l < 8 ? 3 : 4; public static bool Skin, CupKnife; public static Color BladeColor(int l) => CupKnife ? Art.Hex("#ffd23f") : Skin ? Art.Hex("#ff5a2a") : Art.Hex(Blade[Tier(l)]); public static string BladeName(int l) => new[] { L.T("Çelik bıçak", "Steel knife"), L.T("Altın bıçak!", "Golden knife!"), L.T("Alev bıçağı!", "Flame knife!"), L.T("Buz bıçağı!", "Ice knife!"), L.T("Yıldız bıçağı!", "Star knife!") }[Tier(l)];
    }

    /// <summary>Kısa metin: Türkçe ve İngilizce kodda, öbür diller Resources/lang/kod.txt içinde (İngilizce metin = çeviri; # sayı). Listede olmayan telefon dili İngilizce görür; Türkçe yalnız Türkçe telefonda.</summary>
    public static class L
    {
        public static readonly string[] Codes = { "tr", "en", "de", "es", "fr", "pt" }; public static string Code { get; private set; } = "tr"; public static bool Turkish => Code == "tr";
        public static readonly HashSet<string> Missing = new HashSet<string>(); private static readonly Dictionary<string, string> Map = new Dictionary<string, string>();
        public static void Use(string code)
        {
            Code = Array.IndexOf(Codes, code) < 0 ? "en" : code; Map.Clear(); if (Code == "tr" || Code == "en") return; var t = Resources.Load<TextAsset>("lang/" + Code); if (!t) return;
            foreach (var l in System.Text.Encoding.UTF8.GetString(t.bytes).Split('\n')) { int i = l.IndexOf(" = ", StringComparison.Ordinal); if (i > 0) Map[l.Substring(0, i)] = l.Substring(i + 3).TrimEnd('\r'); }
        }
        public static string Phone() { switch (Application.systemLanguage) { case SystemLanguage.Turkish: return "tr"; case SystemLanguage.German: return "de"; case SystemLanguage.Spanish: return "es"; case SystemLanguage.French: return "fr"; case SystemLanguage.Portuguese: return "pt"; default: return "en"; } }
        public static string T(string tr, string en)
        {
            if (Code == "tr") return tr; if (Code == "en") return en; var n = new List<string>(); var k = new System.Text.StringBuilder(); for (int i = 0; i < en.Length;) { if (!char.IsDigit(en[i])) { k.Append(en[i++]); continue; } int j = i; while (j < en.Length && char.IsDigit(en[j])) j++; n.Add(en.Substring(i, j - i)); k.Append('#'); i = j; }
            if (!Map.TryGetValue(k.ToString(), out var v)) { Missing.Add(k.ToString()); return en; } if (n.Count == 0) return v; var o = new System.Text.StringBuilder(); int q = 0; foreach (char c in v) if (c == '#' && q < n.Count) o.Append(n[q++]); else o.Append(c); return o.ToString();
        }
        /// <summary>Ondalık ayracı: İngilizce nokta, öbürleri virgül.</summary>
        public static string Comma => Code == "en" ? "." : ",";
    }

    /// <summary>Fiyatlar mağazadan yerel para birimiyle gelir. Mağaza bağlanana kadar temsili fiyat gösterilir; Türkiye'de her zaman TL.</summary>
    public static class Store
    {
        private static readonly string[] Usd = { "1.99", "4.99", "0.99", "2.99", "0.99", "2.99", "2.99", "0.99", "2.99", "2.99", "1.99" }, Try = { "59,99", "129,99", "29,99", "89,99", "29,99", "89,99", "89,99", "29,99", "89,99", "89,99", "59,99" };
        public static string Price(DevMutfak.Core.Item i) { var p = Shopping.P?.Price(DevMutfak.Core.Progress.Key(i)); if (!string.IsNullOrEmpty(p)) return p; if (!App.TestBuild) return "…"; int k = (int)i; return L.Turkish ? "\u20BA" + Try[k] : L.Code == "en" ? "$" + Usd[k] : L.Code == "pt" ? "US$ " + Usd[k].Replace('.', ',') : Usd[k].Replace('.', ',') + " \u20AC"; }
    }
}
