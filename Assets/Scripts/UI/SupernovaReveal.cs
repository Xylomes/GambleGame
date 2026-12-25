using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Grande scène des Supernova et des Hyper dans un booster (objet OpeningScreen/EpicFX/SceneSupernova).
// Vient après les 5 étoiles du suspense, avant que la carte montre sa face :
// - Intro : des cercles gravés tournent, le nuage gagne le dos de la carte, tout se verrouille ;
//   puis un trou noir s'ouvre, avale les cercles et la carte, et se referme.
//   Hyper : une 1re explosion dorée est aspirée en arrière et devient bleue (on ne devine pas l'Hyper avant).
// - Explode : l'explosion ; la carte revient pendant que le gaz s'écarte et s'efface.
// Deux grands calques (shader UI Supernova Reveal), rangés dans Stage juste derrière et devant la carte pendant la scène.
public class SupernovaReveal : MonoBehaviour
{
    [SerializeField] Image back, front;            // calques derrière et devant la carte
    [SerializeField] float introTime = 3.5f;       // cercles + trou noir (secondes)
    [SerializeField] float suckTime = 0.55f;       // Hyper : l'explosion dorée repart en arrière
    [SerializeField] float hyperPower = 1.3f;      // l'explosion bleue est plus forte
    [SerializeField] float afterTime = 3.4f;       // le gaz s'efface

    const float LockAt = 0.42f;                    // moment (0..1) où les cercles se verrouillent (le shader suit le même temps)
    const float CardHalf = 265f;                   // demi-largeur d'une carte (l'unité du shader)

    Material mb, mf;
    bool hurry;
    float alpha = 1f;
    Coroutine after;

    void Set(string n, float v) { mb.SetFloat(n, v); mf.SetFloat(n, v); }

    public void Hurry() => hurry = true;           // écran touché : on passe à l'explosion

    // Range les calques (nouveau booster ; à appeler avant de détruire les cartes de Stage)
    public void ResetAll()
    {
        StopAllCoroutines();
        after = null;
        foreach (var im in new[] { back, front })
        {
            im.gameObject.SetActive(false);
            im.transform.SetParent(transform, false);
        }
    }

    void Prepare(CardView cv)
    {
        ResetAll();
        if (mb == null)                            // copies : ne pas modifier le fichier du matériau
        {
            back.material = mb = new Material(back.material);
            front.material = mf = new Material(front.material);
        }
        // Assez grand pour couvrir tout l'écran, quel que soit le téléphone
        var stage = (RectTransform)cv.transform.parent;
        var screen = ((RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform).rect;
        Vector2 half = new Vector2(screen.width / 2f + 60f, screen.height / 2f + Mathf.Abs(cv.rt.anchoredPosition.y) + 160f);
        foreach (var im in new[] { back, front })
        {
            im.transform.SetParent(stage, false);
            im.rectTransform.anchoredPosition = cv.rt.anchoredPosition;
            im.rectTransform.sizeDelta = half * 2f;
            im.rectTransform.localScale = Vector3.one;
        }
        front.transform.SetAsLastSibling();
        back.transform.SetSiblingIndex(cv.transform.GetSiblingIndex());   // juste derrière la carte
        mb.SetVector("_Half", half / CardHalf); mf.SetVector("_Half", half / CardHalf);
        mb.SetFloat("_Front", 0f); mf.SetFloat("_Front", 1f);
        Set("_Blue", 0f); Set("_Power", 1f); Set("_E", -1f); Set("_A", 0f); Set("_Dark", 0f);
        back.gameObject.SetActive(true); front.gameObject.SetActive(true);
        Fade(1f);
        hurry = false;
    }

    void Fade(float a) { alpha = a; back.canvasRenderer.SetAlpha(a); front.canvasRenderer.SetAlpha(a); }

    // Lancé par OpeningScreen (s'arrête avec lui)
    public IEnumerator Intro(CardView cv, Card3DStudio studio, bool hyper)
    {
        Prepare(cv);
        var rt = cv.rt;
        Vector2 home = rt.anchoredPosition;
        bool locked = false, eaten = false;
        Sfx.StartRiser(introTime, 0.8f);
        Juice.SetVignette(0.9f);

        for (float u = 0f; u < introTime && !hurry; u += Time.deltaTime)
        {
            float a = u / introTime;
            float b = Mathf.Clamp01(a / 0.46f);                    // les cercles
            float k = Mathf.InverseLerp(0.56f, 0.82f, a);          // la carte tombe dans le trou noir
            rt.localScale = Vector3.one * Mathf.Max(0.001f, (1f + 0.05f * b) * (1f - k * k));
            rt.localEulerAngles = new Vector3(0f, 0f, 5f * Mathf.Sin(b * 7f) * (1f - b) + 300f * k * k * k);
            rt.anchoredPosition = home + Random.insideUnitCircle * (8f * b * b * (1f - k))
                                + new Vector2(Mathf.Sin(k * 7f), Mathf.Cos(k * 7f) - 1f) * (180f * k * (1f - k));
            Set("_A", a);
            Set("_Dark", k);                       // sinon on devine la carte suivante de la pile
            float l = Mathf.Clamp01(a / LockAt);
            studio.SetSupernovaBack(true, l * 1.05f, 0.35f + 0.65f * l);
            if (a >= LockAt && !locked)
            {
                locked = true;
                Sfx.Thud();
                Juice.Shake(0.55f); Juice.BloomPulse(2.5f); Juice.Vibrate();
                Tween.Punch(front.transform, 0.05f, 0.3f); Tween.Punch(back.transform, 0.05f, 0.3f);
            }
            if (k > 0f && !eaten) { eaten = true; Sfx.Whoosh(0.6f); }
            Juice.Shake(Time.deltaTime * 2.2f * a * a);
            yield return null;
        }
        rt.anchoredPosition = home;
        rt.localEulerAngles = Vector3.zero;
        rt.localScale = Vector3.one * 0.001f;

        if (hyper && !hurry)
        {
            Sfx.Thud(); Sfx.Zap();
            Set("_Dark", 1f);
            Juice.Flash(new Color(1f, 1f, 1f, 0.6f), 0.35f);
            Juice.Shake(0.6f); Juice.BloomPulse(2.5f);
            for (float u = 0f; u < 0.42f && !hurry; u += Time.deltaTime) { Set("_E", 0.55f * Ease.OutCubic(u / 0.42f)); yield return null; }
            for (float u = 0f; u < suckTime && !hurry; u += Time.deltaTime)
            {
                float k = u / suckTime;
                Set("_E", Mathf.Lerp(0.55f, 0.02f, k * k));
                Set("_Blue", Mathf.SmoothStep(0f, 1f, k));
                Set("_Power", 1f - 0.45f * k);
                Juice.Shake(Time.deltaTime * 3f);
                yield return null;
            }
        }
        rt.localScale = Vector3.one * 0.05f;       // EpicReveal.Impact la ramène à sa taille
    }

    // L'explosion (flash, sons et étincelles : EpicReveal.Impact)
    public void Explode(bool hyper)
    {
        Set("_Dark", 0f);
        Set("_Blue", hyper ? 1f : 0f);
        Set("_Power", hyper ? hyperPower : 1f);
        after = StartCoroutine(After());
    }

    IEnumerator After()
    {
        for (float u = 0f; u < afterTime; u += Time.deltaTime)
        {
            Set("_E", u);
            Fade(1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(afterTime - 1f, afterTime, u)));
            yield return null;
        }
        ResetAll();
    }

    // La carte est rangée avant la fin : le gaz s'efface vite
    public void Release()
    {
        if (after == null) return;
        StopCoroutine(after);
        after = StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float from = alpha;
        for (float u = 0f; u < 1f; u += Time.deltaTime / 0.25f) { Fade(from * (1f - u)); yield return null; }
        ResetAll();
    }
}
