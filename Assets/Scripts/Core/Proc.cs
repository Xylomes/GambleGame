using System;
using System.Collections.Generic;
using UnityEngine;

// Génère par code toutes les images du jeu (formes d'UI + illustrations des cartes).
// Pour mettre tes propres dessins plus tard : remplace Proc.Art(card) par une texture importée.
public static class Proc
{
    const int S = 256; // résolution des illustrations
    static readonly Vector3 L = new Vector3(-0.55f, 0.5f, 0.67f).normalized; // direction de la lumière

    static Sprite rounded, circle, glow, sparkle, ring, shine, rays;
    static Texture2D holo, cardBack, packArt, crimp, bgGradient;
    static readonly Dictionary<int, Texture2D> artCache = new Dictionary<int, Texture2D>();

    // ---------- Sprites d'UI ----------
    // Les images sont des fichiers PNG dans Assets/Resources/UI (visibles et réglables dans l'éditeur).
    // Si un fichier manque, l'image est générée par code comme avant.
    public static Sprite Rounded { get { if (rounded == null) rounded = LoadSprite("Rounded") ?? MakeRounded(128, 40); return rounded; } }
    public static Sprite Circle { get { if (circle == null) circle = LoadSprite("Circle") ?? MakeRadial(128, d => Mathf.Clamp01((1f - d) * 64f)); return circle; } }
    public static Sprite Glow { get { if (glow == null) glow = LoadSprite("Glow") ?? MakeRadial(128, d => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f)); return glow; } }
    public static Sprite Ring { get { if (ring == null) ring = LoadSprite("Ring") ?? MakeRadial(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) * 12f)); return ring; } }
    public static Sprite Sparkle { get { if (sparkle == null) sparkle = LoadSprite("Sparkle") ?? MakeSparkle(64); return sparkle; } }
    public static Sprite Shine { get { if (shine == null) shine = LoadSprite("Shine") ?? MakeShine(); return shine; } }
    public static Sprite Rays { get { if (rays == null) rays = LoadSprite("Rays") ?? MakeRays(256); return rays; } }

    public static Texture2D Holo { get { if (holo == null) holo = LoadTex("Holo") ?? MakeHolo(); return holo; } }
    public static Texture2D CardBack { get { if (cardBack == null) cardBack = LoadTex("CardBack") ?? MakeCardBack(); return cardBack; } }
    public static Texture2D PackArt { get { if (packArt == null) packArt = LoadTex("PackArt") ?? MakePackArt(); return packArt; } }
    public static Texture2D Crimp { get { if (crimp == null) crimp = LoadTex("Crimp") ?? MakeCrimp(); return crimp; } }
    public static Texture2D BgGradient { get { if (bgGradient == null) bgGradient = LoadTex("BgGradient") ?? MakeBgGradient(); return bgGradient; } }

    static Sprite LoadSprite(string n) { var s = Resources.Load<Sprite>("UI/" + n); return s != null ? s : null; }
    static Texture2D LoadTex(string n) { var t = Resources.Load<Texture2D>("UI/" + n); return t != null ? t : null; }

    // Oublie les images déjà chargées (pour recharger les PNG après les avoir modifiés)
    public static void ResetUiCache()
    {
        rounded = circle = glow = sparkle = ring = shine = rays = null;
        holo = cardBack = packArt = crimp = bgGradient = null;
    }

    // Utilisé par l'outil d'éditeur qui enregistre les images en PNG : génère toujours par code
    public static Texture2D Generate(string n, out Vector4 border)
    {
        border = Vector4.zero;
        switch (n)
        {
            case "Rounded": { var s = MakeRounded(128, 40); border = s.border; return s.texture; }
            case "Circle": return MakeRadial(128, d => Mathf.Clamp01((1f - d) * 64f)).texture;
            case "Glow": return MakeRadial(128, d => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f)).texture;
            case "Ring": return MakeRadial(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) * 12f)).texture;
            case "Sparkle": return MakeSparkle(64).texture;
            case "Shine": return MakeShine().texture;
            case "Rays": return MakeRays(256).texture;
            case "Holo": return MakeHolo();
            case "CardBack": return MakeCardBack();
            case "PackArt": return MakePackArt();
            case "Crimp": return MakeCrimp();
            case "BgGradient": return MakeBgGradient();
        }
        return null;
    }

    // Matériau d'UI "plus brillant que le blanc" (HDR) : c'est ce qui déclenche le bloom.
    // intensity 1 = normal, 2-4 = brille de plus en plus.
    static readonly Dictionary<int, Material> hdrMats = new Dictionary<int, Material>();
    public static Material Hdr(float intensity)
    {
        int key = Mathf.RoundToInt(intensity * 10f);
        if (hdrMats.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Shader.Find("UI/Default"));
        m.name = "UI_HDR_x" + intensity;
        m.SetColor("_Color", new Color(intensity, intensity, intensity, 1f));
        hdrMats[key] = m;
        return m;
    }

    static Texture2D NewTex(int w, int h, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = wrap;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    static Texture2D Finish(Texture2D t, Color[] px) { t.SetPixels(px); t.Apply(false); return t; }

    static Sprite ToSprite(Texture2D t, Vector4 border) =>
        Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);

    static Sprite MakeRounded(int s, int r)
    {
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
            }
        return ToSprite(Finish(NewTex(s, s), px), new Vector4(r + 2, r + 2, r + 2, r + 2));
    }

    static Sprite MakeRadial(int s, Func<float, float> f)
    {
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(f(Mathf.Sqrt(dx * dx + dy * dy))));
            }
        return ToSprite(Finish(NewTex(s, s), px), Vector4.zero);
    }

    static Sprite MakeSparkle(int s)
    {
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float core = Mathf.Exp(-d * d * 18f);
                float cross = Mathf.Exp(-Mathf.Abs(u) * 22f) * Mathf.Exp(-Mathf.Abs(v) * 3.5f)
                            + Mathf.Exp(-Mathf.Abs(v) * 22f) * Mathf.Exp(-Mathf.Abs(u) * 3.5f);
                float edge = Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 8f);
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(core + cross * 0.9f) * edge);
            }
        return ToSprite(Finish(NewTex(s, s), px), Vector4.zero);
    }

    static Sprite MakeShine()
    {
        int w = 64, h = 8; var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Sin(Mathf.PI * (x + 0.5f) / w), 3f) * 0.85f);
        return ToSprite(Finish(NewTex(w, h), px), Vector4.zero);
    }

    static Sprite MakeRays(int s)
    {
        var px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s * 2f - 1f, v = (y + 0.5f) / s * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                float fall = Mathf.Clamp01(1f - d);
                float ray = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 12f), 5f) * Mathf.Pow(fall, 1.3f);
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(ray + fall * fall * 0.15f));
            }
        return ToSprite(Finish(NewTex(s, s), px), Vector4.zero);
    }

    // Texture arc-en-ciel qui se répète (effet holographique)
    static Texture2D MakeHolo()
    {
        int s = 128; var px = new Color[s * s];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)s, v = y / (float)s;
                Color c = Color.HSVToRGB(Mathf.Repeat(u + v, 1f), 0.6f, 1f);
                float stripe = 0.5f + 0.5f * Mathf.Sin((u - v) * Mathf.PI * 2f * 3f);
                c.a = 0.08f + 0.92f * Mathf.Pow(stripe, 6f);
                px[y * s + x] = c;
            }
        return Finish(NewTex(s, s, TextureWrapMode.Repeat), px);
    }

    static Texture2D MakeBgGradient()
    {
        int h = 256; var px = new Color[4 * h];
        Color top = new Color(0.02f, 0.02f, 0.07f), mid = new Color(0.05f, 0.03f, 0.13f), bot = new Color(0.10f, 0.04f, 0.17f);
        for (int y = 0; y < h; y++)
        {
            float v = y / (h - 1f);
            Color c = v > 0.5f ? Color.Lerp(mid, top, (v - 0.5f) * 2f) : Color.Lerp(bot, mid, v * 2f);
            for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
        }
        return Finish(NewTex(4, h), px);
    }

    static Texture2D MakeCrimp()
    {
        int w = 32, h = 8; var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float ridge = 0.5f + 0.5f * Mathf.Cos((x + 0.5f) / w * Mathf.PI * 2f);
                px[y * w + x] = Color.Lerp(new Color(0.5f, 0.45f, 0.65f), new Color(0.97f, 0.95f, 1f), ridge);
            }
        return Finish(NewTex(w, h, TextureWrapMode.Repeat), px);
    }

    static Texture2D MakeCardBack()
    {
        int w = 256, h = 358; var px = new Color[w * h]; var rng = new System.Random(7);
        Color a = new Color(0.03f, 0.04f, 0.14f), b = new Color(0.14f, 0.05f, 0.26f), line = new Color(0.6f, 0.6f, 1f);
        float[] orbits = { 0.42f, 0.66f, 0.9f };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float n = Fbm(u * 3f + 10f, v * 4f + 10f, 4);
                Color c = Color.Lerp(a, b, Mathf.Clamp01(v * 0.5f + (n - 0.5f) * 1.2f + 0.2f));
                float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (w * 0.5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                foreach (float r in orbits) c += line * (Mathf.Clamp01(1f - Mathf.Abs(d - r) * w * 0.5f / 1.2f) * 0.22f);
                c += new Color(0.5f, 0.4f, 1f) * (Mathf.Exp(-d * d * 6f) * 0.35f);
                px[y * w + x] = c;
            }
        Stars(px, w, h, rng, 160, new Color(0.7f, 0.7f, 1f));
        return Finish(NewTex(w, h), Opaque(px));
    }

    static Texture2D MakePackArt()
    {
        int w = 256, h = 358; var px = new Color[w * h]; var rng = new System.Random(99);
        Color top = new Color(0.30f, 0.10f, 0.55f), mid = new Color(0.75f, 0.20f, 0.65f), bot = new Color(0.10f, 0.25f, 0.65f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                Color c = v > 0.5f ? Color.Lerp(mid, top, (v - 0.5f) * 2f) : Color.Lerp(bot, mid, v * 2f);
                float n = Fbm(u * 2.5f + 3f, v * 3f + 5f, 5);
                c *= 0.55f + n * 0.8f;
                float foil = Mathf.Pow(0.5f + 0.5f * Mathf.Sin((u * 1.2f + v) * Mathf.PI * 5f), 8f);
                c += Color.white * (foil * 0.12f);
                px[y * w + x] = c;
            }
        Stars(px, w, h, rng, 220, Color.white);
        return Finish(NewTex(w, h), Opaque(px));
    }

    static void Stars(Color[] px, int w, int h, System.Random rng, int n, Color tint)
    {
        for (int k = 0; k < n; k++)
        {
            int x = rng.Next(w), y = rng.Next(h);
            float b = (float)rng.NextDouble(); b *= b;
            Color c = Color.Lerp(Color.white, tint, (float)rng.NextDouble() * 0.6f) * (0.25f + b);
            px[y * w + x] += c;
            if (b > 0.5f)
            {
                if (x > 0) px[y * w + x - 1] += c * 0.4f;
                if (x < w - 1) px[y * w + x + 1] += c * 0.4f;
                if (y > 0) px[(y - 1) * w + x] += c * 0.4f;
                if (y < h - 1) px[(y + 1) * w + x] += c * 0.4f;
            }
        }
    }

    static Color[] Opaque(Color[] px)
    {
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            px[i] = new Color(Mathf.Min(c.r, 1f), Mathf.Min(c.g, 1f), Mathf.Min(c.b, 1f), 1f);
        }
        return px;
    }

    static float Fbm(float x, float y, int oct)
    {
        float s = 0f, a = 0.5f, f = 1f, norm = 0f;
        for (int i = 0; i < oct; i++) { s += Mathf.PerlinNoise(x * f, y * f) * a; norm += a; a *= 0.5f; f *= 2.03f; }
        return s / norm;
    }

    // =====================================================================
    //  ILLUSTRATIONS DES CARTES
    // =====================================================================

    // ---------- Cache limité + génération étalée dans le temps ----------
    // Avec 1000+ cartes on ne peut pas garder toutes les illustrations en mémoire (~256 Ko chacune).
    // On garde les 120 dernières utilisées, et on en génère quelques-unes par frame.
    const int MaxCachedArt = 120;
    static readonly LinkedList<int> artOrder = new LinkedList<int>();
    static readonly Dictionary<int, LinkedListNode<int>> artNodes = new Dictionary<int, LinkedListNode<int>>();
    class ArtRequest { public CardDef card; public UnityEngine.UI.RawImage target; public ResourceRequest photo; public bool preload; }
    static readonly List<ArtRequest> pending = new List<ArtRequest>();
    static ArtLoader loader;

    static bool HasArt(CardDef c) => (photoCache.TryGetValue(c.id, out var p) && p != null) || (artCache.TryGetValue(c.id, out var t) && t != null);

    // Oublie la photo demandée pour cette image
    public static void ForgetArt(UnityEngine.UI.RawImage target) { foreach (var p in pending) if (p.target == target) p.target = null; }

    // Affiche l'illustration sur "target" : tout de suite si elle est prête, sinon dès qu'elle est chargée (en arrière-plan) ou générée
    public static void RequestArt(CardDef c, UnityEngine.UI.RawImage target)
    {
        ForgetArt(target);   // image réutilisée (case de la collection)
        if (HasArt(c)) { target.texture = Art(c); target.color = Color.white; return; }
        target.texture = null;
        target.color = new Color(0.05f, 0.05f, 0.12f, 1f);
        Enqueue(c, target);
    }

    // Charge la photo d'avance, sans bloquer le jeu
    public static void Preload(CardDef c) { if (c.HasPhoto && !HasArt(c)) Enqueue(c, null); }

    // Garde en mémoire la photo d'une carte affichée (sans la charger : si elle est en route, elle arrivera d'elle-même)
    public static void KeepPhoto(CardDef c) { if (photoCache.ContainsKey(c.id)) Photo(c); }

    static void Enqueue(CardDef c, UnityEngine.UI.RawImage target)
    {
        pending.Add(new ArtRequest { card = c, target = target, preload = target == null, photo = c.HasPhoto ? Resources.LoadAsync<Texture2D>(CardDatabase.PhotoFolder + c.photo) : null });
        if (loader == null)
        {
            var go = new GameObject("[ArtLoader]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            loader = go.AddComponent<ArtLoader>();
        }
    }

    // Appelé chaque frame : pose les photos arrivées, et génère des illustrations pendant ~8 ms maximum
    public static void ProcessPending()
    {
        if (pending.Count == 0) return;   // rien à faire : pas de chronomètre créé à chaque image
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int done = 0;
        for (int i = 0; i < pending.Count && (done == 0 || sw.ElapsedMilliseconds < 8); )
        {
            var (card, target, photo, preload) = (pending[i].card, pending[i].target, pending[i].photo, pending[i].preload);
            if (photo != null && !photo.isDone) { i++; continue; }
            pending.RemoveAt(i);
            if (preload) Photo(card);
            if (target == null)   // la case montre déjà une autre carte (pages tournées vite) : ne pas chasser du cache les photos affichées
            {
                if (!preload && photo != null && photo.asset != null && !photoCache.ContainsKey(card.id) && !pending.Exists(p => p.card == card))
                    Resources.UnloadAsset(photo.asset);
                continue;
            }
            bool fresh = photo != null || !HasArt(card);
            target.texture = Art(card);
            if (fresh)
            {
                if (photo == null) done++;
                target.color = new Color(1f, 1f, 1f, 0f);
                Tween.Fade(target, 1f, 0.25f);
            }
            else target.color = Color.white;
        }
    }

    static void TouchArt(int id)
    {
        if (artNodes.TryGetValue(id, out var node)) artOrder.Remove(node);
        artNodes[id] = artOrder.AddLast(id);
        while (artOrder.Count > MaxCachedArt)
        {
            int old = artOrder.First.Value;
            artOrder.RemoveFirst();
            artNodes.Remove(old);
            if (artCache.TryGetValue(old, out var tex) && tex != null) UnityEngine.Object.Destroy(tex);
            artCache.Remove(old);
        }
    }

    // Vraie photo de la carte (Resources/Cards/Photos), ou null si elle n'en a pas
    // On garde les 40 dernières photos utilisées ; les plus anciennes sont libérées (sinon, en feuilletant
    // 1000 cartes, toutes resteraient en mémoire). ⚠ Une photo libérée encore affichée devient noire :
    // un écran qui garde des cartes visibles pendant qu'on en charge d'autres doit rappeler Photo() pour elles (ex. TeamScreen.BuildPage).
    const int MaxCachedPhotos = 40;
    static readonly Dictionary<int, Texture2D> photoCache = new Dictionary<int, Texture2D>();
    static readonly LinkedList<int> photoOrder = new LinkedList<int>();
    static readonly Dictionary<int, LinkedListNode<int>> photoNodes = new Dictionary<int, LinkedListNode<int>>();
    public static Texture2D Photo(CardDef c)
    {
        if (!c.HasPhoto) return null;
        if (photoNodes.TryGetValue(c.id, out var node)) photoOrder.Remove(node);
        photoNodes[c.id] = photoOrder.AddLast(c.id);
        if (photoCache.TryGetValue(c.id, out var t) && t != null) return t;
        t = Resources.Load<Texture2D>(CardDatabase.PhotoFolder + c.photo);
        if (t == null) Debug.LogWarning("[Proc] Photo introuvable : Resources/" + CardDatabase.PhotoFolder + c.photo);
        else t.wrapMode = TextureWrapMode.Clamp;
        photoCache[c.id] = t;
        while (photoOrder.Count > MaxCachedPhotos)
        {
            int old = photoOrder.First.Value;
            photoOrder.RemoveFirst();
            photoNodes.Remove(old);
            if (photoCache.TryGetValue(old, out var tex) && tex != null) Resources.UnloadAsset(tex);
            photoCache.Remove(old);
        }
        return t;
    }

    public static Texture2D Art(CardDef c)
    {
        var photo = Photo(c);
        if (photo != null) return photo;
        if (artCache.TryGetValue(c.id, out var cached) && cached != null) { TouchArt(c.id); return cached; }

        var px = new Color[S * S];
        var rng = new System.Random(c.id * 7919 + 13);
        float ox = 10f + (float)rng.NextDouble() * 80f, oy = 10f + (float)rng.NextDouble() * 80f;
        float z = c.size;

        Background(px, c, ox, oy, rng);

        switch (c.visual)
        {
            case Visual.Asteroid:
                Asteroid(px, new Vector2(0.03f, -0.02f), 0.35f + 0.3f * z, c.c1, ox, oy, 0.32f);
                break;
            case Visual.Belt:
                Star(px, new Vector2(-0.85f, 0.85f), 0.12f, c.c2, 1f, 0.6f, ox);
                for (int k = 0; k < 16; k++)
                {
                    float t = k / 15f;
                    var pos = Vector2.Lerp(new Vector2(-1.05f, -0.55f), new Vector2(1.05f, 0.45f), t)
                            + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 0.3f;
                    Asteroid(px, pos, 0.04f + (float)rng.NextDouble() * 0.09f, c.c1 * (0.8f + 0.4f * (float)rng.NextDouble()), ox + k * 3.1f, oy + k * 1.7f, 0.35f);
                }
                break;
            case Visual.Moon:
                Sphere(px, Vector2.zero, 0.3f + 0.35f * z, n => MoonSurf(n, c, ox, oy), null, c.c1 * 0.6f, 0.25f);
                break;
            case Visual.Planet:
                Sphere(px, Vector2.zero, 0.3f + 0.35f * z, n =>
                {
                    float f = Fbm(n.x * 2f + ox, n.y * 2f + oy, 5);
                    float band = Mathf.Sin(n.y * 9f + f * 4f) * 0.5f + 0.5f;
                    return Color.Lerp(c.c2, c.c1, Mathf.Clamp01(f * 1.3f - 0.15f + band * 0.2f));
                }, null, Color.Lerp(c.c1, Color.white, 0.4f), 0.7f);
                break;
            case Visual.Ocean:
                Sphere(px, Vector2.zero, 0.3f + 0.35f * z, n =>
                {
                    float f = Fbm(n.x * 2.4f + ox, n.y * 2.4f + oy, 5);
                    Color sea = f > 0.56f ? Color.Lerp(c.c2, c.c2 * 0.6f, (f - 0.56f) * 4f) : Color.Lerp(c.c1 * 0.45f, c.c1, f / 0.56f);
                    float cloud = Fbm(n.x * 3.5f + oy, n.y * 5f + ox, 4);
                    return Color.Lerp(sea, Color.white, Mathf.Clamp01((cloud - 0.55f) * 3f) * 0.8f);
                }, null, new Color(0.5f, 0.8f, 1f), 0.9f);
                break;
            case Visual.Lava:
                Sphere(px, Vector2.zero, 0.3f + 0.35f * z, n =>
                {
                    float f = Fbm(n.x * 2.6f + ox, n.y * 2.6f + oy, 5);
                    float crack = Mathf.Clamp01(1f - Mathf.Abs(f - 0.5f) * 22f);
                    return Color.Lerp(c.c2 * (0.6f + f * 0.6f), c.c1 * 1.4f, crack);
                }, n =>
                {
                    float f = Fbm(n.x * 2.6f + ox, n.y * 2.6f + oy, 5);
                    return Mathf.Clamp01(1f - Mathf.Abs(f - 0.5f) * 22f);
                }, c.c1, 0.6f);
                break;
            case Visual.GasGiant:
                Sphere(px, Vector2.zero, 0.35f + 0.35f * z, n => GasSurf(n, c, ox, oy, true), null, Color.Lerp(c.c1, Color.white, 0.3f), 0.6f);
                break;
            case Visual.Ringed:
                {
                    float R = 0.3f + 0.15f * z;
                    Rings(px, Vector2.zero, R, c.c1, ox, false);
                    Sphere(px, Vector2.zero, R, n => GasSurf(n, c, ox, oy, false), null, Color.Lerp(c.c1, Color.white, 0.3f), 0.5f);
                    Rings(px, Vector2.zero, R, c.c1, ox, true);
                }
                break;
            case Visual.Star:
                Star(px, Vector2.zero, 0.07f + 0.2f * z, c.c1, 1f, 0.9f, ox);
                break;
            case Visual.DoubleStar:
                Ellipse(px, Vector2.zero, 0.42f, 0.16f, -20f, Color.white, 0.25f);
                Star(px, new Vector2(-0.32f, 0.12f), 0.12f, c.c1, 1f, 0.8f, ox);
                Star(px, new Vector2(0.34f, -0.14f), 0.085f, c.c2, 1f, 0.8f, oy);
                break;
            case Visual.Pulsar:
            case Visual.Magnetar:
                for (int k = 1; k <= 3; k++) Ellipse(px, Vector2.zero, 0.22f * k, 0.22f * k, 0f, c.c2, 0.18f);
                if (c.visual == Visual.Magnetar) DipoleLoops(px, 20f, c.c2);
                Beams(px, Vector2.zero, 20f, c.c2, 1.2f, 0.012f, 1.3f);
                Star(px, Vector2.zero, 0.07f, c.c1, 1.1f, 1f, ox);
                break;
            case Visual.Comet:
                Comet(px, new Vector2(0.38f, 0.38f), 0.6f + 0.6f * z, c.c1, c.c2);
                break;
            case Visual.Nebula:
                Nebula(px, Vector2.zero, 0.55f + 0.6f * z, c.c1, c.c2, ox, oy, 1.4f);
                for (int k = 0; k < 4; k++)
                    Star(px, new Vector2((float)rng.NextDouble() * 1.4f - 0.7f, (float)rng.NextDouble() * 1.4f - 0.7f),
                        0.012f + (float)rng.NextDouble() * 0.02f, Color.Lerp(Color.white, c.c1, 0.3f), 1f, 1f, ox);
                break;
            case Visual.Dust:
                Nebula(px, Vector2.zero, 0.8f, c.c1, c.c2, ox, oy, 0.45f);
                for (int k = 0; k < 28; k++)
                    Star(px, new Vector2((float)rng.NextDouble() * 1.7f - 0.85f, (float)rng.NextDouble() * 1.7f - 0.85f),
                        0.008f + (float)rng.NextDouble() * 0.018f, c.c1, 1f, 1f, ox);
                break;
            case Visual.BlackHole:
                BlackHole(px, 0.2f, c.c1, c.c2, ox, false);
                break;
            case Visual.Quasar:
                BlackHole(px, 0.11f, c.c1, c.c2, ox, true);
                break;
            case Visual.Galaxy:
                Galaxy(px, c.c1, c.c2, ox, oy);
                break;
        }

        var tex = Finish(NewTex(S, S), Opaque(px));
        artCache[c.id] = tex;
        TouchArt(c.id);
        return tex;
    }

    // ---------- Outils de dessin ----------

    static Vector2 P(int x, int y) => new Vector2((x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f);

    static void Bounds(Vector2 c, float ext, out int x0, out int x1, out int y0, out int y1)
    {
        x0 = Mathf.Clamp((int)((c.x - ext + 1f) * 0.5f * S), 0, S - 1);
        x1 = Mathf.Clamp((int)((c.x + ext + 1f) * 0.5f * S) + 1, 0, S - 1);
        y0 = Mathf.Clamp((int)((c.y - ext + 1f) * 0.5f * S), 0, S - 1);
        y1 = Mathf.Clamp((int)((c.y + ext + 1f) * 0.5f * S) + 1, 0, S - 1);
    }

    static void Background(Color[] px, CardDef c, float ox, float oy, System.Random rng)
    {
        Color deep = new Color(0.01f, 0.01f, 0.035f);
        Color tint = Color.Lerp(deep, c.c2, 0.22f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var p = P(x, y);
                float n = Fbm(p.x * 1.5f + ox, p.y * 1.5f + oy, 3);
                px[y * S + x] = Color.Lerp(deep, tint, Mathf.Clamp01(n * 1.2f - 0.1f + (p.y + 1f) * 0.15f));
            }
        Stars(px, S, S, rng, 110, c.c1);
    }

    static Color MoonSurf(Vector3 n, CardDef c, float ox, float oy)
    {
        float f = Fbm(n.x * 2f + ox, n.y * 2f + oy, 4);
        float cr = Mathf.PerlinNoise(n.x * 5f + ox, n.y * 5f + oy);
        float cr2 = Mathf.PerlinNoise(n.x * 11f + oy, n.y * 11f + ox);
        float m = 1f;
        if (cr > 0.66f) m *= 0.72f; else if (cr > 0.62f) m *= 1.12f;
        if (cr2 > 0.7f) m *= 0.8f;
        return Color.Lerp(c.c1 * 0.7f, c.c1, f) * m;
    }

    static Color GasSurf(Vector3 n, CardDef c, float ox, float oy, bool storm)
    {
        float warp = Fbm(n.x * 2f + ox, n.y * 2f + oy, 3);
        float band = Fbm(n.x * 0.8f + ox, n.y * 7f + oy + warp * 1.6f, 4);
        Color col = Color.Lerp(c.c2, c.c1, Mathf.Clamp01(band * 1.6f - 0.3f));
        col = Color.Lerp(col, Color.white, Mathf.Clamp01(Mathf.Sin(n.y * 22f + warp * 6f) * 0.5f - 0.2f) * 0.25f);
        if (storm)
        {
            float sx = (n.x - 0.28f) / 0.2f, sy = (n.y + 0.22f) / 0.1f;
            float e = sx * sx + sy * sy;
            if (e < 1f) col = Color.Lerp(col, Color.Lerp(c.c2, new Color(0.9f, 0.4f, 0.3f), 0.5f), (1f - e) * 0.8f);
        }
        return col;
    }

    // Sphère éclairée. emit (optionnel) = parties lumineuses non affectées par l'ombre.
    static void Sphere(Color[] px, Vector2 c, float R, Func<Vector3, Color> surf, Func<Vector3, float> emit, Color atmo, float atmoStrength)
    {
        Bounds(c, R * 1.3f, out int x0, out int x1, out int y0, out int y1);
        Vector2 l2 = new Vector2(L.x, L.y).normalized;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * S + x;
                Vector2 l = (P(x, y) - c) / R;
                float d = l.magnitude;
                if (d < 1f)
                {
                    var n = new Vector3(l.x, l.y, Mathf.Sqrt(1f - d * d));
                    float lit = 0.06f + 0.94f * Mathf.Clamp01(Vector3.Dot(n, L));
                    float e = emit != null ? emit(n) : 0f;
                    Color col = surf(n) * Mathf.Lerp(lit, 1f, e);
                    px[i] = Color.Lerp(px[i], col, Mathf.Clamp01((1f - d) * R * S * 0.5f));
                }
                if (atmoStrength > 0f && d > 0.8f && d < 1.25f)
                {
                    float k = d < 1f ? (d - 0.8f) / 0.2f : 1f - (d - 1f) / 0.25f;
                    float side = Mathf.Clamp01(Vector2.Dot(l / d, l2) * 0.6f + 0.5f);
                    px[i] += atmo * (k * k * side * atmoStrength);
                }
            }
    }

    static void Rings(Color[] px, Vector2 c, float R, Color col, float ox, bool front)
    {
        float a = -18f * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        Bounds(c, R * 2.3f, out int x0, out int x1, out int y0, out int y1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 q = P(x, y) - c;
                float rx = q.x * ca - q.y * sa, ry = q.x * sa + q.y * ca;
                float e = ry / 0.28f;
                float rr = Mathf.Sqrt(rx * rx + e * e) / R;
                if (rr < 1.3f || rr > 2.15f) continue;
                if ((ry < 0f) != front) continue;
                if (!front && q.magnitude < R) continue;
                float band = Mathf.PerlinNoise(rr * 12f + ox, 0.37f);
                float alpha = Mathf.Clamp01((band - 0.2f) * 1.8f) * Mathf.Clamp01((rr - 1.3f) * 15f) * Mathf.Clamp01((2.15f - rr) * 15f);
                Color rc = col * (0.6f + 0.6f * band); rc.a = 1f;
                int i = y * S + x;
                px[i] = Color.Lerp(px[i], rc, alpha * 0.9f);
            }
    }

    static void Asteroid(Color[] px, Vector2 c, float R, Color col, float ox, float oy, float rough)
    {
        Bounds(c, R * 1.4f, out int x0, out int x1, out int y0, out int y1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 q = (P(x, y) - c) / R;
                float d = q.magnitude;
                float ang = Mathf.Atan2(q.y, q.x);
                float sr = 1f + rough * (Fbm(Mathf.Cos(ang) * 1.3f + ox, Mathf.Sin(ang) * 1.3f + oy, 3) - 0.5f) * 2f;
                if (d >= sr) continue;
                Vector2 l = q / sr;
                float dd = Mathf.Min(l.magnitude, 0.999f);
                var n = new Vector3(l.x, l.y, Mathf.Sqrt(1f - dd * dd));
                float bump = Fbm(q.x * 3f + ox, q.y * 3f + oy, 4);
                n.x += (bump - 0.5f) * 0.6f;
                n.y += (Fbm(q.x * 3f + oy, q.y * 3f + ox, 3) - 0.5f) * 0.6f;
                n.Normalize();
                float lit = 0.05f + 0.95f * Mathf.Clamp01(Vector3.Dot(n, L));
                float crater = Mathf.PerlinNoise(q.x * 5f + ox * 2f, q.y * 5f + oy * 2f);
                float cm = crater > 0.65f ? 0.65f : (crater > 0.6f ? 1.15f : 1f);
                Color cc = col * ((0.75f + 0.5f * bump) * cm * lit); cc.a = 1f;
                int i = y * S + x;
                px[i] = Color.Lerp(px[i], cc, Mathf.Clamp01((sr - d) * R * S * 0.5f));
            }
    }

    static void Star(Color[] px, Vector2 c, float R, Color col, float intensity, float spikes, float ox)
    {
        Bounds(c, Mathf.Max(R * 9f, 0.08f), out int x0, out int x1, out int y0, out int y1);
        Color spikeCol = Color.Lerp(col, Color.white, 0.55f);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 q = P(x, y) - c;
                float d2 = q.sqrMagnitude, d = Mathf.Sqrt(d2);
                float core = Mathf.Exp(-d2 / (R * R * 0.45f));
                float halo = Mathf.Exp(-d / (R * 1.3f)) * 0.5f + Mathf.Exp(-d / (R * 3.5f)) * 0.18f;
                float turb = d < R * 1.3f ? Fbm(q.x / R * 1.5f + ox, q.y / R * 1.5f + ox, 3) - 0.5f : 0f;
                float sx = Mathf.Exp(-Mathf.Abs(q.y) / 0.006f) * Mathf.Exp(-Mathf.Abs(q.x) / (R * 2.8f));
                float sy = Mathf.Exp(-Mathf.Abs(q.x) / 0.006f) * Mathf.Exp(-Mathf.Abs(q.y) / (R * 2.8f));
                Color hot = Color.Lerp(col, Color.white, Mathf.Clamp01(core * 1.3f));
                px[y * S + x] += (hot * (core * (1.3f + turb * 0.8f)) + col * halo + spikeCol * ((sx + sy) * spikes * 0.9f)) * intensity;
            }
    }

    static void Ellipse(Color[] px, Vector2 c, float rx, float ry, float rotDeg, Color col, float strength)
    {
        float a = rotDeg * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        Bounds(c, Mathf.Max(rx, ry) * 1.1f + 0.02f, out int x0, out int x1, out int y0, out int y1);
        float m = Mathf.Min(rx, ry);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 q = P(x, y) - c;
                float ex = q.x * ca - q.y * sa, ey = q.x * sa + q.y * ca;
                float e = Mathf.Sqrt((ex / rx) * (ex / rx) + (ey / ry) * (ey / ry));
                float dist = Mathf.Abs(e - 1f) * m;
                px[y * S + x] += col * (Mathf.Clamp01(1f - dist / 0.01f) * strength);
            }
    }

    static void Beams(Color[] px, Vector2 c, float angDeg, Color col, float len, float width, float strength)
    {
        Vector2 dir = new Vector2(Mathf.Sin(angDeg * Mathf.Deg2Rad), Mathf.Cos(angDeg * Mathf.Deg2Rad));
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 q = P(x, y) - c;
                float along = Mathf.Abs(Vector2.Dot(q, dir));
                float perp = Mathf.Abs(q.x * dir.y - q.y * dir.x);
                float w = width + along * 0.09f;
                float b = Mathf.Exp(-perp / w) * Mathf.Clamp01(1f - along / len);
                px[y * S + x] += Color.Lerp(col, Color.white, b * 0.5f) * (b * strength);
            }
    }

    static void DipoleLoops(Color[] px, float angDeg, Color col)
    {
        Vector2 dir = new Vector2(Mathf.Sin(angDeg * Mathf.Deg2Rad), Mathf.Cos(angDeg * Mathf.Deg2Rad));
        float[] loops = { 0.3f, 0.5f, 0.75f };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 q = P(x, y);
                float d = q.magnitude;
                if (d < 0.05f) continue;
                float s = Mathf.Abs(q.x * dir.y - q.y * dir.x) / d;
                float s2 = s * s;
                foreach (float lv in loops)
                {
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - lv * s2) / 0.009f) * Mathf.Clamp01(d * 6f);
                    px[y * S + x] += col * (a * 0.45f);
                }
            }
    }

    static void Comet(Color[] px, Vector2 head, float len, Color c1, Color c2)
    {
        Vector2 dir = new Vector2(-0.72f, -0.69f).normalized, dir2 = new Vector2(-0.6f, -0.8f).normalized;
        Color headCol = Color.Lerp(Color.white, c1, 0.3f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 q = P(x, y) - head;
                float d = q.magnitude;
                float t = Vector2.Dot(q, dir), perp = (q - dir * t).magnitude;
                float tail = 0f;
                if (t > 0f) { float w = 0.025f + t * 0.2f; tail = Mathf.Exp(-(perp * perp) / (w * w)) * Mathf.Pow(Mathf.Clamp01(1f - t / len), 1.6f); }
                float t2 = Vector2.Dot(q, dir2), p2 = (q - dir2 * t2).magnitude;
                float ion = 0f;
                if (t2 > 0f) { float w2 = 0.01f + t2 * 0.05f; ion = Mathf.Exp(-(p2 * p2) / (w2 * w2)) * Mathf.Pow(Mathf.Clamp01(1f - t2 / (len * 1.2f)), 1.3f); }
                float headGlow = Mathf.Exp(-d * d / 0.0015f) * 1.5f + Mathf.Exp(-d / 0.06f) * 0.6f;
                px[y * S + x] += Color.Lerp(Color.white, c1, Mathf.Clamp01(t * 2f)) * (tail * 0.9f) + c2 * (ion * 0.8f) + headCol * headGlow;
            }
    }

    static void Nebula(Color[] px, Vector2 c, float size, Color c1, Color c2, float ox, float oy, float strength)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 q = (P(x, y) - c) / size;
                float r = q.magnitude;
                float warp = Fbm(q.x * 1.5f + oy, q.y * 1.5f + ox, 3);
                float n1 = Fbm(q.x * 1.8f + ox + warp * 1.5f, q.y * 1.8f + oy + warp * 1.5f, 5);
                float n2 = Fbm(q.x * 2.6f + oy, q.y * 2.6f + ox, 4);
                float radial = Mathf.Clamp01(1f - r * 0.85f); radial *= radial;
                float dens = Mathf.Clamp01((n1 - 0.38f) * 2.5f) * radial;
                Color col = Color.Lerp(c1, c2, Mathf.Clamp01((n2 - 0.3f) * 2f));
                float dark = Mathf.Clamp01((0.42f - n2) * 4f);
                int i = y * S + x;
                px[i] = px[i] * (1f - dark * 0.6f * radial) + col * (dens * strength);
            }
    }

    static void BlackHole(Color[] px, float R, Color c1, Color c2, float ox, bool jets)
    {
        for (int i = 0; i < px.Length; i++)
        {
            float d = P(i % S, i / S).magnitude;
            px[i] += c2 * (Mathf.Exp(-d / 0.4f) * 0.3f);
        }
        if (jets) Beams(px, Vector2.zero, 6f, Color.Lerp(c2, Color.white, 0.3f), 1.3f, 0.01f, 1.4f);
        Disk(px, R, c1, ox, false);

        float a = -12f * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        Color ringCol = Color.Lerp(c1, Color.white, 0.7f), arcCol = Color.Lerp(c1, Color.white, 0.4f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int i = y * S + x;
                Vector2 p = P(x, y);
                float d = p.magnitude;
                px[i] = Color.Lerp(px[i], Color.black, Mathf.Clamp01((R - d) * S * 0.5f));
                float pr = (d - R * 1.06f) / 0.01f;
                px[i] += ringCol * (Mathf.Exp(-pr * pr) * 1.3f);
                float ry = p.x * sa + p.y * ca;
                if (ry > 0f)
                {
                    float la = (d - R * 1.45f) / (R * 0.22f);
                    px[i] += arcCol * (Mathf.Exp(-la * la) * Mathf.Clamp01(ry / R) * 0.9f);
                }
            }
        Disk(px, R, c1, ox, true);
    }

    static void Disk(Color[] px, float R, Color col, float ox, bool front)
    {
        float a = -12f * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 p = P(x, y);
                float rx = p.x * ca - p.y * sa, ry = p.x * sa + p.y * ca;
                float ey = ry / 0.24f;
                float rr = Mathf.Sqrt(rx * rx + ey * ey) / R;
                if (rr < 1.2f || rr > 3.8f) continue;
                if ((ry < 0f) != front) continue;
                float t = (rr - 1.2f) / 2.6f;
                float inten = Mathf.Pow(1f - t, 1.8f) * Mathf.Clamp01((rr - 1.2f) * 6f);
                float ang = Mathf.Atan2(ey, rx);
                float streak = 0.5f + 0.5f * Mathf.PerlinNoise(ang * 2.5f + ox, rr * 5f);
                float doppler = 1f + 0.55f * (-rx / (rr * R));
                px[y * S + x] += Color.Lerp(col, Color.white, Mathf.Clamp01(inten * 0.8f)) * (inten * streak * doppler * 1.5f);
            }
    }

    static void Galaxy(Color[] px, Color c1, Color c2, float ox, float oy)
    {
        float a = 25f * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
        Color coreCol = new Color(1f, 0.9f, 0.75f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Vector2 p = P(x, y);
                float rx = p.x * ca - p.y * sa, ry = (p.x * sa + p.y * ca) / 0.55f;
                float r = Mathf.Sqrt(rx * rx + ry * ry) + 1e-4f;
                float ang = Mathf.Atan2(ry, rx);
                float arm = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * ang - Mathf.Log(r) * 4.5f), 2.5f);
                float n = Fbm(rx * 4f + ox, ry * 4f + oy, 4);
                float disk = Mathf.Exp(-r / 0.33f);
                float dens = arm * (0.35f + n) * disk * 1.7f;
                float core = Mathf.Exp(-r * r / 0.008f) * 1.4f + Mathf.Exp(-r / 0.08f) * 0.5f;
                Color armCol = Color.Lerp(c1, c2, Mathf.Clamp01(r * 1.7f + (n - 0.5f)));
                px[y * S + x] += armCol * dens + coreCol * core + c1 * (disk * 0.12f);
            }
    }
}
