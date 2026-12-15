// TEST Hyper Supernova : photo « vivante » (ondulation de chaleur + reflets bleu-blanc qui passent).
// Shader UI (comme UI/Default) : marche avec les Mask / RectMask2D de la carte.
Shader "CielProfond/UI Hyper Heat"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Teinte", Color) = (1,1,1,1)
        _HeatAmp ("Ondulation (force)", Range(0, 0.02)) = 0.004
        _HeatFreq ("Ondulation (taille des vagues)", Range(1, 60)) = 22
        _HeatSpeed ("Ondulation (vitesse)", Range(0, 10)) = 2.5
        _ShimmerColor ("Reflet (couleur HDR)", Color) = (0.55, 0.8, 1.6, 1)
        _ShimmerStrength ("Reflet (force)", Range(0, 1)) = 0.35
        _ShimmerSpeed ("Reflet (vitesse)", Range(0, 3)) = 0.35
        _Sparkle ("Scintillement", Range(0, 1)) = 0.5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd;
            float4 _ClipRect;
            float _HeatAmp, _HeatFreq, _HeatSpeed, _ShimmerStrength, _ShimmerSpeed, _Sparkle;
            float4 _ShimmerColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                // Ondulation de chaleur : deux vagues croisées qui montent
                float2 w;
                w.x = sin(uv.y * _HeatFreq - t * _HeatSpeed) + 0.5 * sin(uv.y * _HeatFreq * 2.3 + uv.x * 7.0 - t * _HeatSpeed * 1.7);
                w.y = cos(uv.x * _HeatFreq * 0.8 + t * _HeatSpeed * 0.8) + 0.5 * sin(uv.x * _HeatFreq * 1.9 - uv.y * 5.0 + t * _HeatSpeed * 1.3);
                uv += w * _HeatAmp;

                fixed4 c = (tex2D(_MainTex, uv) + _TextureSampleAdd) * i.color;

                // Reflet bleu-blanc : une bande diagonale qui passe sur la photo
                float band = frac((i.uv.x + i.uv.y) * 0.5 - t * _ShimmerSpeed);
                band = smoothstep(0.0, 0.08, band) * smoothstep(0.22, 0.08, band);
                float lum = dot(c.rgb, float3(0.3, 0.55, 0.15));
                c.rgb += _ShimmerColor.rgb * band * _ShimmerStrength * (0.4 + lum);

                // Scintillement : petits points brillants sur les zones claires
                float2 cell = floor(i.uv * 90.0);
                float h = hash(cell);
                float tw = saturate(sin(t * (2.0 + h * 4.0) + h * 6.28) * 6.0 - 5.0);
                c.rgb += _ShimmerColor.rgb * tw * step(0.93, h) * smoothstep(0.35, 0.8, lum) * _Sparkle;

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
