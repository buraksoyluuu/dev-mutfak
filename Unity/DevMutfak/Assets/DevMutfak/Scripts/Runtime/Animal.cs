using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Koddan çizilen altı müşteri: tavşan, ayı, kedi, kurbağa, panda, civciv. Göz kırpar, sabrı azalınca kaş çatar.</summary>
    public sealed class Animal
    {
        public const int Kinds = 6;
        public static readonly string[] Main = { "#fff4f0", "#c98552", "#ffae42", "#6fd35f", "#ffffff", "#ffe04a" }, Second = { "#ffb3c4", "#f3cfa0", "#fff0d0", "#e4ffc4", "#35304a", "#ff9b2f" };
        // gövde x,y,z · kafa x,y,z · kafa yüksekliği
        private static readonly float[][] P = { new[] { .4f, .48f, .38f, .46f, .43f, .42f, 1.12f }, new[] { .56f, .56f, .5f, .55f, .48f, .48f, 1.16f }, new[] { .41f, .47f, .39f, .53f, .43f, .44f, 1.1f }, new[] { .52f, .42f, .46f, .59f, .38f, .47f, 1f }, new[] { .55f, .54f, .5f, .57f, .49f, .48f, 1.15f }, new[] { .49f, .45f, .46f, .43f, .4f, .41f, 1.02f } };

        public readonly int Kind; public readonly Transform Root, Body, Hold; public float Squash, SquashV, Sad, Joy; public readonly float Phase;
        private readonly Transform[] _eye = new Transform[2], _brow = new Transform[2], _arm = new Transform[2], _ear = new Transform[2]; private readonly Transform _mouth; private float _blink = 2;

        public Animal(int kind, Transform parent)
        {
            Kind = kind; Phase = kind * 1.7f + Random.value * 3; Root = Art.Node("hayvan" + kind, parent); Art.Contact(Root, 0, .015f, 0, 1.75f, 1.5f); Body = Art.Node("beden", Root);
            Color m = Art.Hex(Main[kind]), m2 = Art.Hex(Second[kind]), dk = Art.Hex("#1d1216"), white = Art.Hex("#fffdf6"); var p = P[kind]; float bx = p[0], by = p[1], bz = p[2], hx = p[3], hy = p[4], hz = p[5], H = p[6], g = kind == 3 ? .5f : .06f;
            bool rabbit = kind == 0, bear = kind == 1, cat = kind == 2, frog = kind == 3, panda = kind == 4, chick = kind == 5;
            var k = new MeshMaker(); k.Ball(m, g, 0, .5f, 0, bx, by, bz, seg: 22).Ball(panda ? m : m2, g, 0, .46f, .1f, bx * .74f, by * .76f, bz * .9f, seg: 18);
            if (panda) k.Ball(m2, g, 0, .66f, -.01f, bx * .99f, by * .56f, bz * 1.01f, seg: 18);
            k.Ball(m, g, 0, H, 0, hx, hy, hz, seg: 24);
            foreach (int s in new[] { -1, 1 })
            {
                k.Ball(panda || chick ? m2 : m, g, s * bx * .44f, .08f, .13f, rabbit ? .15f : .18f, .1f, rabbit ? .29f : .22f, seg: 12);
                if (bear || panda) { k.Ball(panda ? m2 : m, g, s * hx * .72f, H + hy * .76f, -.02f, .18f, .18f, .11f, seg: 12); if (bear) k.Ball(m2, g, s * hx * .72f, H + hy * .76f, .06f, .1f, .1f, .06f, seg: 10); }
                if (cat)
                {
                    k.Rod(m, g, s * .31f, H + .44f, 0, 0, .19f, .36f, Art.Rot(0, 0, -s * .28f), 16, .6f).Rod(Art.Hex("#f7b7a8"), g, s * .31f, H + .42f, .07f, 0, .11f, .24f, Art.Rot(0, 0, -s * .28f), 12, .5f);
                    foreach (int q in new[] { -1, 1 }) k.Rod(white, .1f, s * .42f, H - .1f + q * .035f, .36f, .005f, .007f, .34f, Art.Rot(0, -s * .5f, Mathf.PI / 2 + s * q * .16f), 5);
                }
                if (frog) k.Ball(m, g, s * .29f, H + .32f, .08f, .2f, seg: 14);
                if (panda) k.Ball(m2, g, s * .21f, H + .03f, hz * .8f, .16f, .18f, .09f, Art.Rot(0, 0, s * .35f), 14);
                k.Ball(Color.Lerp(m, Art.Hex("#f08a86"), .6f), .05f, s * hx * .68f, H - .12f, hz * .66f, .095f, .055f, .05f, seg: 10);
            }
            float nz = hz + (bear || panda ? .1f : .005f);
            if (chick) { k.Rod(Art.Hex("#f0912c"), .4f, 0, H - .07f, hz + .05f, 0, .12f, .2f, Art.Rot(Mathf.PI / 2, 0, 0), 14, .6f); for (int i = 0; i < 3; i++) k.Ball(m, g, (i - 1) * .07f, H + hy + .06f, 0, .045f, .15f, .045f, Art.Rot(0, 0, -(i - 1) * .45f), 8); }
            else { if (bear || panda) k.Ball(panda ? m : m2, g, 0, H - .13f, hz * .84f, .2f, .15f, .15f, seg: 14); if (!frog) k.Ball(rabbit || cat ? Art.Hex("#e07a86") : dk, .7f, 0, H - .06f, nz, .06f, .042f, .04f, seg: 10); }
            if (rabbit) k.Ball(m2, g, 0, .34f, -bz, .15f, seg: 10);
            if (cat) { for (int i = 0; i < 6; i++) { float t = i / 5f; k.Ball(m, g, .5f * Mathf.Sin(t * 2.2f), .3f + t * .75f, -.36f - .2f * Mathf.Sin(t * 3), .085f, seg: 10); } foreach (float q in new[] { -.16f, 0, .16f }) k.Ball(Art.Hex("#d9812a"), g, q, H + hy * .86f, .12f, .03f, .1f, .14f, Art.Rot(.9f, 0, 0), 8); }
            Art.Put(Art.Node("govde", Body), k.Build("hayvan"), Art.Lit);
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

        public void Kick(float v) => SquashV += v;

        /// <summary>reach: bardak tutarken kollar öne gelir.</summary>
        public void Tick(float dt, float time, bool reach)
        {
            SquashV += (-230 * Squash - 12 * SquashV) * dt; Squash += SquashV * dt; float q = Mathf.Clamp(Squash, -.3f, .3f), br = Mathf.Sin(time * 2.4f + Phase) * .012f;
            Body.localScale = new Vector3(1 - q * .6f - br, 1 + q + br, 1 - q * .6f - br);
            _blink -= dt; if (_blink < -.14f) _blink = Random.Range(1.6f, 4.6f); float open = _blink < 0 ? Mathf.Abs(_blink + .07f) / .07f : 1;
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; _eye[i].localScale = new Vector3(1, Joy > .5f ? .32f : Mathf.Max(.08f, open) * (1 - .22f * Sad), 1);
                _brow[i].gameObject.SetActive(Sad > .1f); _brow[i].localRotation = Art.Q(0, 0, s * (.12f - .62f * Sad));
                _arm[i].localRotation = reach ? Art.Q(-1.1f, 0, -s * .35f) : Art.Q(Joy > .5f ? -2.4f : Mathf.Sin(time * 2 + Phase) * .06f, 0, s * .45f);
                if (_ear[i]) _ear[i].localRotation = Art.Q(-.05f - Sad * .75f + Mathf.Sin(time * 2 + i + Phase) * .06f, 0, -s * .16f);
            }
            if (_mouth) _mouth.localRotation = Art.Q(0, 0, Sad > .5f ? 0 : Mathf.PI);
        }
    }
}
