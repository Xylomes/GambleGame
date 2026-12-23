using UnityEngine;
using UnityEngine.UI;

// Un niveau sur la carte du ciel (prefab Assets/Prefabs/LevelNode.prefab, 10 exemplaires posés dans la scène).
// Verrouillé (gris), à jouer (clair, qui pulse), battu (doré avec une étoile). Le 10e est le boss : sa photo est dans le rond (sombre tant qu'il est verrouillé).
public class LevelNode : MonoBehaviour
{
    [SerializeField] JuicyButton button;
    [SerializeField] Text number;
    [SerializeField] GameObject star;          // niveau battu
    [SerializeField] RawImage bossPhoto;       // boss seulement (dans un masque rond)
    [SerializeField] Text bossLabel;           // « BOSS »
    [SerializeField] Color lockedColor = new Color(0.13f, 0.14f, 0.18f);
    [SerializeField] Color lockedNumber = new Color(0.45f, 0.46f, 0.52f);
    [SerializeField] Color openColor = new Color(0.957f, 0.941f, 0.902f);
    [SerializeField] Color clearedColor = new Color(0.937f, 0.733f, 0.333f);

    public JuicyButton Button => button;
    bool pulse;

    public void Setup(int level, bool unlocked, bool cleared, CardDef boss)
    {
        number.text = level.ToString();
        number.gameObject.SetActive(boss == null);
        star.SetActive(cleared);
        button.interactable = unlocked;
        button.SetColor(!unlocked ? lockedColor : cleared ? clearedColor : openColor);
        number.color = unlocked ? Gui.Ink : lockedNumber;   // après SetColor, qui change aussi le texte
        if (bossPhoto != null)
        {
            bossPhoto.gameObject.SetActive(boss != null);
            if (boss != null) bossPhoto.texture = Proc.Art(boss);
            bossPhoto.color = unlocked ? Color.white : new Color(0.4f, 0.4f, 0.45f);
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
