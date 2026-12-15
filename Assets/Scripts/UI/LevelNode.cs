using UnityEngine;
using UnityEngine.UI;

// Un niveau sur la carte du ciel (prefab Assets/Prefabs/LevelNode.prefab, 10 exemplaires posés dans la scène).
// Verrouillé (gris), à jouer (violet qui pulse), battu (doré avec une étoile). Le 10e est le boss : sa photo est dans le rond.
public class LevelNode : MonoBehaviour
{
    [SerializeField] JuicyButton button;
    [SerializeField] Text number;
    [SerializeField] GameObject star;          // niveau battu
    [SerializeField] GameObject lockMark;      // niveau verrouillé
    [SerializeField] RawImage bossPhoto;       // boss seulement (dans un masque rond)
    [SerializeField] Text bossLabel;           // « BOSS »
    [SerializeField] Color lockedColor = new Color(0.22f, 0.22f, 0.3f);
    [SerializeField] Color openColor = new Color(0.45f, 0.3f, 0.95f);
    [SerializeField] Color clearedColor = new Color(1f, 0.7f, 0.18f);

    public JuicyButton Button => button;
    bool pulse;

    public void Setup(int level, bool unlocked, bool cleared, CardDef boss)
    {
        number.text = level.ToString();
        number.gameObject.SetActive(boss == null && unlocked);
        star.SetActive(cleared);
        lockMark.SetActive(!unlocked);
        button.interactable = unlocked;
        button.SetColor(!unlocked ? lockedColor : cleared ? clearedColor : openColor);
        if (bossPhoto != null)
        {
            bossPhoto.gameObject.SetActive(boss != null && unlocked);
            if (boss != null && unlocked) bossPhoto.texture = Proc.Art(boss);
        }
        if (bossLabel != null) bossLabel.gameObject.SetActive(boss != null);
        pulse = unlocked && !cleared;   // le prochain niveau à jouer
        transform.localScale = Vector3.one;
    }

    void Update()
    {
        if (!pulse) return;
        float s = 1f + 0.06f * Mathf.Sin(Time.time * 4f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
