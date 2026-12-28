using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

// Créer une carte avec la poussière (vitrine, objet CardDetail/Creation) :
// - Poussière à Nébuleuse : des rubans de poussière tournent autour de la carte et la construisent peu à peu ;
// - Supernova : la poussière construit une étoile, elle s'effondre, explose, et ses débris reviennent former la carte.
// Les images viennent de Blender (Tools/Blender), en vidéo : la poussière est sur fond noir, ajoutée par-dessus l'écran.
// La même vidéo sert pour toutes les cartes : c'est la vraie carte 3D que CreationCarte.shader dévoile, à l'heure de la vidéo.
// Toucher l'écran = passer. Vidéo illisible : Ready reste faux, et CardDetailPopup garde l'ancienne animation.
public class CardCreation : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] VideoPlayer player;
    [SerializeField] VideoClip dustClip, novaClip;
    [SerializeField] Graphic veil;                 // fond noir derrière la carte, prend aussi le toucher
    [SerializeField] RawImage dust, nova;          // devant la carte, le pivot de l'image est au centre de la carte (nova : image plus haute, pour les grands écrans)
    [SerializeField] Material cardMaterial;        // CreationCarte.mat

    [Header("Poussière (secondes de la vidéo)")]
    [SerializeField] float backGone = 0.85f;       // le dos de la carte a disparu
    [SerializeField] float formStart = 0.8f, formEnd = 2.94f, dustReveal = 3f;
    [SerializeField] float[] speeds = { 2f, 1.7f, 1.35f, 1f };   // par rareté : une carte commune va plus vite
    [SerializeField, Range(0f, 1f)] float veilAlpha = 0.85f;
    [SerializeField] Vector2 dustSource = new Vector2(472f, 522f);   // d'où sort la poussière, depuis le centre de la carte
    [Header("Supernova (mêmes temps que Tools/Blender/ExplosionSupernova/explosion.py et que la piste de son)")]
    [SerializeField] float novaPaid = 1.4f;        // toute la poussière a quitté le compteur
    [SerializeField] float novaShakeStart = 1.1f, novaCollapse = 2.3f, novaBoom = 2.8f;
    [SerializeField] float novaFormStart = 4.15f, novaFormEnd = 5.94f, novaReveal = 6f;
    [SerializeField] float novaFade = 0.9f;        // le reste du gaz s'efface derrière la carte

    RenderTexture rt;
    Material mat;
    RectTransform pop, counter;
    Card3DDisplay card;
    Color color;
    System.Action<float> onPaid;                   // 0..1 : la poussière quitte le compteur
    System.Action onReveal, onDone;
    bool isNova, playing, revealed, formed, boom, failed;
    Graphic[] counterParts;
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
        var clip = r == Rarity.Supernova ? novaClip : dustClip;
        if (player.clip == clip && (player.isPrepared || failed)) return;
        failed = false;
        Free();
        player.clip = clip;
        rt = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32) { name = "Creation" };
        player.targetTexture = rt;
        nova.texture = dust.texture = rt;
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
        nova.texture = dust.texture = null;
        if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
    }

    void OnDestroy() { if (rt != null) rt.Release(); if (mat != null) Destroy(mat); }

    void SetLayers(bool on)
    {
        veil.gameObject.SetActive(on);
        nova.gameObject.SetActive(on && isNova);
        dust.gameObject.SetActive(on && !isNova);
    }

    public void Play(CardDef def, RectTransform popRoot, Card3DDisplay display, RectTransform dustCounter, System.Action<float> paid, System.Action reveal, System.Action done)
    {
        pop = popRoot; card = display; counter = dustCounter; onPaid = paid; onReveal = reveal; onDone = done;
        color = RarityInfo.GetColor(def.rarity);
        isNova = def.rarity == Rarity.Supernova;
        speed = isNova ? 1f : speeds[Mathf.Min((int)def.rarity, speeds.Length - 1)];
        clock = stuck = 0f;
        revealed = formed = boom = false;
        playing = true;

        // Ordre d'affichage : voile, puis la carte, puis la poussière, puis le compteur
        popScale = pop.localScale.x;
        popIndex = pop.GetSiblingIndex();
        transform.SetAsLastSibling();
        pop.SetParent(transform, true);
        pop.SetSiblingIndex(veil.transform.GetSiblingIndex() + 1);
        counterHome = counter.position;
        counterParts = counter.GetComponentsInChildren<Graphic>();
        counter.SetAsLastSibling();
        Vector3 center = pop.position;
        nova.transform.position = dust.transform.position = center;
        Tween.Run(counter, Tween.ChMove, 0.25f, Ease.OutCubic, k => counter.position = Vector3.Lerp(counterHome, SourceAt(), k));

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
        SetLayerAlpha(0f);

        Sfx.DuckMusic(true);
        Sfx.Dust();
        if (!isNova)
        {
            Sfx.Whoosh(0.7f);
            float total = dustReveal / speed;
            Tween.Delay(this, Mathf.Max(0f, total - 2.2f), () => { if (playing && !revealed) Sfx.StartRiser(Mathf.Min(2.2f, total), 0.3f + 0.1f * (int)def.rarity); });
        }
        player.playbackSpeed = speed;
        Tween.Delay(this, 0.06f, () => 
        {
            if (!playing || revealed) return;
            player.Play();
            if (isNova) Sfx.StartSupernova();
        });   // après la petite pause du 1er affichage (sinon la vidéo prend de l'avance)
    }

    // Le compteur vient se placer là où la poussière sort de la vidéo (l'écran est plus haut que la vidéo)
    Vector3 SourceAt()
    {
        var parent = (RectTransform)dust.transform.parent;
        Vector2 icon = new Vector2(counter.rect.width * 0.5f - 18f, 0f);   // l'étoile est au bout à droite
        return parent.TransformPoint(parent.InverseTransformPoint(dust.transform.position) + (Vector3)(dustSource - icon));
    }

    void SetLayerAlpha(float a) => veil.canvasRenderer.SetAlpha(a * (isNova ? 1f : veilAlpha));
    void SetCounterAlpha(float a) { foreach (var g in counterParts) g.canvasRenderer.SetAlpha(a); }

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

        if (revealed) return;
        if (isNova) UpdateNova();
        UpdateCard();
        if (!revealed) onPaid?.Invoke(Mathf.SmoothStep(0f, 1f, clock / (isNova ? novaPaid : dustReveal * 0.75f)));
    }

    // La vraie carte : le dos s'efface, puis elle apparaît là où les grains se posent
    void UpdateCard()
    {
        float start = isNova ? novaFormStart : formStart, end = isNova ? novaFormEnd : formEnd;
        SetLayerAlpha(Mathf.SmoothStep(0f, 1f, clock / 0.5f));
        if (!formed)
        {
            mat.SetFloat(Alpha, 1f - Mathf.SmoothStep(0f, 1f, clock / backGone));
            if (clock >= start) { formed = true; card.ShowFront(); mat.SetFloat(Alpha, 1f); }
        }
        if (formed) mat.SetFloat(Forme, Mathf.Clamp01((clock - start) / (end - start)) * 1.02f);
        if (clock >= (isNova ? novaReveal : dustReveal)) Reveal();
    }

    // L'écran tremble de plus en plus avec l'étoile, se calme dans le noir, puis tout explose
    void UpdateNova()
    {
        SetCounterAlpha(1f - Mathf.SmoothStep(0f, 1f, (clock - novaPaid) / 0.5f));
        if (clock > novaShakeStart && clock < novaCollapse)
        {
            float k = Mathf.InverseLerp(novaShakeStart, novaCollapse, clock);
            Juice.Shake(Time.deltaTime * (0.6f + 1.4f * k));
        }
        if (boom || clock < novaBoom) return;
        boom = true;
        Juice.Vibrate();
        Juice.Shake(1f);
        Juice.BloomPulse(5f);           // l'éclair et l'onde de choc sont déjà dans la vidéo
    }

    void Reveal()
    {
        revealed = true;
        if (isNova) Sfx.FadeRiser(clock < novaFormEnd ? 0.12f : 1.2f); else Sfx.StopRiser();   // passée avant la fin : fondu très court
        onPaid?.Invoke(1f);
        if (!formed) card.ShowFront();
        card.SetMaterial(null);
        card.still = false;
        card.onTap = null;
        card.Studio.SetFxEnabled(true);
        pop.localScale = Vector3.one * popScale;
        if (isNova) Tween.Run(nova, Tween.ChOther, 0.35f, Ease.OutQuad, SetCounterAlpha);
        onReveal?.Invoke();
        Tween.Run(counter, Tween.ChMove, 0.35f, Ease.OutCubic, k => counter.position = Vector3.Lerp(SourceAt(), counterHome, k));
        Tween.Run(veil, Tween.ChFade, isNova ? novaFade : 0.5f, Ease.OutQuad, k => SetLayerAlpha(1f - k));
        var image = isNova ? nova : dust;
        Tween.Run(image, Tween.ChFade, isNova ? novaFade : 0.5f, Ease.Linear, k => image.canvasRenderer.SetAlpha(1f - k));
        Tween.Delay(this, isNova ? novaFade + 0.05f : 0.55f, () => { if (playing) Finish(); });
    }

    void Finish()
    {
        playing = false;
        player.Stop();
        Sfx.DuckMusic(false);
        SetLayers(false);
        dust.canvasRenderer.SetAlpha(1f);
        nova.canvasRenderer.SetAlpha(1f);
        SetCounterAlpha(1f);
        counter.position = counterHome;
        pop.SetParent(transform.parent, true);
        pop.SetSiblingIndex(popIndex);
        pop.localScale = Vector3.one * popScale;
        card.SetMaterial(null);
        card.still = false;
        onDone?.Invoke();
    }
}
