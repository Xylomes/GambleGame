using System;
using UnityEngine;
using UnityEngine.UI;

// Fenêtre qui demande l'accord pour les statistiques (Stats) : au premier lancement, puis depuis la case des Réglages.
// Mise en page et textes : objet Canvas/World/SafeArea/Statistiques de la scène. Les deux boutons ont la même taille et la même couleur : refuser doit être aussi simple qu'accepter.
public class StatsPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }   // le tuto attend que la fenêtre soit fermée

    [SerializeField] GameObject view;
    [SerializeField] RectTransform window;
    [SerializeField] Text body;
    Action done;

    void Awake()
    {
        view.SetActive(false);
        IsOpen = false;
        if (!Stats.Asked) Open(null);
    }

    public void Open(Action onChoice)
    {
        done = onChoice;
        IsOpen = true;
        view.SetActive(true);
        window.sizeDelta = new Vector2(window.sizeDelta.x, body.preferredHeight + 330f);   // 330 : titre + boutons + marges
        window.localScale = Vector3.one * 0.85f;
        Tween.Scale(window, 1f, 0.3f, Ease.OutBack);
    }

    // Boutons « Non merci » et « D'accord » (réglés dans l'Inspector)
    public void Choose(bool yes)
    {
        Stats.Set(yes);
        IsOpen = false;
        view.SetActive(false);
        done?.Invoke();
    }
}
