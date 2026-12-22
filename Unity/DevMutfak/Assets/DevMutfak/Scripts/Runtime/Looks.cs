using UnityEngine;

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
        public static (string icon, string name, string text) Of(DevMutfak.Core.Perk p) { switch (p) { case DevMutfak.Core.Perk.Big: return ("food0", L.T("Dev meyve", "Giant fruit"), L.T("Her meyveden 1,4 kat su", "1.4x juice from fruit")); case DevMutfak.Core.Perk.Gold: return ("star", L.T("Altın kazan", "Golden pot"), L.T("Her 3. pişirme altın bardak", "Every 3rd batch is golden")); case DevMutfak.Core.Perk.Calm: return ("serve", L.T("Sakin misafir", "Calm guests"), L.T("Misafirler çok daha uzun bekler", "Guests wait much longer")); case DevMutfak.Core.Perk.Sharp: return ("knife", L.T("Körelmez bıçak", "Ever-sharp"), L.T("Bugün bıçağın hiç körelmez", "Your knife never dulls")); case DevMutfak.Core.Perk.Final: return ("rage", L.T("Uzun final", "Long finale"), L.T("x2 bardak son 20 saniye", "x2 cups for the last 20 s")); default: return ("bell", L.T("Dev dost", "Giant friend"), L.T("Gün ortasında dev gelir", "A giant drops by midday")); } }
        // bıçak kademeleri: gözle görülür
        private static readonly string[] Blade = { "#f4f9ff", "#ffcf3f", "#ff7a2a", "#5fd8ff", "#ff6fd0" }; public static int Tier(int l) => l < 2 ? 0 : l < 4 ? 1 : l < 6 ? 2 : l < 8 ? 3 : 4; public static Color BladeColor(int l) => Art.Hex(Blade[Tier(l)]); public static string BladeName(int l) => new[] { L.T("Çelik bıçak", "Steel knife"), L.T("Altın bıçak!", "Golden knife!"), L.T("Alev bıçağı!", "Flame knife!"), L.T("Buz bıçağı!", "Ice knife!"), L.T("Yıldız bıçağı!", "Star knife!") }[Tier(l)];
    }

    /// <summary>İki dilli kısa metin. Tam yerelleştirme akşam ekranıyla gelecek.</summary>
    public static class L
    {
        public static bool Turkish = true;
        public static string T(string tr, string en) => Turkish ? tr : en;
    }
}
