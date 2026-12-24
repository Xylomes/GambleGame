using System;
using System.Collections.Generic;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

// Statistiques de jeu (Unity Analytics) : seulement si le joueur a dit oui (StatsPanel, ou la case des Réglages).
// Sans accord, les services de Unity ne démarrent même pas : rien n'est collecté ni envoyé.
// Un nouvel événement, ou un nouveau paramètre, doit aussi être créé sur le site de Unity (liste : Docs/Statistiques.md), sinon il est jeté.
// Ne jamais y mettre un texte tapé par le joueur ni son code de sauvegarde.
public static class Stats
{
    // Suivi de l'effacement par le module de Unity (AnalyticsForgetter) : 1 = demandé, pas encore reçu (pas d'internet) ; il le reprend au démarrage.
    // À vérifier si on change la version du module.
    const string EraseKey = "unity.services.analytics.data_deletion_status";

    static readonly List<CustomEvent> waiting = new List<CustomEvent>();   // événements du démarrage, avant que les services soient prêts

    // Le choix est gardé par Unity sur le téléphone
    static ConsentStatus Choice => EndUserConsent.GetConsentState().AnalyticsIntent;
    public static bool Asked => Choice != ConsentStatus.Unspecified;
    public static bool On => Choice == ConsentStatus.Granted;

    // Le moteur envoie de lui-même des statistiques de matériel à chaque lancement, sans demander : à couper avant son démarrage
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void StopEngineStats()
    {
        UnityEngine.Analytics.Analytics.initializeOnStartup = false;
        UnityEngine.Analytics.Analytics.deviceStatsEnabled = false;
        UnityEngine.Analytics.Analytics.enabled = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init() { if (On || PlayerPrefs.GetInt(EraseKey, 0) == 1) Connect(); }

    // Non après un oui : les statistiques déjà envoyées sont effacées chez Unity
    public static void Set(bool on)
    {
        bool erase = !on && On;
        var state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = on ? ConsentStatus.Granted : ConsentStatus.Denied;
        EndUserConsent.SetConsentState(state);
        waiting.Clear();
        if (on) Connect();
        else if (erase && UnityServices.State == ServicesInitializationState.Initialized) AnalyticsService.Instance.RequestDataDeletion();
        else if (erase) { PlayerPrefs.SetInt(EraseKey, 1); PlayerPrefs.Save(); }
    }

    static async void Connect()
    {
        if (UnityServices.State != ServicesInitializationState.Uninitialized) return;
        try
        {
            await UnityServices.InitializeAsync();
            foreach (var e in waiting) AnalyticsService.Instance.RecordEvent(e);
        }
        catch (Exception e) { Debug.LogWarning("[Stats] " + e.Message); }   // le jeu continue sans statistiques
        waiting.Clear();
    }

    public static void Log(string name, params (string key, object value)[] values)
    {
        if (!On) return;
        var e = new CustomEvent(name);
        foreach (var v in values) e.Add(v.key, v.value);
        if (UnityServices.State == ServicesInitializationState.Initialized) AnalyticsService.Instance.RecordEvent(e);
        else if (UnityServices.State == ServicesInitializationState.Initializing) waiting.Add(e);
    }
}
