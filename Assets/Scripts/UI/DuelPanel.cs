using UnityEngine;
using UnityEngine.UI;

// Un côté du duel : la carte qui attaque ou qui est attaquée, en grand, avec son nom, sa rareté, ses PV et son pouvoir.
// Mise en page : objets BattleScreen/Duel/Adversaire et TaCarte de la scène. BattleScreen choisit la carte montrée.
public class DuelPanel : MonoBehaviour
{
    [SerializeField] CardView cardPrefab;
    [SerializeField] RectTransform holder;      // la carte est créée ici (place et inclinaison réglées dans la scène)
    [SerializeField] Image hitFlash;            // éclair blanc sur la carte touchée
    [SerializeField] CardShatter shatter;       // morceaux du K.O.
    [SerializeField] Text nameText, infoText, hpText, powerText;
    [SerializeField] RectTransform hpFill;      // ancre droite = part des PV restants
    [SerializeField] float enterFrom = 500f;    // la carte entre par ce côté (négatif = gauche)

    public FighterView Shown { get; private set; }
    public Vector3 Center => shatter.transform.position;   // place fixe de la carte (« holder » bouge quand elle entre)

    CardView card;
    Vector2 home;
    bool homeSaved;

    public void Show(FighterView f, float speed)
    {
        if (!homeSaved) { home = holder.anchoredPosition; homeSaved = true; }
        bool changed = f != Shown;
        Shown = f;
        Refresh();
        if (!changed) { card.gameObject.SetActive(true); return; }   // la même, peut-être revenue après un K.O.
        var c = f.Card;
        if (card == null) { card = CardView.Spawn(cardPrefab, holder, c.card, c.prismatic, true, c.hyper); card.transform.SetAsFirstSibling(); }
        else card.Setup(c.card, c.prismatic, true, c.hyper);
        card.useInputTilt = false;
        card.gameObject.SetActive(true);
        nameText.text = c.card.name;
        powerText.text = "";
        infoText.text = (c.hyper ? "Hyper Supernova" : RarityInfo.Name(c.card.rarity)) + (c.prismatic ? " " + Lang.T("prismatique") : "") + "  ·  " + f.Role;
        infoText.color = c.Color;
        hitFlash.canvasRenderer.SetAlpha(0f);
        holder.anchoredPosition = home + new Vector2(enterFrom, 0f);
        Tween.Move(holder, home, 0.22f / speed, Ease.OutCubic);
    }

    // Le nom du pouvoir s'affiche et la carte se soulève
    public void Attack(AttackFX.Power p, float time)
    {
        powerText.text = p.name;
        powerText.color = Color.Lerp(p.color, Color.white, 0.25f);
        powerText.canvasRenderer.SetAlpha(1f);
        Tween.Run(powerText, Tween.ChOther, time * 3f, Ease.InQuad, k => powerText.canvasRenderer.SetAlpha(1f - k));
        Tween.Punch(powerText.rectTransform, 0.15f, time);
        Push(new Vector2(0f, 34f), time);
    }

    public void Hit(Vector2 push, float time)
    {
        Push(push, time);
        hitFlash.canvasRenderer.SetAlpha(0.4f);
        Tween.Run(hitFlash, Tween.ChOther, time, Ease.OutQuad, k => hitFlash.canvasRenderer.SetAlpha(0.4f * (1f - k)));
    }

    // La carte part dans une direction et revient
    public void Push(Vector2 by, float time)
        => Tween.Run(holder, Tween.ChMove, time, Ease.Linear, k => holder.anchoredPosition = home + by * (Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f)));

    public void Shatter(float speed)
    {
        card.gameObject.SetActive(false);
        shatter.Play(Proc.Art(Shown.Card.card), Shown.Card.Color, speed);
    }

    public void Refresh()
    {
        if (Shown == null) return;
        hpFill.anchorMax = new Vector2(Shown.MaxHp > 0 ? (float)Shown.Hp / Shown.MaxHp : 0f, 1f);
        hpText.text = Lang.F("{0} / {1} PV", Shown.Hp, Shown.MaxHp);
    }

    // Fin du combat : la carte montrée est là, ou pas si elle est K.O.
    public void Settle() { if (Shown != null) card.gameObject.SetActive(Shown.Hp > 0); }

    public void Clear() { Shown = null; powerText.text = ""; shatter.gameObject.SetActive(false); }
}
