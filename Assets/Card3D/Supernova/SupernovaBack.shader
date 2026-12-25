// Dos d'une carte Supernova (et Hyper, en bleu) : une étoile explose derrière la gravure.
// Un cœur de lumière et des filaments de gaz doré qui s'écartent (proposition 4, choisie le 25/12/2026).
// _MainTex = l'image du dos (Assets/Art/CardBacks), donnée par CardView. Remplace les éclairs (HyperCracks).
// _Progress (0..1) : la lumière gagne la carte depuis le centre (révélation d'une Hyper). Mélange additif.
Shader "CielProfond/UI Supernova Back"
{
    Properties
    {
        [PerRendererData] _MainTex ("Dos de la carte (gravure)", 2D) = "black" {}
        [NoScaleOffset] _GasTex ("Gaz (Gas.png)", 2D) = "black" {}
        _Core ("Cœur", Color) = (1.0, 0.94, 0.82, 1)
        _Color ("Gravure et gaz (HDR)", Color) = (1.5, 1.0, 0.42, 1)
        _Ember ("Braise (gaz sombre)", Color) = (0.9, 0.3, 0.1, 1)
        _Progress ("Avancée de la lumière", Range(0, 1.1)) = 1.05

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
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "SupernovaGas.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _Core, _Color, _Ember;
            float _Progress;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(2.0, 2.8);
                float r = length(p);
                float3 tex = tex2D(_MainTex, i.uv).rgb;
                float line01 = smoothstep(0.16, 0.6, tex.r);              // les traits dorés, pas le fond noir

                // Gaz doré et braise, plus blanc là où il est dense
                float gas = Gas(p, r, 0.82), warm = Soft(p * 1.7 + 9.0);
                float3 c = lerp(_Ember.rgb * 1.5, _Color.rgb, warm) * gas * 1.5 + _Core.rgb * gas * gas * gas * 0.8;
                c += _Color.rgb * line01 * 0.35 + _Ember.rgb * exp(-r * 2.0) * 0.22;      // la gravure reste lisible

                // Cœur : point blanc et étoile à 4 branches (comme les étoiles des coins)
                float2 q = abs(p);
                float2 dg = abs(float2(p.x + p.y, p.x - p.y)) * 0.7071;
                float star = exp(-q.x * 70.0 - q.y * 5.5) + exp(-q.y * 70.0 - q.x * 5.5);
                star += 0.45 * (exp(-dg.x * 90.0 - dg.y * 12.0) + exp(-dg.y * 90.0 - dg.x * 12.0));
                star = star * 1.1 + exp(-r * r * 420.0) * 1.8;
                c += _Core.rgb * star * 0.6 * (0.85 + 0.15 * sin(_Time.y * 2.0));

                // Avancée depuis le centre, avec un front qui brille
                float front = _Progress * 1.8 - r;
                c *= saturate(front * 8.0);
                c += _Core.rgb * exp(-front * front * 500.0) * step(_Progress, 1.0) * (0.25 + line01);
                return float4(c * i.color.a, 1);
            }
            ENDCG
        }
    }
}
