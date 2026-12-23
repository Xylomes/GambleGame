using UnityEngine;
using UnityEngine.UI;

// K.O. : la carte éclate en triangles qui tombent (photo de la carte, bord de la couleur de sa rareté).
// Une seule image pour tous les morceaux. Même taille et même place que la carte (voir DuelPanel).
public class CardShatter : MaskableGraphic
{
    [SerializeField] int cols = 4, rows = 5;
    [SerializeField] float fall = 1500f, spread = 420f;

    Texture photo;
    Color edge;
    float time;      // secondes depuis l'éclat
    const float Life = 1.2f;

    public override Texture mainTexture => photo != null ? photo : s_WhiteTexture;

    public void Play(Texture tex, Color rarity, float speed)
    {
        photo = tex;
        edge = rarity;
        gameObject.SetActive(true);
        SetMaterialDirty();
        Tween.Run(this, Tween.ChOther, Life / speed, Ease.Linear, k => { time = k * Life; SetVerticesDirty(); }, () => gameObject.SetActive(false));
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (photo == null) return;
        var r = rectTransform.rect;
        // photo coupée au format de la carte, sans déformation
        float a = (photo.width / (float)photo.height) / (r.width / r.height);
        Vector2 uv = a > 1f ? new Vector2(1f / a, 1f) : new Vector2(1f, a);
        float alpha = 1f - Mathf.Clamp01((time - 0.6f) / (Life - 0.6f));
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                Vector2 p00 = Corner(x, y), p10 = Corner(x + 1, y), p01 = Corner(x, y + 1), p11 = Corner(x + 1, y + 1);
                Piece(vh, r, uv, alpha, p00, p10, p11, x * 17 + y * 5);
                Piece(vh, r, uv, alpha, p00, p11, p01, x * 17 + y * 5 + 3);
            }
    }

    // Coin de la grille (0..1), décalé au hasard à l'intérieur : des morceaux irréguliers
    Vector2 Corner(int x, int y)
    {
        Vector2 p = new Vector2(x / (float)cols, y / (float)rows);
        if (x > 0 && x < cols) p.x += Rnd(x * 7 + y * 13) * 0.35f / cols;
        if (y > 0 && y < rows) p.y += Rnd(x * 11 + y * 3) * 0.35f / rows;
        return p;
    }

    static float Rnd(int n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + 4f) * 43758.55f, 2f) - 1f;   // -1..1, toujours pareil pour un même n

    void Piece(VertexHelper vh, Rect r, Vector2 uv, float alpha, Vector2 a, Vector2 b, Vector2 c, int seed)
    {
        Vector2 mid = (a + b + c) / 3f, center = Local(mid, r);
        Vector2 vel = (mid - Vector2.one * 0.5f) * 2f * spread + new Vector2(Rnd(seed), Rnd(seed + 1) + 0.9f) * (spread * 0.6f);
        Vector2 move = vel * time + Vector2.down * (fall * time * time * 0.5f);
        var rot = Quaternion.Euler(0f, 0f, Rnd(seed + 2) * 500f * time);
        int start = vh.currentVertCount;
        foreach (var p in new[] { a, b, c })
        {
            bool border = p.x <= 0f || p.x >= 1f || p.y <= 0f || p.y >= 1f;
            Color col = border ? edge : Color.white;
            col.a = alpha;
            Vector2 pos = center + move + (Vector2)(rot * (Local(p, r) - center));
            vh.AddVert(pos, col, Vector2.one * 0.5f + Vector2.Scale(p - Vector2.one * 0.5f, uv));
        }
        vh.AddTriangle(start, start + 1, start + 2);
    }

    static Vector2 Local(Vector2 p, Rect r) => new Vector2(r.x + p.x * r.width, r.y + p.y * r.height);
}
