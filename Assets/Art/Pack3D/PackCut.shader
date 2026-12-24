// Booster coupé en 2 (PackSlash, et scène d'essai TestOuverture) : montre un côté de la coupe du sachet filmé par Pack3DStudio.
// La coupe est une courbe : point _Cut.xy, direction _Cut.zw, et hauteur lue dans _Curve
// (r = hauteur, g = écart entre les 2 bords, b = épaisseur du papier déchiré, a = petites dents comprises dans la hauteur).
Shader "UI/PackCut"
{
    Properties
    {
        _MainTex ("Sachet", 2D) = "black" {}
        _TopTex ("Bande du haut", 2D) = "black" {}
        _Curve ("Courbe de la coupe", 2D) = "black" {}
        _Cut ("Coupe : point, direction", Vector) = (0,0,1,0)
        _Side ("1 = haut, -1 = bas, 0 = intérieur", Float) = 1
        _Open ("1 = les 2 morceaux sont séparés", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _TopTex, _Curve;
            float4 _Cut;
            float _Side, _Open;
            static const float2 Size = float2(560, 780);

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.color = v.color; return o; }

            // Sachet entier : les 2 images se touchent sans se chevaucher (transparence déjà multipliée)
            half4 Pack(float2 p)
            {
                float2 uv = p / Size + 0.5;
                half4 b = tex2Dlod(_MainTex, float4(uv, 0, 0)), t = tex2Dlod(_TopTex, float4(uv, 0, 0));
                half4 c = t + b * min(1, (1 - t.a) / max(b.a, 0.001));
                return all(uv > 0) && all(uv < 1) ? c : 0;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * Size - _Cut.xy, d = _Cut.zw, n = float2(-d.y, d.x);
                float s = dot(p, d), y = dot(p, n), u = s / 1024 + 0.5;
                float4 c = tex2Dlod(_Curve, float4(u, 0.5, 0, 0));
                float slope = (tex2Dlod(_Curve, float4(u + 2.0 / 1024, 0.5, 0, 0)).r - c.r) * 0.5;

                if (_Side == 0)
                {
                    half a = Pack(_Cut.xy + p).a * step(y, c.r + c.g);
                    return half4(0.004, 0.004, 0.007, 1) * a * i.color.a;
                }

                // Le papier est poussé par l'écart, surtout près de la coupe : il se tasse au lieu de glisser en bloc
                float push = c.g * (_Side > 0 ? 0.68 : 0.32);
                float e = (y - c.r) * _Side - push;               // distance au bord, sur l'écran
                float back = push * exp(-max(e, 0) / 110);
                half4 col = Pack(_Cut.xy + d * s + n * (y - back * _Side));

                float dist = e / sqrt(1 + slope * slope), aa = max(fwidth(e), 0.001);
                float open = max(_Open, saturate(c.g / 9));
                // Tant que c'est fermé, le bas passe un peu sous le haut : pas de trait visible
                float hide = _Side < 0 ? 3 * (1 - open) : 0;
                float mask = saturate((e + hide) / aa + 0.5);

                // Pli du papier près du bord, puis tranche argentée et son ombre
                float soft = e + c.a * _Side;                      // sans les petites dents : ombre et reflet lisses
                float bend = saturate(c.g / 30) * exp(-max(soft, 0) / 13);
                col.rgb *= 1 - 0.45 * bend;
                col.rgb += 0.035 * saturate(c.g / 30) * exp(-pow((soft - 20) / 8, 2)) * col.a;
                float lip = (_Side > 0 ? c.b : c.b * 1.5) * open;
                float inLip = saturate((lip - dist) / aa + 0.5) * step(0.05, lip);
                float under = saturate(1 - (dist - lip) / 2.5) * open;
                col.rgb *= 1 - 0.5 * under;
                half silver = clamp((_Side > 0 ? 0.42 : 0.62) + slope * 0.16, 0.16, 0.85);
                col.rgb = lerp(col.rgb, half3(silver, silver, silver * 1.06) * col.a, inLip);
                return col * mask * i.color.a;
            }
            ENDCG
        }
    }
}
