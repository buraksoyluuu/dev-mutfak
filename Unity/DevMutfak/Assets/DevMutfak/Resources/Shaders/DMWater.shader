// Deniz: sığdan derine renk, kırılan ışık, kıyıya vurup çekilen köpük.
Shader "DM/Water"
{
    Properties { _Sh ("Sığ", Color) = (.56,.9,.83,1) _Md ("Orta", Color) = (.15,.73,.77,1) _Dp ("Derin", Color) = (.06,.53,.66,1) _Ice ("Buz", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "DMCommon.cginc"
            fixed4 _Sh, _Md, _Dp; half _Ice;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz * float3(1, 1, -1); return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3. - 2. * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + float2(1, 1)), f.x), f.y); }
            float ca(float2 p, float t)
            {
                p *= .95; float s = 0;
                for (int i = 0; i < 3; i++) { float k = i; p += .55 * float2(sin(p.y * 1.3 + t * .5 + k * 1.7), cos(p.x * 1.4 - t * .42 + k * 2.1)); s += 1. / (.6 + 7. * abs(sin(p.x + k) * cos(p.y))); }
                return s / 3.;
            }
            fixed4 frag(v2f v) : SV_Target
            {
                float t = _Time.y; float3 w = v.w; float2 p = float2(w.x / .62, w.z + .5);
                float a = atan2(p.y, p.x), R = 1. + .035 * sin(3. * a + 1.) + .022 * sin(5. * a) + .012 * sin(9. * a + 2.), d = length(p) / 9.9 / R - .98;
                clip(d + .03);
                float N = n(w.xz * 1.4 + t * .15); float3 c = lerp(_Sh.rgb, _Md.rgb, smoothstep(.0, .2, d + N * .03)); c = lerp(c, _Dp.rgb, smoothstep(.2, 1.3, d + N * .08));
                c += float3(.52, .89, .69) * pow(ca(w.xz, t), 2.) * .17 * (1. - smoothstep(.05, .6, d)) * (1. - _Ice * .7);
                c += (n(w.xz * float2(.55, 1.5) + float2(t * .22, t * .35)) - .5) * .09;
                float gl = n(w.xz * float2(3., 7.) + float2(t * .5, -t * .7)) * n(w.xz * float2(5., 3.) - t * .4); c += float3(1., .89, .6) * smoothstep(.62, .78, gl) * .55;
                float al = smoothstep(-.012, .14, d) * .62 + .36 * smoothstep(.1, .5, d);
                for (int i = 0; i < 2; i++)
                {
                    float ph = frac(t * .11 + i * .5), r = lerp(.13, -.006, sin(ph * 1.57));
                    float f = smoothstep(.02, .0, abs(d - r + (N - .5) * .022)) * sin(ph * 3.14) * smoothstep(.28, .62, n(w.xz * 3.4 + i * 7.) + .18); c = lerp(c, 1, f * .9); al = max(al, f * .9);
                }
                float e = smoothstep(.014, .0, abs(d - .004 - sin(t * .7) * .004 + (N - .5) * .012)); c = lerp(c, 1, e * .75); al = max(al, e * .8);
                return fixed4(dmEncode(c), saturate(al));
            }
            ENDCG
        }
    }
}
