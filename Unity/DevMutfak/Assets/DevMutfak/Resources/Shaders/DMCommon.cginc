// Ortak ışık, gürültü ve renk eğrisi. Bütün 3B gölgeleyiciler bunu kullanır.
#ifndef DM_COMMON
#define DM_COMMON
float3 h3(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
float n3(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f);
    return lerp(lerp(lerp(h3(i).x, h3(i + float3(1, 0, 0)).x, f.x), lerp(h3(i + float3(0, 1, 0)).x, h3(i + float3(1, 1, 0)).x, f.x), f.y),
                lerp(lerp(h3(i + float3(0, 0, 1)).x, h3(i + float3(1, 0, 1)).x, f.x), lerp(h3(i + float3(0, 1, 1)).x, h3(i + float3(1, 1, 1)).x, f.x), f.y), f.z);
}
// Rengi soldurmayan ton eğrisi: yalnız çok parlak yerler yumuşar.
float3 dmTone(float3 c)
{
    float p = max(c.r, max(c.g, c.b)); if (p < .74) return c;
    float n = 1. - .0676 / (p + .26 - .74); c *= n / p;
    return lerp(c, n.xxx, 1. - 1. / (.12 * (p - n) + 1.));
}
// Stüdyo yansıması: dokusuz, ucuz ortam ışığı.
float3 dmSky(float3 n, float3 v, float gloss)
{
    float3 r = reflect(-v, n); float f = pow(1. - saturate(dot(n, v)), 4.);
    float3 e = lerp(float3(.55, .38, .22), float3(.62, .82, .95), smoothstep(-.2, .5, r.y)) + smoothstep(.82, .93, dot(r, normalize(float3(-.5, .75, -.35)))) * 1.2;
    return e * gloss * (.06 + .5 * f);
}
// Proje Gamma renk uzayındadır (her Android'de aynı görünsün diye); hesap doğrusal yapılır, sonuç burada sRGB'ye çevrilir.
float3 dmEncode(float3 c) { c = max(c, 0.); return lerp(1.055 * pow(c, float3(.41667, .41667, .41667)) - .055, c * 12.92, step(c, float3(.0031308, .0031308, .0031308))); }
// Gökten, ufuktan ve yerden gelen dolgu ışığı (doğrusal).
float3 dmAmbient(float3 n) { return lerp(lerp(float3(.584, .479, .347), float3(.392, .235, .102), saturate(-n.y)), float3(.546, .694, .823), saturate(n.y)); }
#endif
