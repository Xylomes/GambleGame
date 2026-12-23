using UnityEditor;
using UnityEngine;

// Vérifie les règles des missions et des cadeaux d'album (sans toucher à la sauvegarde).
public static class RewardsCheck
{
    [MenuItem("Supernova TCG/Vérifier missions et cadeaux")]
    public static void Run()
    {
        int errors = 0;
        void Is(bool ok, string what) { if (!ok) { errors++; Debug.LogError("[RewardsCheck] " + what); } }

        Is(AlbumRewards.Reached(0, 78) == 0, "album vide");
        Is(AlbumRewards.Reached(19, 78) == 0 && AlbumRewards.Reached(20, 78) == 1, "palier 25 % de 78 cartes = 20 cartes");
        Is(AlbumRewards.Reached(77, 78) == 3 && AlbumRewards.Reached(78, 78) == 4, "palier 100 % seulement avec toutes les cartes");

        Is(Daily.NextStreak(100, 101, 3) == 4, "la série continue le lendemain");
        Is(Daily.NextStreak(100, 101, 7) == 1, "la série recommence après 7 jours");
        Is(Daily.NextStreak(100, 102, 3) == 1, "un jour manqué remet la série à 1");
        Is(Daily.NextStreak(0, 100, 0) == 1, "premier lancement");
        Is(!Daily.IsNewDay(100, 100) && Daily.IsNewDay(100, 101) && !Daily.IsNewDay(100, 99) && Daily.IsNewDay(100, 90), "changement de jour");

        if (errors == 0) Debug.Log("[RewardsCheck] tout est bon");
    }
}
