// Köşe rengi (rgb) + parlaklık (a). Sahnedeki bütün modeller tek malzemeyle çizilir.
Shader "DM/Lit"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _Rim ("Kenar", Range(0,1)) = .22
        _Grain ("Doku", Range(0,1)) = .08
        _GrainScale ("Doku boyu", Vector) = (7,7,7,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Yüz", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf DM fullforwardshadows addshadow vertex:vert finalcolor:tone noambient noforwardadd nolightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0
        #include "DMCommon.cginc"
        fixed4 _Color; half _Rim, _Grain; float4 _GrainScale;
        struct Input { float4 col; float3 op; float3 worldNormal; float3 viewDir; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.col = v.color; o.op = v.vertex.xyz; }
        half4 LightingDM(SurfaceOutput s, half3 L, half3 V, half atten)
        {
            half d = saturate(dot(s.Normal, L) * .82 + .18); half h = saturate(dot(s.Normal, normalize(L + V)));
            half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * d + pow(h, 8 + 110 * s.Specular) * s.Gloss); c.a = 1; return c;
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            float g = i.col.a; float3 c = i.col.rgb * _Color.rgb;
            c *= 1 + (n3(i.op * _GrainScale.xyz) - .5) * 2 * _Grain;
            o.Albedo = c; o.Specular = g; o.Gloss = g * g * .55;
            float3 n = normalize(i.worldNormal), v = normalize(i.viewDir);
            o.Emission = c * pow(1 - saturate(dot(n, v)), 2.6) * _Rim + dmSky(n, v, g) + c * dmAmbient(n);
        }
        void tone(Input i, SurfaceOutput o, inout fixed4 c) { c.rgb = dmEncode(dmTone(c.rgb)); }
        ENDCG
    }
}
