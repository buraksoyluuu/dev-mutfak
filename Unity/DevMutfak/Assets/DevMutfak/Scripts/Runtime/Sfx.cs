using UnityEngine;

namespace DevMutfak.Game
{
    /// <summary>Dosyasız sesler: açılışta hesaplanır (web prototipindeki tonlar).</summary>
    public sealed class Sfx
    {
        private const int Rate = 22050; private readonly AudioSource[] _s = new AudioSource[8]; private int _i; public bool Mute;
        private readonly AudioClip _cut, _thud, _blunt, _pop, _pot, _cook, _pour, _coin, _hone, _dull, _miss, _whoosh, _foam, _burst; private readonly AudioSource[] _loop = new AudioSource[4]; public bool MuteMusic; private float _duck; private readonly AudioClip[] _note = new AudioClip[8];
        private static readonly float[] Scale = { 523, 587, 659, 784, 880, 1047, 1175, 1319 };

        public Sfx(GameObject host)
        {
            for (int i = 0; i < _s.Length; i++) { _s[i] = host.AddComponent<AudioSource>(); _s[i].playOnAwake = false; }
            var r = new System.Random(3); float N() => (float)r.NextDouble() * 2 - 1;
            AudioClip Make(string n, float len, System.Func<float, float> f) { int c = (int)(len * Rate); var d = new float[c]; for (int i = 0; i < c; i++) { float t = i / (float)Rate; d[i] = Mathf.Clamp(f(t) * Mathf.Min(1, (len - t) * 60), -1, 1); } var a = AudioClip.Create(n, c, 1, Rate, false); a.SetData(d, 0); return a; }
            float Env(float t, float len) => Mathf.Exp(-t * 6.5f / len); float Sweep(float a, float b, float t, float len) => Mathf.Sin(2 * Mathf.PI * a * len / Mathf.Log(b / a) * (Mathf.Pow(b / a, t / len) - 1)); float lp = 0, lp2 = 0; float Band(float cut) { lp += (N() - lp) * cut; lp2 += (lp - lp2) * cut * .3f; return (lp - lp2) * 1.6f; }
            _cut = Make("kes", .2f, t => (N() * .3f * Mathf.Exp(-t * 60) + Band(.35f) * .6f * Env(t, .2f)) + Sweep(190, 55, t, .2f) * .45f * Env(t, .16f)); _thud = Make("in", .24f, t => Sweep(110, 45, t, .24f) * .6f * Env(t, .24f)); _blunt = Make("kor", .18f, t => Sweep(140, 85, t, .18f) * .4f * Env(t, .16f) + Band(.08f) * .8f * Env(t, .14f)); _pop = Make("dagil", .08f, t => Sweep(360, 720, t, .08f) * .25f * Env(t, .08f));
            _pot = Make("kazan", .16f, t => Sweep(220, 380, t, .16f) * .35f * Env(t, .16f) + Band(.2f) * .4f * Env(t, .16f)); _cook = Make("pisti", .4f, t => Sweep(330, 660, t, .4f) * .3f * Env(t, .3f) + Band(.5f) * .35f * Env(t, .4f)); _pour = Make("doldur", .14f, t => Band(.3f) * .8f * Env(t, .14f)); _coin = Make("jeton", .22f, t => (Mathf.Sin(6.283f * 1319 * t) * (t < .07f ? 1 : 0) + Mathf.Sin(6.283f * 1760 * t) * (t >= .07f ? 1 : 0)) * .22f * Env(t, .22f));
            _hone = Make("bile", .24f, t => (Band(.95f) * .7f + Sweep(1400, 2600, t, .24f) * .12f) * Env(t, .24f)); _dull = Make("koreldi", .35f, t => Mathf.Sign(Sweep(420, 140, t, .35f)) * .1f * Env(t, .35f)); _whoosh = Make("savur", .22f, t => Band(.1f + t * 2.2f) * .9f * Mathf.Sin(Mathf.PI * Mathf.Min(1, t / .22f))); _foam = Make("kopuk", .3f, t => Sweep(500, 1300, t, .3f) * .16f + Band(.6f) * .3f * Env(t, .4f)); _burst = Make("fiskir", .45f, t => Sweep(180, 900, t, .45f) * .25f * Env(t, .45f) + Band(.7f) * .6f * Env(t, .3f)); Music(host, N); _miss = Make("kustu", .3f, t => Sweep(330, 180, t, .3f) * .22f * Env(t, .3f)); for (int i = 0; i < 8; i++) { float f = Scale[i]; _note[i] = Make("nota" + i, .3f, t => (Mathf.Sin(6.283f * f * t) + .3f * Mathf.Sin(12.566f * f * t)) * .22f * Env(t, .3f)); }
        }
        /// <summary>Dört katmanlı döngü (Do–La–Fa–Sol): akış serisi arttıkça katman açılır.</summary>
        private void Music(GameObject host, System.Func<float> N)
        {
            const float beat = 60f / 112; int len = (int)(16 * beat * Rate); int[] root = { 48, 45, 41, 43 }; int[][] ch = { new[] { 60, 64, 67, 72 }, new[] { 57, 60, 64, 69 }, new[] { 60, 65, 69, 72 }, new[] { 59, 62, 67, 71 } };
            int[] lead = { 76, -1, 79, 76, 74, 72, -1, 74, 76, -1, 72, -1, 69, -1, -1, -1, 77, -1, 76, 77, 79, 81, -1, 79, 76, -1, 74, -1, 71, 74, -1, -1 }; float Hz(int m) => 440 * Mathf.Pow(2, (m - 69) / 12f);
            var d = new float[4][]; for (int i = 0; i < 4; i++) d[i] = new float[len];
            void Tone(int l, float at, float dur, float hz, float v, float decay, float h2) { int o = (int)(at * beat * Rate), n = (int)(dur * Rate); for (int i = 0; i < n; i++) { float t = i / (float)Rate, e = Mathf.Min(1, t * 200) * Mathf.Exp(-t * decay) * Mathf.Min(1, (dur - t) * 40); d[l][(o + i) % len] += v * e * (Mathf.Sin(6.2832f * hz * t) + h2 * Mathf.Sin(12.566f * hz * t)); } }
            for (int b = 0; b < 4; b++)
            {
                for (int q = 0; q < 4; q++) { Tone(0, b * 4 + q, .3f, Hz(root[b] + (q == 3 ? 7 : 0)), .5f, 7, .3f); Tone(0, b * 4 + q, .12f, 70, q % 2 == 0 ? .6f : .15f, 26, 0); }
                for (int q = 0; q < 8; q++) Tone(1, b * 4 + q * .5f, .35f, Hz(ch[b][new[] { 0, 2, 1, 3, 2, 1, 3, 2 }[q]]), .3f, 11, .5f);
            }
            for (int q = 0; q < 32; q++) { int o = (int)(q * .5f * beat * Rate), n = (int)(.05f * Rate); float v = q % 2 == 1 ? .28f : .12f, p = 0; if (q % 4 == 2) { n = (int)(.11f * Rate); v = .3f; } for (int i = 0; i < n; i++) { float x = N(); d[2][(o + i) % len] += v * (x - p) * Mathf.Exp(-i * (q % 4 == 2 ? 38f : 90f) / Rate); p = x; } }
            for (int q = 0; q < 32; q++) if (lead[q] > 0) { Tone(3, q * .5f, .5f, Hz(lead[q]), .26f, 5, .35f); Tone(3, q * .5f + .75f, .3f, Hz(lead[q]), .07f, 7, .2f); }
            for (int i = 0; i < 4; i++) { for (int k = 0; k < len; k++) d[i][k] = Mathf.Clamp(d[i][k], -1, 1); var c = AudioClip.Create("muzik" + i, len, 1, Rate, false); c.SetData(d[i], 0); var s = _loop[i] = host.AddComponent<AudioSource>(); s.playOnAwake = false; s.clip = c; s.loop = true; s.volume = 0; } foreach (var s in _loop) s.Play();
        }
        /// <summary>flow 0–1: hangi katmanlar duyulur. quiet: ara ve akşam ekranı.</summary>
        public void Flow(float flow, bool quiet, float dt) { _duck = Mathf.Lerp(_duck, quiet ? .35f : 1, Mathf.Min(1, dt * 4)); float[] on = { 1, Mathf.Clamp01(.35f + flow * 3), Mathf.Clamp01(flow * 3 - .6f), Mathf.Clamp01(flow * 3 - 1.7f) }; for (int i = 0; i < 4; i++) _loop[i].volume = Mathf.Lerp(_loop[i].volume, MuteMusic ? 0 : on[i] * .2f * _duck, Mathf.Min(1, dt * 3)); }
        public void Whoosh() => Play(_whoosh, .8f, Random.Range(.95f, 1.1f)); public void Foam() { Play(_foam, .8f); Note(5, .5f, .05f); } public void Burst() { Play(_burst); Chord(2, 4, 7); } public void Stir(float k) => Play(_pot, .45f, .7f + k * .9f);
        private void Play(AudioClip c, float v = 1, float pitch = 1, float delay = 0) { if (Mute) return; var s = _s[_i++ % _s.Length]; s.clip = c; s.volume = v; s.pitch = pitch; if (delay > 0) s.PlayDelayed(delay); else s.Play(); }
        public void Note(int i, float v = 1, float delay = 0) => Play(_note[Mathf.Clamp(i, 0, 7)], v, 1, delay);
        public void Chord(params int[] n) { for (int i = 0; i < n.Length; i++) Note(n[i], .9f, i * .09f); }
        public void Cut(int combo) { Play(_cut); Note(Mathf.Min(7, combo), .4f, .03f); }
        public void Thud() => Play(_thud); public void Blunt() => Play(_blunt); public void Pop() => Play(_pop, .7f, Random.Range(.85f, 1.2f)); public void Pot(float k) => Play(_pot, .9f, .8f + k * .8f); public void Cooked() => Play(_cook);
        public void Pour(float fill, bool me) { Play(_pour, me ? .8f : .3f, .9f + fill * .5f); Note((int)(fill * 5), me ? .6f : .2f); } public void Coin() => Play(_coin, .5f); public void Hone(int n) => Play(_hone, 1, .8f + n * .2f); public void Dull() => Play(_dull); public void Miss() => Play(_miss, .6f);
    }
}
