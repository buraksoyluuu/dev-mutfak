// Dev meyve: renk, gövdenin içindeki konumdan hesaplanır. Nereden kesilirse kesilsin kabuk, beyaz ve çekirdek doğru çıkar.
Shader "DM/Food"
{
    Properties
    {
        _A ("Kabuk 1", Color) = (.37,.81,.34,1) _B ("Kabuk 2", Color) = (.25,.68,.29,1) _C ("Kabuk 3", Color) = (.11,.49,.24,1)
        _F1 ("İç 1", Color) = (1,.45,.53,1) _F2 ("İç 2", Color) = (1,.25,.38,1) _W ("Beyaz", Color) = (1,.94,.86,1) _S ("Çekirdek", Color) = (.23,.06,.09,1)
        _P ("çizgi, dilim, göbek, tür", Vector) = (9,0,0,0)
        _Q ("çekirdek boyu, iç, dış", Vector) = (.235,.3,.78,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf DM fullforwardshadows addshadow vertex:vert finalcolor:tone noambient noforwardadd nolightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #include "DMCommon.cginc"
        fixed4 _A, _B, _C, _F1, _F2, _W, _S; float4 _P, _Q;
        struct Input { float3 op; float3 worldNormal; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.op = float3(v.vertex.xy, -v.vertex.z); }
        half4 LightingDM(SurfaceOutput s, half3 L, half3 V, half atten)
        {
            half d = saturate(dot(s.Normal, L) * .82 + .18); half h = saturate(dot(s.Normal, normalize(L + V)));
            half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * d + pow(h, 8 + 110 * s.Specular) * s.Gloss); c.a = 1; return c;
        }
        float3 rind(float3 p, float a, float z, out float g)
        {
            float N = n3(p * 5.), M = n3(p * 16.); float3 u;
            if (_P.w == 4)
            {   // ananas: baklava desen
                float2 q = float2(a * 3.5 + p.z * 3.2, a * 3.5 - p.z * 3.2), k = abs(frac(q) - .5); float D = max(k.x, k.y);
                g = .4; u = lerp(_A.rgb, _B.rgb, N); u = lerp(u, float3(.07, .15, .012), smoothstep(.34, .5, D) * .8);
                return lerp(u, float3(.1, .03, .004), smoothstep(.07, .0, length(k)));
            }
            if (_P.x > 0)
            {   // çizgili kabuk
                float s = sin(a * _P.x + sin(p.z * 6.) * .35 + (N - .5) * 2.6 + (M - .5) * 1.5);
                g = .74 - .12 * M; u = lerp(lerp(_A.rgb, _B.rgb, smoothstep(-.45, .0, s)), _C.rgb, smoothstep(.12, .42, s + (M - .5) * .5));
                return u * (.86 + .26 * N);
            }
            u = lerp(lerp(_A.rgb, _B.rgb, n3(p * 3.)), _C.rgb, smoothstep(.3, .95, n3(p * 1.1 + 4.)) * .75); g = .8;
            if (_P.w == 1) { u *= .9 + .12 * smoothstep(.62, .3, n3(p * 19.)); g = .64; }
            else if (_P.w == 3) { u *= .68 + .55 * n3(p * float3(30., 30., 9.)); g = .08; }
            else if (_P.w == 5)
            {   // domates: boğumlar ve yeşil sap
                float q = 1. - abs(z), r = length(p.xy) / 1.32; u *= .86 + .2 * N;
                float st = smoothstep(.03, -.03, r - (.2 + .5 * pow(abs(cos(a * 2.5)), 3.))) * step(.55, abs(z));
                u = lerp(u, float3(.015, .11, .006) * (.8 + .5 * M), st); g = lerp(.84, .3, st) - q * .02;
            }
            return u;
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            float3 p = i.op; float r = length(p.xy) / 1.32, z = p.z / 1.85, e = sqrt(pow(max(r, .0001), 2.27) + z * z), a = atan2(p.y, p.x), g; float3 k;
            if (e > .965) k = rind(p, a, z, g);
            else
            {
                float Fb = n3(p * float3(9., 9., 3.)), Fc = n3(p * 21.); g = .8 - .22 * Fc;
                k = lerp(_F1.rgb, _F2.rgb, smoothstep(.1, .75, e));
                if (_P.y > 0) k = lerp(k, _W.rgb, (_P.y > 9 ? smoothstep(.8, 1., abs(cos(a * _P.y))) * .35 : smoothstep(.975, .99, abs(cos(a * _P.y))) * .95) * step(.12, r));
                if (_P.z > 0) k = lerp(_W.rgb, k, smoothstep(_P.z, _P.z + .05, r));
                k *= .86 + .24 * Fb; k = lerp(k, k * 1.14 + .03, smoothstep(.62, .8, Fc) * .6);
                k = lerp(k, _W.rgb, smoothstep(.83, .9, e)); k = lerp(k, lerp(_W.rgb, _A.rgb, .55), smoothstep(.93, .965, e));
                if (_Q.x > 0 && e > _Q.y && e < _Q.z)
                {
                    float3 q = p / .3, c = floor(q), f = frac(q) - .5 - (h3(c + 7.) - .5) * .45; f.z *= .6; float sd = length(f);
                    if (sd < _Q.x) { k = _S.rgb * (.8 + .9 * smoothstep(_Q.x, 0., sd)); g = .9; } else k = lerp(k * .8, k, smoothstep(_Q.x, _Q.x + .09, sd));
                }
            }
            o.Albedo = k; o.Specular = g; o.Gloss = g * g * .5;
            float3 n = normalize(i.worldNormal); o.Emission = dmSky(n, normalize(i.viewDir), g) + k * (.04 + dmAmbient(n));
        }
        void tone(Input i, SurfaceOutput o, inout fixed4 c) { c.rgb = dmEncode(dmTone(c.rgb)); }
        ENDCG
    }
}
