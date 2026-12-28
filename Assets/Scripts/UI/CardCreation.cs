using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

// Créer une carte avec la poussière (vitrine, objet CardDetail/Creation) :
// - Poussière à Nébuleuse : des rubans de poussière tournent autour de la carte et la construisent peu à peu ;
// - Supernova : le nuage s'effondre, une étoile s'allume, la carte sort de l'éclair.
// Les images viennent de Blender (Tools/Blender), en vidéo : la poussière est sur fond noir, ajoutée par-dessus l'écran.
// La même vidéo sert pour toutes les cartes : c'est la vraie carte 3D que CreationCarte.shader dévoile, à l'heure de la vidéo.
// Toucher l'écran = passer. Vidéo illisible : Ready reste faux, et CardDetailPopup garde l'ancienne animation.
public class CardCreation : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] VideoPlayer player;
    [SerializeField] VideoClip dustClip, starClip;
    [SerializeField] Graphic veil;                 // fond noir derrière la carte, prend aussi le toucher
    [SerializeField] RawImage star;                // derrière la carte, l'étoile au centre de la carte
    [SerializeField] RawImage dust;                // devant la carte
    [SerializeField] Graphic flash;                // blanc, juste avant que la carte sorte de l'étoile
    [SerializeField] Material cardMaterial;        // CreationCarte.mat

    [Header("Poussière (secondes de la vidéo)")]
    [SerializeField] float backGone = 0.85f;       // le dos de la carte a disparu
    [SerializeField] float formStart = 0.8f, formEnd = 2.94f, dustReveal = 3f;
    [SerializeField] float[] speeds = { 2f, 1.7f, 1.35f, 1f };   // par rareté : une carte commune va plus vite
    [SerializeField, Range(0f, 1f)] float veilAlpha = 0.85f;
    [SerializeField] Vector2 dustSource = new Vector2(472f, 522f);   // d'où sort la poussière, depuis le centre de la carte
    [Header("Naissance d'étoile")]
    [SerializeField] float starReveal = 3.38f;
    [SerializeField] float starFade = 1.1f;        // la scène s'efface derrière la carte

    RenderTexture rt;
    Material mat;
    RectTransform pop, counter;
    Card3DDisplay card;
    Color color;
    System.Action<float> onPaid;                   // 0..1 : la poussière quitte le compteur
    System.Action onReveal, onDone;
    bool isStar, playing, revealed, formed, failed;
    float clock, speed, stuck, popScale;
    int popIndex;
    Vector3 counterHome;

    static readonly int Forme = Shader.PropertyToID("_Forme"), Alpha = Shader.PropertyToID("_Alpha"), Bord = Shader.PropertyToID("_Bord");

    public bool Ready => !failed && player.isPrepared && !playing;
    public bool Playing => playing;

    void Awake()
    {
        player.errorReceived += (p, message) => { failed = true; Debug.LogWarning("Création de carte, vidéo illisible : " + message); };
    }

    // À l'ouverture d'une carte qu'on n'a pas : la vidéo est prête quand on touche CRÉER
    public void Prepare(Rarity r)
    {
        if (playing) return;
        gameObject.SetActive(true);
        SetLayers(false);
        var clip = r == Rarity.Supernova ? starClip : dustClip;
        if (player.clip == clip && (player.isPrepared || failed)) return;
        failed = false;
        Free();
        player.clip = clip;
        rt = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Creation" };
        player.targetTexture = rt;
        star.texture = dust.texture = rt;
        player.Prepare();
    }

    // Vitrine fermée, ou carte déjà possédée : rend la mémoire
    public void Release()
    {
        if (playing) Finish();
        player.Stop();
        player.clip = null;
        Free();
        gameObject.SetActive(false);
    }

    void Free()
    {
        player.targetTexture = null;
        star.texture = dust.texture = null;
        if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
    }

    void OnDestroy() { if (rt != null) rt.Release(); if (mat != null) Destroy(mat); }

    void SetLayers(bool on)
    {
        veil.gameObject.SetActive(on);
        star.gameObject.SetActive(on && isStar);
        flash.gameObject.SetActive(on && isStar);
        dust.gameObject.SetActive(on && !isStar);
    }

    public void Play(CardDef def, RectTransform popRoot, Card3DDisplay display, RectTransform dustCounter, System.Action<float> paid, System.Action reveal, System.Action done)
    {
        pop = popRoot; card = display; counter = dustCounter; onPaid = paid; onReveal = reveal; onDone = done;
        color = RarityInfo.GetColor(def.rarity);
        isStar = def.rarity == Rarity.Supernova;
        speed = isStar ? 1f : speeds[Mathf.Min((int)def.rarity, speeds.Length - 1)];
        clock = stuck = 0f;
        revealed = formed = false;
        playing = true;

        // Ordre d'affichage : Voile et étoile, puis la carte, puis la poussière, puis le compteur
        popScale = pop.localScale.x;
        popIndex = pop.GetSiblingIndex();
        transform.SetAsLastSibling();
        pop.SetParent(transform, true);
        pop.SetSiblingIndex(dust.transform.GetSiblingIndex());
        counterHome = counter.position;
        counter.SetAsLastSibling();
        Vector3 center = pop.position;
        star.transform.position = center;
        dust.transform.position = center;          // le pivot de l'image est au centre de la carte
        if (!isStar) Tween.Run(counter, Tween.ChMove, 0.25f, Ease.OutCubic, k => counter.position = Vector3.Lerp(counterHome, SourceAt(), k));

        if (mat == null) mat = new Material(cardMaterial);
        mat.SetFloat(Forme, 1.2f);
        mat.SetFloat(Alpha, 1f);
        mat.SetColor(Bord, color * 1.5f);
        card.SetMaterial(mat);
        card.still = true;
        card.onTap = Skip;
        card.Studio.SetFxEnabled(false);
        veil.color = Color.black;
        veil.canvasRenderer.SetAlpha(0f);
        SetLayers(true);
        flash.canvasRenderer.SetAlpha(0f);
        SetLayerAlpha(0f);

        Sfx.DuckMusic(true);
        Sfx.Dust();
        Sfx.Whoosh(isStar ? 0.6f : 0.7f);
        float total = (isStar ? starReveal : dustReveal) / speed;
        Tween.Delay(this, Mathf.Max(0f, total - 2.2f), () => { if (playing && !revealed) Sfx.StartRiser(Mathf.Min(2.2f, total), 0.3f + 0.1f * (int)def.rarity); });
        if (isStar) Tween.Delay(this, starReveal * 0.88f, () => { if (playing && !revealed) Sfx.Zap(); });
        player.playbackSpeed = speed;
        Tween.Delay(this, 0.06f, () => { if (playing && !revealed) player.Play(); });   // après la petite pause du 1er affichage (sinon la vidéo prend de l'avance)
    }

    // Le compteur vient se placer là où la poussière sort de la vidéo (l'écran est plus haut que la vidéo)
    Vector3 SourceAt()
    {
        var parent = (RectTransform)dust.transform.parent;
        Vector2 icon = new Vector2(counter.rect.width * 0.5f - 18f, 0f);   // l'étoile est au bout à droite
        return parent.TransformPoint(parent.InverseTransformPoint(dust.transform.position) + (Vector3)(dustSource - icon));
    }

    void SetLayerAlpha(float a) { star.canvasRenderer.SetAlpha(isStar ? a : 0f); veil.canvasRenderer.SetAlpha(a * (isStar ? 1f : veilAlpha)); }

    // Toucher : tout de suite la carte
    public void OnPointerClick(PointerEventData e) => Skip();
    void Skip() { if (playing && !revealed && clock > 0.25f) Reveal(); }

    void Update()
    {
        if (!playing) return;
        // Horloge du jeu, recalée en douceur sur la vidéo : les grains et la carte restent ensemble
        float dt = Time.deltaTime * speed, video = (float)player.time;
        bool ended = !player.isPlaying && clock > 0.5f;
        stuck = video < 0.02f ? stuck + Time.unscaledDeltaTime : 0f;
        if (stuck > 1.5f && !revealed) Reveal();             // la vidéo ne part pas : on n'attend pas
        clock = ended || revealed ? clock + dt : video < 0.02f ? 0f : Mathf.Lerp(clock + dt, video, 1f - Mathf.Exp(-12f * Time.deltaTime));

        if (isStar) UpdateStar(); else UpdateDust();
        if (!revealed) onPaid?.Invoke(Mathf.SmoothStep(0f, 1f, clock / ((isStar ? starReveal : dustReveal) * 0.75f)));
    }

    void UpdateDust()
    {
        if (!revealed)
        {
            SetLayerAlpha(Mathf.SmoothStep(0f, 1f, clock / 0.5f));
            if (!formed)
            {
                mat.SetFloat(Alpha, 1f - Mathf.SmoothStep(0f, 1f, clock / backGone));
                if (clock >= formStart) { formed = true; card.ShowFront(); mat.SetFloat(Alpha, 1f); }
            }
            if (formed) mat.SetFloat(Forme, Mathf.Clamp01((clock - formStart) / (formEnd - formStart)) * 1.02f);
            if (clock >= dustReveal) Reveal();
        }
    }

    void UpdateStar()
    {
        if (revealed) return;
        SetLayerAlpha(Mathf.SmoothStep(0f, 1f, clock / 0.55f));
        float k = Mathf.SmoothStep(0f, 1f, clock / 0.7f);        // le dos de la carte est aspiré par le nuage
        pop.localScale = Vector3.one * (popScale * (1f - 0.9f * k));
        pop.localEulerAngles = new Vector3(0f, 0f, -63f * k);
        mat.SetFloat(Alpha, 1f - k * k);
        float f = Mathf.InverseLerp(starReveal * 0.92f, starReveal, clock);
        flash.canvasRenderer.SetAlpha(f * f * f);
        if (clock >= starReveal) Reveal();
    }

    void Reveal()
    {
        revealed = true;
        Sfx.StopRiser();
        onPaid?.Invoke(1f);
        if (!formed) card.ShowFront();
        card.SetMaterial(null);
        card.still = false;
        card.onTap = null;
        card.Studio.SetFxEnabled(true);
        pop.localEulerAngles = Vector3.zero;
        if (isStar)
        {
            pop.localScale = Vector3.one * 0.02f;
            Tween.Scale(pop, popScale, 0.55f, Ease.OutBack);
            card.Spin(0.75f);
        }
        else pop.localScale = Vector3.one * popScale;
        flash.gameObject.SetActive(false);                       // RevealFX prend la suite avec son propre éclair
        onReveal?.Invoke();
        if (!isStar) Tween.Run(counter, Tween.ChMove, 0.35f, Ease.OutCubic, k => counter.position = Vector3.Lerp(SourceAt(), counterHome, k));
        Tween.Run(veil, Tween.ChFade, isStar ? starFade : 0.5f, Ease.OutQuad, k => SetLayerAlpha(1f - k));
        Tween.Run(dust, Tween.ChFade, 0.5f, Ease.Linear, k => dust.canvasRenderer.SetAlpha(1f - k));
        Tween.Delay(this, isStar ? starFade + 0.05f : 0.55f, () => { if (playing) Finish(); });
    }

    void Finish()
    {
        playing = false;
        player.Stop();
        Sfx.DuckMusic(false);
        SetLayers(false);
        dust.canvasRenderer.SetAlpha(1f);
        counter.position = counterHome;
        pop.SetParent(transform.parent, true);
        pop.SetSiblingIndex(popIndex);
        pop.localScale = Vector3.one * popScale;
        card.SetMaterial(null);
        card.still = false;
        onDone?.Invoke();
    }
}
