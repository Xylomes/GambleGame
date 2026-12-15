// TEST Hyper Supernova : fissures de lumière sur le dos de la carte.
// Texture HyperCracks.png (données, pas une image) : R = trait fin, G = lueur autour, B = distance depuis l'emblème.
// _Progress (0..1) fait pousser les fissures depuis le centre vers les bords ; la pointe qui avance brille plus.
// Mélange additif : la lumière s'ajoute au dos de la carte.
Shader "CielProfond/UI Hyper Cracks"
{
    Properties
    {
        [PerRendererData] _MainTex ("Fissures (R trait, G lueur, B distance)", 2D) = "black" {}
        _Color ("Couleur (HDR)", Color) = (0.6, 0.85, 2.0, 1)
        _Progress ("Avancée des fissures", Range(0, 1)) = 0.3
        _Glow ("Force de la lueur", Range(0, 2)) = 0.7
        _Head ("Éclat de la pointe", Range(0, 4)) = 1.5
        _Flicker ("Grésillement", Range(0, 1)) = 0.25
        _Pulse ("Éclairs qui courent", Float) = 1.5
        _PulseSpeed ("Vitesse des éclairs", Float) = 6

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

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
        Blend One One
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

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            sampler2D _MainTex;
            float4 _Color, _ClipRect;
            float _Progress, _Glow, _Head, _Flicker, _Pulse, _PulseSpeed;

            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = tex2D(_MainTex, i.uv).rgb;
                float t = _Time.y;
                // visible là où la fissure est déjà arrivée (bord adouci)
                float vis = saturate((_Progress * 1.02 - d.b) * 25.0);
                // la pointe : juste avant le front d'avancée
                float head = saturate(1.0 - abs(_Progress - d.b) * 14.0) * vis;
                // grésillement le long de la fissure
                float fl = 1.0 - _Flicker + _Flicker * (0.5 + 0.5 * sin(t * 37.0 + d.b * 60.0) * sin(t * 23.0 - d.b * 31.0));
                float light = (d.r * 1.4 + d.g * _Glow) * vis * fl + head * (d.r + d.g * 0.6) * _Head;
                // éclairs qui courent le long des fissures, de l'emblème vers les bords
                float wave = sin(d.b * 22.0 - t * _PulseSpeed) * 0.5 + 0.5;
                float wave2 = sin(d.b * 9.0 - t * _PulseSpeed * 0.6 + 1.7) * 0.5 + 0.5;
                light += (d.r * 1.2 + d.g * 0.5) * vis * _Pulse * (pow(wave, 16.0) + 0.6 * pow(wave2, 24.0));
                float3 c = _Color.rgb * light * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                c *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
