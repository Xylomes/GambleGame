// Carte 3D qui se forme avec la poussière : _Ordre dit quand chaque point de la carte apparaît (noir = tôt, blanc = tard),
// _Forme = où on en est (0 = rien, 1 = toute la carte). Le bord qui vient de se former brille de la couleur de la rareté.
// Image de l'ordre et vidéo de la poussière : fabriquées ensemble par Tools/Blender/CarteEnPoussiere/carte.py.
Shader "Supernova/UI Carte en poussiere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Carte 3D", 2D) = "white" {}
        _Ordre ("Ordre", 2D) = "white" {}
        _Forme ("Partie formée", Range(0, 1.2)) = 1.2
        _Alpha ("Transparence", Range(0, 1)) = 1
        _Bord ("Couleur du bord (HDR)", Color) = (1, 1, 1, 1)
        _Largeur ("Largeur du bord", Range(0.01, 0.4)) = 0.13
        _Cadre ("Carte dans l'image (centre x, y, largeur, hauteur)", Vector) = (0.5, 0.5, 0.357, 0.4)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            sampler2D _MainTex, _Ordre; float4 _Cadre; half4 _Bord; float _Forme, _Alpha, _Largeur;
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            half4 frag(v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 p = (i.uv - _Cadre.xy) / _Cadre.zw + 0.5;
                float d = _Forme - tex2D(_Ordre, saturate(p)).r;
                float h = saturate(1 - d / _Largeur);
                half3 bord = lerp(_Bord.rgb, half3(1.6, 1.4, 1.1), h * h);
                c.rgb = lerp(c.rgb, bord, h * h * 0.85);
                c.a *= saturate(d * 34) * _Alpha;
                return c;
            }
            ENDCG
        }
    }
}
