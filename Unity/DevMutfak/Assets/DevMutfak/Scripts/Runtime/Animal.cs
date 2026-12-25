using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Koddan çizilen altı müşteri: tavşan, ayı, kedi, kurbağa, panda, civciv. Göz kırpar, sabrı azalınca kaş çatar.</summary>
    public sealed class Animal
    {
        public const int Kinds = 6;
        public static readonly string[] Main = { "#fff4f0", "#c98552", "#ffae42", "#6fd35f", "#ffffff", "#ffe04a", "#a8693a" }, Second = { "#ffb3c4", "#f3cfa0", "#fff0d0", "#e4ffc4", "#35304a", "#ff9b2f", "#f7cfa3" }; public const int Monkey = 6;
        // gövde x,y,z · kafa x,y,z · kafa yüksekliği
        private static readonly float[][] P = { new[] { .4f, .48f, .38f, .46f, .43f, .42f, 1.12f }, new[] { .56f, .56f, .5f, .55f, .48f, .48f, 1.16f }, new[] { .41f, .47f, .39f, .53f, .43f, .44f, 1.1f }, new[] { .52f, .42f, .46f, .59f, .38f, .47f, 1f }, new[] { .55f, .54f, .5f, .57f, .49f, .48f, 1.15f }, new[] { .49f, .45f, .46f, .43f, .4f, .41f, 1.02f }, new[] { .4f, .46f, .37f, .5f, .45f, .43f, 1.1f } };

        public readonly int Kind; public readonly Transform Root, Body, Hold; public float Squash, SquashV, Sad, Joy; public readonly float Phase;
        private readonly Transform[] _eye = new Transform[2], _brow = new Transform[2], _arm = new Transform[2], _ear = new Transform[2]; private readonly Transform _mouth; private float _blink = 2;

        // ---- yumurtadan çıkan sekiz dost: tanıdık gövde, kendine özgü renk ve süs ----
        public static readonly string[] PetTr = { "Çizgi", "Yıldız", "Alev", "Benek", "Işıl", "Kabuk", "Kartopu", "Altın" }, PetEn = { "Stripy", "Sparkle", "Blaze", "Dotty", "Glowy", "Shelly", "Snowy", "Goldie" };
        private static readonly int[] Shape = { 2, 1, 3, 1, 5, 3, 0, 4 }; public static readonly string[] PetMain = { "#ff8a3a", "#fff4fb", "#2fc7a0", "#fffaf0", "#7fdcff", "#a5e06a", "#dff3ff", "#ffcf3f" }; private static readonly string[] PetTwo = { "#fff0d0", "#ffc4e6", "#fff2a0", "#ffb3c4", "#ffe27a", "#f4ffd0", "#8fd0ff", "#fff3c0" };
        public readonly int Pet = -1;
        public Animal(int kind, Transform parent, int pet = -1)
        {
            Pet = pet; if (pet >= 0) kind = Shape[pet];
            Kind = kind; Phase = kind * 1.7f + Random.value * 3; Root = Art.Node("hayvan" + kind, parent); Art.Contact(Root, 0, .015f, 0, 1.75f, 1.5f); Body = Art.Node("beden", Root);
            Color m = Art.Hex(pet >= 0 ? PetMain[pet] : Main[kind]), m2 = Art.Hex(pet >= 0 ? PetTwo[pet] : Second[kind]), dk = Art.Hex("#1d1216"), white = Art.Hex("#fffdf6"); var p = P[kind]; float bx = p[0], by = p[1], bz = p[2], hx = p[3], hy = p[4], hz = p[5], H = p[6], g = kind == 3 ? .5f : .06f;
            bool rabbit = kind == 0, bear = kind == 1, cat = kind == 2, frog = kind == 3, panda = kind == 4, chick = kind == 5, ape = kind == Monkey; _hy = p[4]; _hz = p[5]; _hh = p[6]; _hx = p[3]; _bz = p[2];
            var k = new MeshMaker(); k.Ball(m, g, 0, .5f, 0, bx, by, bz, seg: 22).Ball(panda ? m : m2, g, 0, .46f, .1f, bx * .74f, by * .76f, bz * .9f, seg: 18);
            if (panda) k.Ball(m2, g, 0, .66f, -.01f, bx * .99f, by * .56f, bz * 1.01f, seg: 18);
            k.Ball(m, g, 0, H, 0, hx, hy, hz, seg: 24);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(panda || chick ? m2 : m, g, s * bx * .44f, .08f, .13f, rabbit ? .15f : .18f, .1f, rabbit ? .29f : .22f, seg: 12);
                if (bear || panda) { k.Ball(panda ? m2 : m, g, s * hx * .72f, H + hy * .76f, -.02f, .18f, .18f, .11f, seg: 12); if (bear) k.Ball(m2, g, s * hx * .72f, H + hy * .76f, .06f, .1f, .1f, .06f, seg: 10); }
                if (ape) k.Ball(m, g, s * .5f, H + .04f, -.02f, .19f, .21f, .09f, seg: 14).Ball(m2, g, s * .51f, H + .04f, .05f, .11f, .13f, .05f, seg: 12).Ball(m2, g, s * .16f, H + .07f, hz * .8f, .19f, .2f, .1f, seg: 14);
                if (cat)
                {
                    k.Rod(m, g, s * .31f, H + .44f, 0, 0, .19f, .36f, Art.Rot(0, 0, -s * .28f), 16, .6f).Rod(Art.Hex("#f7b7a8"), g, s * .31f, H + .42f, .07f, 0, .11f, .24f, Art.Rot(0, 0, -s * .28f), 12, .5f);
                    foreach (int q in new[] { -1, 1 }) k.Rod(white, .1f, s * .42f, H - .1f + q * .035f, .36f, .005f, .007f, .34f, Art.Rot(0, -s * .5f, Mathf.PI / 2 + s * q * .16f), 5);
                }
                if (frog) k.Ball(m, g, s * .29f, H + .32f, .08f, .2f, seg: 14);
                if (panda) k.Ball(m2, g, s * .21f, H + .03f, hz * .8f, .16f, .18f, .09f, Art.Rot(0, 0, s * .35f), 14);
                k.Ball(Color.Lerp(m, Art.Hex("#f08a86"), .6f), .05f, s * hx * .68f, H - .12f, hz * .66f, .095f, .055f, .05f, seg: 10);
            }
            if (ape) { k.Ball(m2, g, 0, H - .17f, hz * .82f, .3f, .18f, .16f, seg: 16); for (int i = 0; i < 8; i++) { float t = i / 7f; k.Ball(m, g, .18f + .42f * Mathf.Sin(t * 2.6f), .3f + t * .95f, -.38f - .16f * Mathf.Sin(t * 3), .07f, seg: 10); } k.Ball(m, g, 0, H + hy + .03f, 0, .07f, .13f, .05f, seg: 8); } float nz = hz + (ape ? .13f : bear || panda ? .1f : .005f);
            if (chick) { k.Rod(Art.Hex("#f0912c"), .4f, 0, H - .07f, hz + .05f, 0, .12f, .2f, Art.Rot(Mathf.PI / 2, 0, 0), 14, .6f); for (int i = 0; i < 3; i++) k.Ball(m, g, (i - 1) * .07f, H + hy + .06f, 0, .045f, .15f, .045f, Art.Rot(0, 0, -(i - 1) * .45f), 8); }
            else { if (bear || panda) k.Ball(panda ? m : m2, g, 0, H - .13f, hz * .84f, .2f, .15f, .15f, seg: 14); if (!frog) k.Ball(rabbit || cat ? Art.Hex("#e07a86") : dk, .7f, 0, H - .06f, nz, .06f, .042f, .04f, seg: 10); }
            if (rabbit) k.Ball(m2, g, 0, .34f, -bz, .15f, seg: 10);
            if (cat) { for (int i = 0; i < 6; i++) { float t = i / 5f; k.Ball(m, g, .5f * Mathf.Sin(t * 2.2f), .3f + t * .75f, -.36f - .2f * Mathf.Sin(t * 3), .085f, seg: 10); } foreach (float q in new[] { -.16f, 0, .16f }) k.Ball(Art.Hex("#d9812a"), g, q, H + hy * .86f, .12f, .03f, .1f, .14f, Art.Rot(.9f, 0, 0), 8); }
            if (pet >= 0) Ornament(k, pet, bx, by, bz, hx, hy, hz, H); Art.Put(Art.Node("govde", Body), k.Build("hayvan"), Art.Lit);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; float ex = frog ? s * .29f : chick ? s * .17f : s * .2f, ey = H + (frog ? .35f : chick ? .06f : .05f), ez = frog ? .21f : hz * (chick ? .9f : .89f), ew = frog ? .125f : chick ? .085f : .095f, eh = frog ? .14f : chick ? .105f : .12f;
                var e = new MeshMaker(); if (frog || panda) e.Ball(white, .8f, 0, 0, 0, ew, eh, .07f, seg: 14).Ball(dk, .95f, 0, 0, .045f, ew * .68f, eh * .72f, .045f, seg: 12); else e.Ball(dk, .95f, 0, 0, 0, ew, eh, .065f, seg: 14);
                e.Ball(Color.white, 0, .032f, .045f, .068f, .03f, .034f, .018f, seg: 8).Ball(Color.white, 0, -.03f, -.035f, .068f, .014f, .016f, .01f, seg: 6); _eye[i] = Art.Model("goz", Body, e, ex, ey, ez, false);
                _brow[i] = Art.Model("kas", Body, new MeshMaker().Ball(dk, .3f, 0, 0, 0, .085f, .019f, .02f, seg: 8), ex, ey + eh + .07f, ez + .02f, false);
                var arm = new MeshMaker().Ball(panda ? m2 : m, g, 0, -.17f, .06f, chick ? .1f : .12f, .25f, chick ? .2f : .13f, seg: 12); _arm[i] = Art.Model("kol", Body, arm, s * bx * .86f, .72f, .05f);
                if (rabbit) { _ear[i] = Art.Model("kulak", Body, new MeshMaker().Ball(m, g, 0, .36f, 0, .125f, .44f, .085f, seg: 14).Ball(m2, g, 0, .36f, .055f, .07f, .33f, .05f, seg: 12), s * .19f, H + .3f, -.02f); }
            }
            if (!chick) { _mouth = Art.Model("agiz", Body, new MeshMaker().Ring(dk, .4f, 0, 0, 0, frog ? .2f : .075f, .018f, null, .5f, 14), 0, H - (frog ? .06f : .115f), frog ? hz * .93f : nz - .01f, false); if (frog) _mouth.localScale = new Vector3(1, .5f, 1); }
            Hold = Art.Node("el", Body, .02f, .26f, .66f);
        }

        private static void Ornament(MeshMaker k, int pet, float bx, float by, float bz, float hx, float hy, float hz, float H)
        {
            Color dk = Art.Hex("#3a2030"), gold = Art.Hex("#ffc93c"); switch (pet)
            {
                case 0: foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { k.Ball(dk, .1f, s * hx * .93f, H + .12f - i * .13f, .06f, .05f, .035f, .16f, seg: 8); k.Ball(dk, .1f, s * bx * .94f, .66f - i * .16f, 0, .05f, .035f, .2f, seg: 8); } for (int i = 0; i < 3; i++) k.Ball(dk, .1f, (i - 1) * .13f, H + hy * .9f, .1f, .035f, .07f, .14f, Art.Rot(.7f, 0, 0), 8); break;
                case 1: k.Rod(gold, 1, 0, H + hy + .2f, .16f, 0, .1f, .5f, Art.Rot(.25f, 0, 0), 12); string[] rb = { "#ff5a8a", "#ffb02e", "#7ee05a", "#3ec6ff", "#a06bff" }; for (int i = 0; i < 5; i++) k.Ball(Art.Hex(rb[i]), .3f, 0, H + hy * (.95f - i * .32f), -.12f - .1f * i, .15f, .16f, .14f, seg: 10); break;
                case 2: foreach (int s in new[] { -1, 1 }) { k.Ball(Art.Hex("#ff9b2f"), .3f, s * .78f, .86f, -.22f, .4f, .26f, .05f, Art.Rot(0, s * .4f, s * .55f), 12).Rod(Art.Hex("#fff2a0"), .4f, s * .2f, H + hy + .16f, -.1f, 0, .08f, .3f, Art.Rot(-.3f, 0, -s * .3f), 10); } for (int i = 0; i < 4; i++) k.Rod(Art.Hex("#ff9b2f"), .3f, 0, H + .3f - i * .26f, -hz * (.75f + .08f * i), 0, .1f, .22f, Art.Rot(-1.1f, 0, 0), 8); break;
                case 3: foreach (var q in new[] { new Vector3(-.36f, .34f, .28f), new Vector3(.4f, .16f, .2f), new Vector3(.1f, .44f, -.05f), new Vector3(-.5f, -.05f, .05f) }) k.Ball(dk, .1f, q.x, H + q.y * .95f, q.z, .12f, .11f, .1f, seg: 10); foreach (var q in new[] { new Vector3(-.42f, .62f, .24f), new Vector3(.46f, .42f, .16f), new Vector3(.34f, .78f, .26f) }) k.Ball(dk, .1f, q.x, q.y, q.z, .13f, .12f, .12f, seg: 10); break;
                case 4: k.Rod(Art.Hex("#ffe27a"), .5f, 0, H + hy + .2f, 0, .02f, .025f, .36f, null, 6).Ball(Art.Hex("#fff27a"), 1, 0, H + hy + .44f, 0, .13f, seg: 12); for (int i = 0; i < 6; i++) { float a = i * 1.05f; k.Ball(Art.Hex("#fff9c8"), 1, Mathf.Sin(a) * bx * .9f, .4f + .1f * (i % 3), Mathf.Cos(a) * bz * .9f, .06f, seg: 6); } break;
                case 5: k.Ball(Art.Hex("#8a5a33"), .4f, 0, .58f, -.2f, .62f, .56f, .42f, seg: 20).Ring(Art.Hex("#e0b45e"), .4f, 0, .58f, -.06f, .56f, .07f, null, 1, 26); for (int i = 0; i < 5; i++) { float a = i * 1.257f; k.Ball(Art.Hex("#b07a45"), .4f, Mathf.Cos(a) * .3f, .58f + Mathf.Sin(a) * .28f, -.53f, .14f, .14f, .07f, seg: 8); } break;
                case 6: k.Ring(Art.Hex("#e4473c"), .1f, 0, .82f, 0, .36f, .1f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 22).Box(Art.Hex("#e4473c"), .1f, .2f, .6f, .42f, .16f, .4f, .07f, .03f, Art.Rot(-.15f, 0, .1f)); for (int i = 0; i < 3; i++) k.Ball(Color.white, .1f, (i - 1) * .2f, H + hy * .96f, 0, .14f, .09f, .14f, seg: 8); break;
                default: k.Rod(gold, 1, 0, H + hy + .06f, 0, .26f, .24f, .16f, null, 16); for (int i = 0; i < 5; i++) { float a = i * 1.257f; k.Rod(gold, 1, Mathf.Cos(a) * .23f, H + hy + .2f, Mathf.Sin(a) * .23f, 0, .08f, .2f, null, 8).Ball(Art.Hex(i % 2 == 0 ? "#e4473c" : "#3ec6ff"), 1, Mathf.Cos(a) * .25f, H + hy + .06f, Mathf.Sin(a) * .25f, .045f, seg: 6); } break;
            }
        }

        /// <summary>Sevinirken de gözleri açık kalır (yakın çekim).</summary>
        public bool Wide; public void Kick(float v) => SquashV += v;
        private float _hx, _hy, _hz, _hh, _bz; private Transform _extra; private int _look = 100;
        /// <summary>Büyüme aşaması (1–3) ve kostüm (0 yok, 1 parti şapkası, 2 gözlük, 3 pelerin).</summary>
        public void Dress(int stage, int wear)
        {
            int key = stage * 10 + wear; if (key == _look) return; _look = key; if (_extra) Object.Destroy(_extra.gameObject); _extra = null; if (stage < 2 && wear == 0) return; var k = new MeshMaker(); Color gold = Art.Hex("#ffc93c"), red = Art.Hex("#ff4f7e"), ink = Art.Hex("#241a30");
            if (stage >= 2 && Pet != 6) { k.Ring(stage == 3 ? Art.Hex("#6b3fd1") : red, .2f, 0, .8f, 0, .36f, .07f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 24); if (stage == 2) foreach (int s in new[] { -1, 1 }) k.Ball(red, .2f, s * .15f, .72f, .42f, .13f, .1f, .06f, Art.Rot(0, 0, s * .35f), 10); }
            if (stage == 3) k.Rod(gold, 1, 0, .62f, .5f, .15f, .15f, .06f, Art.Rot(Mathf.PI / 2, 0, 0), 20).Ball(Art.Hex("#fff3b8"), 1, 0, .62f, .54f, .07f, .07f, .03f, seg: 8);
            float top = _hh + _hy; if (wear == 1) { var tilt = Art.Rot(0, 0, -.32f); k.Rod(Art.Hex("#5cc4ff"), .3f, .2f, top + .2f, 0, 0, .23f, .6f, tilt, 18).Ball(Art.Hex("#ff5fa8"), .3f, .3f, top + .5f, 0, .1f, seg: 10).Rod(gold, .6f, .12f, top - .06f, 0, .25f, .25f, .07f, tilt, 18); foreach (float q in new[] { -.1f, .06f, .2f }) k.Ball(Color.white, .3f, .2f + q * .3f, top + .15f + q, .15f - q * .3f, .045f, seg: 8); }
            if (wear == 2) { float ey = Kind == 3 ? _hh + .35f : _hh + .06f, ez = Kind == 3 ? .33f : _hz + .03f; foreach (int s in new[] { -1, 1 }) k.Ball(ink, 1, s * (Kind == 3 ? .29f : .2f), ey, ez, .19f, .15f, .06f, seg: 16).Ball(Color.white, .9f, s * (Kind == 3 ? .29f : .2f) - .06f, ey + .05f, ez + .05f, .05f, .025f, .015f, Art.Rot(0, 0, .5f), 8); k.Box(ink, .8f, 0, ey + .03f, ez, .2f, .05f, .05f, .02f); }
            if (wear == 3) { for (int i = 0; i < 6; i++) { float t = i / 5f; k.Box(red, .15f, 0, .82f - t * .72f, -_bz - .06f - t * .22f, .5f + t * .55f, .18f, .06f, .03f, Art.Rot(-.3f, 0, 0)); } k.Ball(gold, 1, 0, .8f, _bz * .7f + .1f, .08f, seg: 10).Ring(red, .2f, 0, .82f, 0, .37f, .05f, Art.Rot(Mathf.PI / 2, 0, 0), 1, 22); }
            _extra = Art.Model("sus", Body, k);
        }
        public static float Grown(int stage) => stage >= 3 ? 1.36f : stage == 2 ? 1.17f : 1;

        /// <summary>reach: bardak tutarken kollar öne gelir.</summary>
        public void Tick(float dt, float time, bool reach)
        {
            SquashV += (-230 * Squash - 12 * SquashV) * dt; Squash += SquashV * dt; float q = Mathf.Clamp(Squash, -.3f, .3f), br = Mathf.Sin(time * 2.4f + Phase) * .012f;
            Body.localScale = new Vector3(1 - q * .6f - br, 1 + q + br, 1 - q * .6f - br);
            _blink -= dt; if (_blink < -.14f) _blink = Random.Range(1.6f, 4.6f); float open = _blink < 0 ? Mathf.Abs(_blink + .07f) / .07f : 1;
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; _eye[i].localScale = new Vector3(1, Joy > .5f && !Wide ? .32f : Mathf.Max(.08f, open) * (1 - .22f * Sad), 1);
                _brow[i].gameObject.SetActive(Sad > .1f); _brow[i].localRotation = Art.Q(0, 0, s * (.12f - .62f * Sad));
                _arm[i].localRotation = reach ? Art.Q(-1.1f, 0, -s * .35f) : Art.Q(Joy > .5f ? -2.4f : Mathf.Sin(time * 2 + Phase) * .06f, 0, s * .45f);
                if (_ear[i]) _ear[i].localRotation = Art.Q(-.05f - Sad * .75f + Mathf.Sin(time * 2 + i + Phase) * .06f, 0, -s * .16f);
            }
            if (_mouth) _mouth.localRotation = Art.Q(0, 0, Sad > .5f ? 0 : Mathf.PI);
        }
    }
}
