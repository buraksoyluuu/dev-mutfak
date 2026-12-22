// Işıksız, saydam: buhar, damla, parıltı, temas gölgesi, bardak camı. Köşe rengi x doku.
Shader "DM/Glow"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Color ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DMCommon.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct a2v { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color * _Color; o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv) * i.color; return fixed4(dmEncode(c.rgb), c.a); }
            ENDCG
        }
    }
}
