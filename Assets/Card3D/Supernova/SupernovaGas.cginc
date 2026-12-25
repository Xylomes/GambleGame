// Gaz d'une étoile explosée (comme Cassiopée A), commun au dos de la carte (SupernovaBack) et au ciel autour (SupernovaSky).
// Les filaments viennent d'une image toute faite (Gas.png, Tools/UI/make_supernova_gas.py) : léger pour les téléphones.
// p : position depuis le centre, en demi-largeurs de carte (bord gauche/droit = 1, haut/bas = 1.4).

sampler2D _GasTex;
#define GAS_CELLS 8.0       // cases de bruit dans l'image (CELLS du script)
#define GAS_PERIOD 16.0     // secondes : le gaz s'écarte pendant ce temps, puis laisse la place à sa copie décalée (fondu)

float Hash(float n) { return frac(sin(n * 12.9898) * 43758.547); }

// Bruit doux
float Soft(float2 x)
{
    float2 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    float n = i.x + i.y * 57.0;
    return lerp(lerp(Hash(n), Hash(n + 1.0), f.x), lerp(Hash(n + 57.0), Hash(n + 58.0), f.x), f.y);
}

// size = rayon de la coquille de gaz
float Gas(float2 p, float r, float size)
{
    float2 dir = p / (r + 0.001);
    float t = fmod(_Time.y, 600.0);     // petit nombre : reste précis sur téléphone
    float2 warp = float2(Soft(p * 2.3 + t * 0.07 + 20.0), Soft(p * 2.3 + 90.0 - t * 0.06)) - 0.5;
    float2 q = p * 2.6 + warp * 1.7;
    float a = frac(_Time.y / GAS_PERIOD), b = frac(a + 0.5);
    float fa = tex2D(_GasTex, (q - dir * (9.0 + 1.6 * a)) / GAS_CELLS).r;
    float fb = tex2D(_GasTex, (q - dir * (9.0 + 1.6 * b)) / GAS_CELLS + 0.37).r;
    float f = lerp(fb, fa, smoothstep(0.3, 0.7, 1.0 - abs(2.0 * a - 1.0))) * 1.3;
    float shell = r - size * (1.0 + 0.05 * sin(_Time.y * 1.1));      // respire doucement
    return f * exp(-shell * shell * 6.5);
}
