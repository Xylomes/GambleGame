using UnityEngine;
using UnityEngine.UI;

// Carrousel de l'accueil : le booster 3D au milieu, les boosters des albums voisins (simples images) de chaque côté.
// Seul le sachet du milieu est filmé en 3D. Quand un voisin arrive au milieu, le sachet 3D prend sa place :
// à cet instant les deux sont droits (Pack3DStudio.calm) et identiques, l'échange ne se voit pas.
// Images fabriquées par le menu « Supernova TCG > Refaire les images des boosters ».
public class PackCarousel : MonoBehaviour
{
    [System.Serializable]
    class PackImage { public string set; public Texture image; }

    [SerializeField] PackImage[] images;       // une par album ; la 1re (sans nom) = tous les albums
    [SerializeField] PackView pack;            // le sachet 3D, dans « center »
    [SerializeField] RectTransform center;
    [SerializeField] RectTransform badge;      // nombre de boosters : caché pendant le glissement
    [SerializeField] CanvasGroup[] sides;      // 4 images, aux places -2, -1, +1, +2
    [SerializeField] Image[] dots;             // un point par album
    [SerializeField] float spacing = 370f, sideScale = 0.54f, sideDrop = 30f, slideTime = 0.55f;
    [SerializeField] Color sideTint = new Color(0.55f, 0.55f, 0.6f);
    [SerializeField] Color dotOn = Color.white, dotOff = Color.grey;

    static readonly int[] Places = { -2, -1, 1, 2 };
    RawImage[] pictures;
    int album, next = -1;      // next : album qui arrive au milieu (-1 = aucun glissement en cours)
    float slide, packScale = 1f, calm;

    static int Count => CardDatabase.Sets.Count + 1;

    Texture ImageOf(int i)
    {
        i = (i + Count) % Count;
        string set = i == 0 ? "" : CardDatabase.Sets[i - 1];
        var image = (System.Array.Find(images, p => p.set == set) ?? images[0]).image;
        return PackText.Write(image.name, image, PackText.OnImage, image.name);
    }

    // Affiche un album sans animation (0 = tous)
    public void Show(int newAlbum)
    {
        if (pictures == null) pictures = System.Array.ConvertAll(sides, s => s.GetComponentInChildren<RawImage>(true));
        album = newAlbum;
        next = -1;
        slide = 0f;
        Pack3DStudio.I.SetAlbum(album == 0 ? "" : CardDatabase.Sets[album - 1]);
        for (int i = 0; i < sides.Length; i++) pictures[i].texture = ImageOf(album + Places[i]);
        ShowDot(album);
        Tween.Scale(badge, 1f, 0.35f, Ease.OutBack);
        Place();
    }

    public void SetPackScale(float s) { packScale = s; Place(); }

    // Le booster suit le doigt (x : déplacement du doigt, en unités de l'interface)
    public void Drag(float x)
    {
        slide = Mathf.Clamp(x / spacing, -1f, 1f);
        Place();
    }

    // Doigt relâché trop tôt : retour au milieu
    public void Release() => Run(0f, album);

    // dir : 1 = album suivant (les boosters vont vers la gauche)
    public void Slide(int dir, int newAlbum)
    {
        ShowDot(newAlbum);
        Run(-dir, newAlbum);
    }

    void Run(float to, int arriving)
    {
        next = arriving;
        float from = slide;
        Tween.Run(this, Tween.ChOther, slideTime, Ease.OutCubic, k =>
        {
            if (next < 0) return;   // déjà terminé par Finish
            slide = Mathf.Lerp(from, to, k);
            Place();
        }, Finish);
    }

    // Termine tout de suite le glissement en cours
    public void Finish()
    {
        if (next >= 0) Show(next);
    }

    void ShowDot(int current)
    {
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].gameObject.SetActive(i < Count);
            dots[i].color = i == current ? dotOn : dotOff;
            dots[i].rectTransform.localScale = Vector3.one * (i == current ? 1.6f : 1f);
        }
    }

    void Place()
    {
        float away = Mathf.Abs(slide);
        center.anchoredPosition = Position(slide);
        center.localScale = Vector3.one * Mathf.Lerp(1f, sideScale, away);
        pack.Tint = Color.Lerp(Color.white, sideTint, away);
        if (away > 0f) badge.localScale = Vector3.one * Mathf.Clamp01(1f - away * 6f);
        if (pictures == null) return;
        for (int i = 0; i < sides.Length; i++)
        {
            float x = Places[i] + slide, far = Mathf.Abs(x);
            var rt = (RectTransform)sides[i].transform;
            rt.anchoredPosition = Position(x);
            rt.localScale = Vector3.one * (packScale * Mathf.Lerp(1f, sideScale, far));
            sides[i].alpha = Mathf.Clamp01(2f - far);
            pictures[i].color = Color.Lerp(Color.white, sideTint, far);
            if (far < away) rt.SetAsLastSibling();   // le plus proche du milieu passe devant
        }
        if (away <= 0.5f) center.SetAsLastSibling();
    }

    Vector2 Position(float x) => new Vector2(x * spacing, -sideDrop * Mathf.Min(1f, Mathf.Abs(x)));

    // Le sachet 3D se redresse dès qu'il glisse, puis recommence doucement à se balancer
    void Update()
    {
        float want = Mathf.Clamp01(Mathf.Abs(slide) * 6f);
        calm = want > calm ? want : Mathf.MoveTowards(calm, want, Time.deltaTime / 0.8f);
        Pack3DStudio.I.calm = calm;
    }

    void OnDisable()
    {
        calm = 0f;
        if (Pack3DStudio.I != null) Pack3DStudio.I.calm = 0f;
    }
}
