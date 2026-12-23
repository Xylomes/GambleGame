// Colle une bande (_Strip) sur une image, à la place _Place (x, y, largeur, hauteur). Utilisé par PackText.cs.
Shader "Hidden/PackText"
{
    Properties { _MainTex ("Image", 2D) = "black" {} _Strip ("Bande", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Strip;
            float4 _Place;
            float _Glow;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = (i.uv - _Place.xy) / _Place.zw;
                fixed4 strip = tex2Dlod(_Strip, float4(uv, 0, 0));
                if (_Glow > 0) strip.rgb *= _Glow * step(0.34, uv.y);
                bool inside = all(uv >= 0) && all(uv <= 1);
                return inside ? strip : tex2D(_MainTex, i.uv);
            }
            ENDCG
        }
    }
}
