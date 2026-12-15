using UnityEngine;
using UnityEngine.UI;

// Un combattant à l'écran de combat (prefab Assets/Prefabs/FighterView.prefab) : la carte, sa barre de PV, son rôle.
// Créé par BattleScreen pour chaque carte des deux équipes.
public class FighterView : MonoBehaviour
{
    [SerializeField] RectTransform cardSlot;
    [SerializeField] RectTransform hpFill;      // ancre droite = part des PV restants
    [SerializeField] Image hpFillImage;
    [SerializeField] Text hpText;
    [SerializeField] Text roleText;
    [SerializeField] GameObject koMark;
    [SerializeField] CanvasGroup group;
    [SerializeField] Color hpHigh = new Color(0.35f, 0.9f, 0.45f), hpLow = new Color(1f, 0.3f, 0.25f), hpEnemy = new Color(1f, 0.45f, 0.35f);

    public RectTransform rt => (RectTransform)transform;
    public CardView Card { get; private set; }
    public int MaxHp { get; private set; }
    public int Hp { get; private set; }
    public bool Enemy { get; private set; }
    public Vector2 Home { get; set; }
    float shownRatio = 1f;

    public void Setup(CardView cardPrefab, TeamCard t, Fighter f, bool enemy)
    {
        Enemy = enemy;
        Card = CardView.Spawn(cardPrefab, cardSlot, t.card, t.prismatic, true, t.hyper);
        Card.rt.localScale = Vector3.one * (cardSlot.rect.width / CardView.W);
        MaxHp = f.maxHp;
        Hp = f.maxHp;
        roleText.text = BattleStats.RoleNames[(int)f.role].ToUpper();
        koMark.SetActive(false);
        group.alpha = 1f;
        shownRatio = 1f;
        Refresh(true);
    }

    public void SetHp(int hp)
    {
        Hp = Mathf.Clamp(hp, 0, MaxHp);
        Refresh(false);
    }

    void Refresh(bool instant)
    {
        float to = MaxHp > 0 ? (float)Hp / MaxHp : 0f;
        hpText.text = Hp + " / " + MaxHp;
        if (instant) { shownRatio = to; Apply(); return; }
        float from = shownRatio;
        Tween.Run(hpFill, Tween.ChOther, 0.25f, Ease.OutCubic, k => { shownRatio = Mathf.Lerp(from, to, k); Apply(); });
    }

    void Apply()
    {
        hpFill.anchorMax = new Vector2(shownRatio, 1f);
        hpFillImage.color = Enemy ? Color.Lerp(hpLow, hpEnemy, shownRatio) : Color.Lerp(hpLow, hpHigh, shownRatio);
    }

    public void SetKO(bool ko)
    {
        koMark.SetActive(ko);
        group.alpha = ko ? 0.4f : 1f;
        if (ko) { koMark.transform.localScale = Vector3.one * 2f; Tween.Scale(koMark.transform, 1f, 0.3f, Ease.OutBack); }
    }
}
