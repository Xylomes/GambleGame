using UnityEngine;
using UnityEngine.UI;

// Une carte qu'on peut ajouter à son équipe (prefab Assets/Prefabs/TeamPickCell.prefab), dans l'écran de préparation.
// Sous la carte : rôle, PV et attaque. Grisée avec « ✓ » si elle est déjà dans l'équipe.
public class TeamPickCell : MonoBehaviour
{
    [SerializeField] RectTransform cardSlot;
    [SerializeField] Text caption;
    [SerializeField] GameObject inTeamMark;
    [SerializeField] CanvasGroup group;
    [SerializeField] JuicyButton button;

    public RectTransform rt => (RectTransform)transform;

    public void Setup(CardView cardPrefab, TeamCard t, bool inTeam, System.Action onClick)
    {
        var cv = CardView.Spawn(cardPrefab, cardSlot, t.card, t.prismatic, true, t.hyper);
        cv.rt.localScale = Vector3.one * (cardSlot.rect.width / CardView.W);
        var s = BattleStats.For(t.card, t.prismatic, t.hyper);
        caption.text = BattleStats.RoleName(s.role).ToUpper() + "\n" + Lang.F("{0} PV · {1} ATQ", s.hp, s.atk);
        inTeamMark.SetActive(inTeam);
        group.alpha = inTeam ? 0.45f : 1f;
        button.onClick = onClick;
    }
}
