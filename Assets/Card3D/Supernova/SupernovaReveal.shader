// Révélation d'une Supernova ou d'une Hyper dans un booster (choisie le 25/12/2026 parmi 5 propositions animées) :
// des cercles gravés (astrolabe) tournent et se verrouillent, un trou noir les avale avec la carte, puis tout explose.
// Grand calque derrière (_Front 0) et devant (_Front 1) la carte. Piloté par SupernovaReveal.cs.
// p : position depuis le centre de la carte, en demi-largeurs de carte.
Shader "CielProfond/UI Supernova Reveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("-", 2D) = "white" {}
        [NoScaleOffset] _GasTex ("Gaz (Gas.png)", 2D) = "black" {}
        _Core ("Cœur", Color) = (1.0, 0.92, 0.78, 1)
        _Color ("Or (HDR)", Color) = (1.3, 0.84, 0.40, 1)
        _Ember ("Braise", Color) = (0.9, 0.3, 0.1, 1)
        _Core2 ("Cœur Hyper", Color) = (0.9, 0.97, 1.0, 1)
        _Color2 ("Bleu Hyper (HDR)", Color) = (0.6, 1.05, 1.9, 1)
        _Ember2 ("Braise Hyper", Color) = (0.12, 0.35, 1.0, 1)
        _Blue ("0 or, 1 bleu", Range(0, 1)) = 0
        _Front ("Devant la carte", Float) = 0
        _A ("Avant l'explosion 0..1", Float) = 0
        _E ("Âge de l'explosion (s), <0 = pas encore", Float) = -1
        _Power ("Force", Float) = 1
        _Dark ("1 = cache tout ce qui est derrière (la pile de cartes)", Float) = 0
        _Half ("Demi-taille du calque", Vector) = (2.6, 5, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha      // rgb = lumière ajoutée, alpha = obscurité
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "SupernovaGas.cginc"

            float4 _Core, _Color, _Ember, _Core2, _Color2, _Ember2, _Half;
            float _Blue, _Front, _A, _E, _Power, _Dark;
            static float3 kCore, kColor, kEmber;      // couleurs du moment (or ou bleu)

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; fixed a : TEXCOORD1; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = (v.texcoord.xy - 0.5) * 2.0 * _Half.xy;
                o.a = v.color.a;
                return o;
            }

            #define TAU 6.2831853
            float Polar(float ang, float v, float n, float lod) { return tex2Dlod(_GasTex, float4(ang * n, v, 0, lod)).r; }   // n entier : pas de couture
            float2 Rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }
            float Flare(float2 p, float k)      // étoile à 4 branches + trait horizontal
            {
                float2 q = abs(p);
                return exp(-q.x * 26.0 / k - q.y * 1.7 / k) + exp(-q.y * 26.0 / k - q.x * 1.1 / k) + exp(-dot(p, p) * 26.0 / (k * k)) * 1.6;
            }

            // ---- Des cercles gravés se dessinent, tournent et se verrouillent ----
            // a : 0..1 dessin puis verrouillage ; e : âge de l'explosion ; m : 0..1 avalés par le trou noir de rayon H
            float3 Rings(float2 p, float a, float e, float m, float H)
            {
                float3 c = 0;
                float lock01 = smoothstep(0.66, 0.84, a);
                float grow = e >= 0.0 ? 1.0 + 3.2 * (1.0 - exp(-e * 2.2)) : 1.0 - 0.45 * smoothstep(0.9, 1.0, a);
                float fade = e >= 0.0 ? exp(-e * 2.0) : 1.0;
                float lay = smoothstep(0.0, 0.30, m);                 // les cercles se couchent dans le disque du trou noir
                float px = fwidth(p.x) + fwidth(p.y);                 // taille d'un pixel
                for (int i = 0; i < 5; i++)
                {
                    float R = (1.62 + 0.36 * i) * grow * (1.0 - smoothstep(0.22 + 0.10 * i, 0.50 + 0.10 * i, m));
                    float dirn = (i & 1) == 0 ? 1.0 : -1.0;
                    float turn = dirn * (1.2 + 0.35 * i) * (a * 0.8 + a * a * a * 4.0 + m * m * 9.0);
                    float tilt = lerp(lerp(0.30 + 0.13 * i, 1.0, lock01), 0.26, lay);
                    float2 q = Rot(p, lerp(turn * (1.0 - lock01) + i * 0.7, 0.22, lay));
                    float front = q.y < 0.0 ? 1.0 : 0.0;
                    if (lock01 > 0.98 && m <= 0.0) front = 0.0;
                    q.y /= tilt;
                    float rr = length(q), w = max(px * 0.6 * length(float2(q.x, q.y / tilt)) / max(rr, 0.001), 0.004);
                    if (abs(rr - R) > 0.45) continue;         // loin du trait : rien à dessiner (léger pour les téléphones)
                    float an = frac(atan2(q.y, q.x) / TAU + turn * 0.25);
                    float drawn = step(an, smoothstep(0.03 + 0.05 * i, 0.32 + 0.07 * i, a) * 1.001);
                    float ln = exp(-pow(abs(rr - R) / (w * 1.4), 2.0)) + 0.45 * exp(-pow(abs(rr - R + 0.055) / w, 2.0));
                    float tk = abs(frac(an * (48.0 + 12.0 * i)) - 0.5) * rr * TAU / (48.0 + 12.0 * i);
                    float tick = smoothstep(w * 1.6, 0.0, tk) * step(R, rr) * step(rr, R + ((i & 1) ? 0.10 : 0.06));
                    // une étoile court sur chaque cercle
                    float2 bead = q - R * float2(cos(TAU * (0.2 * i - turn * 0.25)), sin(TAU * (0.2 * i - turn * 0.25)));
                    float2 bq = abs(bead);
                    float star = (exp(-bq.x * 45.0 - bq.y * 11.0) + exp(-bq.y * 45.0 - bq.x * 11.0)) * 1.8;
                    float on = ((_Front > 0.5) ? front : 1.0 - front) * (m > 0.0 ? smoothstep(H * 1.02, H * 1.25 + 0.05, R) : 1.0);
                    c += ((ln + tick * 0.7) * drawn * kColor * (1.0 + 2.0 * lock01 * exp(-abs(a - 0.84) * 14.0)) + star * drawn * kCore) * on * fade;
                }
                return c;
            }
            // ---- Un trou noir s'ouvre puis se referme (a : 0..1) ----
            float4 Hole(float2 p, float r, float ang, float a)
            {
                float H = 1.35 * smoothstep(0.05, 0.42, a) * (1.0 - smoothstep(0.80, 0.98, a)) + 0.001;
                float2 q = Rot(p, 0.22); q.y /= 0.26;
                if (_Front > 0.5 && q.y >= 0.0) return float4(0, 0, 0, 0);         // devant : seulement la moitié basse du disque
                float rq = length(q), x = rq / H, aq = atan2(q.y, q.x) / TAU;
                float spin = _Time.y * 0.22 + a * a * 1.6;
                float d = Polar(aq + 0.30 / (x + 0.2) + spin, x * 0.30 - a * 1.4, 2.0, 0.0) + 0.6 * Polar(aq + 0.22 / (x + 0.2) + spin * 1.4, x * 0.55, 3.0, 0.0);
                float disc = (0.35 + d * 1.3) * smoothstep(1.12, 1.4, x) * exp(-max(x - 1.4, 0.0) * 1.15);
                disc *= 1.0 + 0.65 * q.x / (rq + 0.01);                   // un côté plus brillant, comme en vrai
                float lower = q.y < 0.0 ? 1.0 : 0.0;
                float vis = smoothstep(0.02, 0.25, a);
                float3 dc = lerp(kEmber, kCore * 1.3, saturate(disc * 0.75)) * disc * 1.5 * vis;
                if (_Front > 0.5) return float4(dc * lower, saturate(disc) * lower * 0.55 * vis);
                float y = r / H;
                float halo = exp(-pow((y - 1.12) / 0.055, 2.0)) * (0.55 + 0.9 * Polar(ang + spin, y * 0.4, 3.0, 1.0)) + exp(-max(y - 1.1, 0.0) * 3.6) * step(1.0, y) * 0.26;
                float inside = smoothstep(1.03, 0.98, y);
                float3 c = (dc * (1.0 - lower) + lerp(kColor, kCore, 0.5) * halo * 1.5 * vis) * (1.0 - inside);
                float l = log(r + 0.05), s = Polar(ang + 0.16 * l + a * 0.5, l * 0.3 + a * a * 2.0, 2.0, 0.0);
                c += lerp(kEmber, kColor, s * 0.7) * s * s * 2.0 * exp(-r * 0.30) * vis * (1.0 - inside) * (1.0 - smoothstep(0.85, 1.0, a));
                return float4(c, max(0.93 * smoothstep(0.0, 0.25, a), inside));
            }

            // ---- Avant l'explosion : les cercles se verrouillent, le trou noir s'ouvre au centre et les avale, puis la carte ----
            float4 Mix(float2 p, float r, float ang, float a)
            {
                float ra = min(a / 0.46, 1.0) * 0.86, m = saturate((a - 0.46) / 0.40), h = saturate((a - 0.44) / 0.56);
                float H = 1.35 * smoothstep(0.05, 0.42, h) * (1.0 - smoothstep(0.80, 0.98, h)) + 0.001;
                float3 rings = Rings(p, ra, -1.0, m, H) * (1.0 + 0.8 * m);
                float4 c = float4(0, 0, 0, 0);
                if (h > 0.0) c = Hole(p, r, ang, h);
                if (_Front > 0.5) return float4(c.rgb + rings, c.a);
                float inside = h > 0.0 ? smoothstep(1.03, 0.98, r / H) : 0.0, early = 1.0 - smoothstep(0.0, 0.25, h);
                c.rgb += rings * (1.0 - inside);
                if (early > 0.001) c.rgb += (kEmber * exp(-r * 0.8) * 0.45 + lerp(kEmber, kColor, 0.5) * Gas(p, r, 1.4 + 0.6 * ra) * 0.7) * ra * early;
                c.a = max(max(c.a, 0.92 * smoothstep(0.0, 0.15, a)), _Dark);
                return c;
            }

            // ---- L'explosion : le nuage de gaz s'écarte et remplit l'écran ----
            float4 Boom(float2 p, float r, float ang, float e)
            {
                float open01 = 1.0 - exp(-e * 1.5);
                float3 c = kCore * Flare(p, 0.7 + 1.6 * exp(-e * 3.0)) * exp(-e * 3.2) * 2.0 * _Power;
                float wave = 7.0 * (1.0 - exp(-e * 1.7)) * _Power;
                float ring = exp(-pow((r - wave) / (0.05 + 0.10 * e), 2.0)) * exp(-e * 1.6);
                {
                    float2 j = Rot(p, 0.22);          // jets du trou noir
                    float jet = exp(-abs(j.x) * 13.0 / (1.0 + 0.45 * abs(j.y))) * smoothstep(0.0, 0.3, abs(j.y)) * exp(-e * 1.5) * smoothstep(abs(j.y) - 1.0, abs(j.y), e * 24.0);
                    c += lerp(kColor, kCore, 0.6) * jet * (1.2 + Polar(j.x * 0.6, j.y * 0.12 - e * 1.4, 1.0, 0.0)) * 1.5;
                }
                c += Rings(p, 1.0, e, 0.0, 0.0) * 1.5;
                if (_Front > 0.5) return float4(c * 0.55 + kCore * ring * 0.5, 0);
                c += kCore * ring * 1.6;
                float s = Polar(ang, r * 0.05 - e * 0.25, 3.0, 1.0);
                c += lerp(kEmber, kColor, s) * s * s * 2.4 * exp(-r * 0.22) * exp(-e * 1.7) * _Power;          // rayons
                // Filaments de gaz projetés vers l'extérieur (les mêmes que ceux qui tombaient)
                float l = log(r + 0.12), go = open01 * 1.5;
                float f1 = Polar(ang + 0.05 * l + 0.012 * sin(l * 5.0 + e), l * 0.34 - go, 2.0, 0.0);
                float f2 = Polar(ang - 0.07 * l + 0.31, l * 0.50 - go * 1.35, 3.0, 0.0);
                float s2 = f1 + 0.8 * f2;
                float R = 0.6 + 4.4 * open01;                                  // le nuage s'ouvre : vide au centre, dense au bord
                float cloud = smoothstep(R * 0.10, R * 0.85, r) * exp(-max(r - R, 0.0) * 1.6);
                float warm = Soft(p * 0.8 + 9.0);
                float g = s2 * s2 * cloud * exp(-e * 0.95) * _Power;
                c += lerp(kEmber * 1.3, kColor, saturate(warm * 0.6 + s2 * 0.45)) * g * 1.7 + kCore * g * g * g * 0.25;
                c += kEmber * exp(-r * 0.7) * (0.45 * exp(-e * 0.9) + 1.2 * exp(-e * 2.4));
                return float4(c, max(0.9 * exp(-e * 0.5), _Dark));
            }

            float4 frag(v2f i) : SV_Target
            {
                kCore = lerp(_Core, _Core2, _Blue).rgb; kColor = lerp(_Color, _Color2, _Blue).rgb; kEmber = lerp(_Ember, _Ember2, _Blue).rgb;
                float r = length(i.p), ang = atan2(i.p.y, i.p.x) / TAU + 0.5;
                float4 c;
                if (_E >= 0.0) c = Boom(i.p, r, ang, _E); else c = Mix(i.p, r, ang, _A);
                return c * i.a;
            }
            ENDCG
        }
    }
}
