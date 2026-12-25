// Autour d'une carte Supernova en 3D (Card3DStudio/Stage3D/SupernovaFX/Nebuleuse) : la suite du gaz du dos.
// L'image est ensuite posée dans l'interface avec sa transparence : alpha = force de la lumière.
Shader "CielProfond/Supernova Sky"
{
    Properties
    {
        [NoScaleOffset] _GasTex ("Gaz (Gas.png)", 2D) = "black" {}
        _BaseColor ("Couleur (HDR)", Color) = (1.4, 0.9, 0.38, 1)
        _Size ("Côté du carré, en demi-largeurs de carte", Float) = 5.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha One, One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SupernovaGas.cginc"

            float4 _BaseColor;
            float _Size;

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = (v.texcoord.xy - 0.5) * _Size;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float r = length(i.p);
                float light = Gas(i.p, r, 1.25) * 0.75 + exp(-r * 1.6) * 0.10;
                light *= saturate((_Size * 0.5 - r) * 2.5);              // s'efface avant le bord du carré
                return float4(_BaseColor.rgb, saturate(light));
            }
            ENDCG
        }
    }
}
