// Vidéo sur fond noir ajoutée par-dessus l'écran (le noir devient invisible). Transparence de l'image = force.
Shader "Supernova/UI Additif"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "black" {}
        _Force ("Force", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One One
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            sampler2D _MainTex; half _Force;
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb;
                c = max(0, c - 0.0015);   // le noir d'une vidéo compressée n'est pas tout à fait noir
                float2 b = min(i.uv, 1 - i.uv);
                c *= smoothstep(0, 0.05, b.y) * smoothstep(0, 0.012, b.x);   // bords adoucis : l'écran est souvent plus haut que la vidéo
                return half4(c * i.color.rgb * i.color.a * _Force, 0);
            }
            ENDCG
        }
    }
}
