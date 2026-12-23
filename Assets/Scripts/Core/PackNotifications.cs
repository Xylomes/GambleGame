using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

// Notification « Tes 10 boosters sont prêts » quand la réserve est pleine et que le jeu est fermé.
// Quand le jeu passe en arrière-plan : on programme la notification à l'heure où la réserve sera pleine.
// Quand on revient dans le jeu : on l'annule (elle sera reprogrammée à la prochaine sortie).
// Se coupe dans les Réglages (case NOTIFICATIONS, enregistrée à part comme les volumes).
// Paquet Unity « Mobile Notifications » (com.unity.mobile.notifications). Sur PC / dans l'éditeur : ne fait rien.
public static class PackNotifications
{
    const string ChannelId = "packs";
    const int NotificationId = 1;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt("notifications", 1) == 1;
        set
        {
            PlayerPrefs.SetInt("notifications", value ? 1 : 0);
            PlayerPrefs.Save();
            if (value) AskPermission(true);   // la case vient d'être cochée : on redemande même après un refus
        }
    }

    // Appelé au lancement (GameManager.Start)
    public static void Init()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
        {
            Id = ChannelId,
            Name = "Boosters",
            Importance = Importance.Default,
            Description = Lang.T("Prévient quand ta réserve de boosters est pleine"),
        });
        Cancel();
        if (Enabled) AskPermission(false);
#endif
    }

    // Android 13 et plus : il faut demander la permission d'afficher des notifications
    static void AskPermission(bool evenIfDenied)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var status = AndroidNotificationCenter.UserPermissionToPost;
        if (status == PermissionStatus.NotRequested || (evenIfDenied && status != PermissionStatus.Allowed))
            new PermissionRequest();   // affiche la demande d'Android (Android ne la montre plus après 2 refus)
#endif
    }

    // Appelé par GameManager.OnApplicationPause : true = le jeu passe en arrière-plan
    public static void OnPause(bool paused)
    {
        if (paused) Schedule(); else Cancel();
    }

    static void Schedule()
    {
        Cancel();
        if (!Enabled) return;
        Save.UpdatePackTimer();
        int missing = Save.MaxPacks - Save.Data.packs;
        if (missing <= 0) return;   // déjà pleine : on a déjà vu les boosters en jouant
        TimeSpan wait = Save.TimeToNextPack + TimeSpan.FromTicks(Save.PackInterval.Ticks * (missing - 1));
#if UNITY_ANDROID && !UNITY_EDITOR
        var n = new AndroidNotification
        {
            Title = Lang.T("Tes 10 boosters sont prêts !"),
            Text = Lang.T("Ta réserve est pleine : viens les ouvrir avant d'en perdre."),
            FireTime = DateTime.Now + wait,
        };
        AndroidNotificationCenter.SendNotificationWithExplicitID(n, ChannelId, NotificationId);
#else
        Debug.Log("[Notifications] Réserve pleine dans " + wait + " (notification seulement sur Android)");
#endif
    }

    static void Cancel()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelNotification(NotificationId);   // programmée ou déjà affichée
#endif
    }
}
