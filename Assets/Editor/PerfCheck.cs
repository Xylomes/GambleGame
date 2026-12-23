using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Mesure le jeu écran par écran, en mode Play (menu Supernova TCG > Mesurer les performances). Résultat : Temp/perf.log.
// Sert à comparer avant / après sur le même PC : ce ne sont pas les temps du téléphone.
// ⚠ Joue un vrai combat : copier la sauvegarde avant (voir CLAUDE.md).
public static class PerfCheck
{
    static readonly string[] Markers = { "PlayerLoop", "BehaviourUpdate", "PostLateUpdate.PlayerUpdateCanvases", "Canvas.BuildBatch", "GC Allocated In Frame" };
    static readonly StringBuilder log = new StringBuilder();

    [MenuItem("Supernova TCG/Mesurer les performances (mode Play)")]
    static void Start()
    {
        if (!Application.isPlaying) { Debug.LogError("À lancer en mode Play"); return; }
        Application.runInBackground = true;
        GameManager.I.StartCoroutine(Run());
    }

    static IEnumerator Run()
    {
        log.Clear();
        log.AppendLine("écran : temps par image en ms, moyenne (pire)  |  jeu entier | scripts | interface refaite | dessin regroupé | mémoire neuve Ko");
        var game = GameManager.I;
        var home = (HomeScreen)Array.Find(game.screens, s => s is HomeScreen);
        yield return Measure("accueil", 120);
        home.NextAlbum();
        yield return Measure("changer d'album", 60);
        home.PreviousAlbum();
        yield return new WaitForSeconds(1.5f);

        game.Show<CollectionScreen>();
        yield return Measure("ouvrir la collection", 40);
        yield return Measure("collection au repos", 60);
        var scroll = Array.Find(game.Current.GetComponentsInChildren<ScrollRect>(), s => s.vertical && !s.horizontal);
        yield return Measure("défiler la collection", 120, k => scroll.verticalNormalizedPosition = 1f - k);

        game.Show<SkyMapScreen>();
        yield return Measure("carte du ciel", 60);
        TeamScreen.Prepare(0, 1);
        game.Show<TeamScreen>();
        yield return Measure("équipe", 60);
        ((TeamScreen)game.Current).BestTeam();
        yield return Measure("changer l'équipe", 30);
        BattleScreen.Prepare(0, 1, BattleBots.BestTeam(BattleBots.OwnedCards()), BattleBots.TeamFor(0, 1));
        game.Show<BattleScreen>();
        yield return Measure("combat", 400);
        game.Show<HomeScreen>();
        yield return null;
        log.AppendLine("textures en mémoire : " + (Texture.currentTextureMemory >> 20) + " Mo");
        System.IO.File.WriteAllText("Temp/perf.log", log.ToString());
        Debug.Log("[PerfCheck] fini : Temp/perf.log");
    }

    static IEnumerator Measure(string name, int frames, Action<float> each = null)
    {
        var rec = new List<ProfilerRecorder>();
        foreach (var m in Markers) rec.Add(new ProfilerRecorder(m, 1));
        foreach (var r in rec) r.Start();
        var sum = new double[Markers.Length];
        var max = new double[Markers.Length];
        for (int f = 0; f < frames; f++)
        {
            each?.Invoke(f / (float)(frames - 1));
            yield return null;
            for (int i = 0; i < rec.Count; i++)
            {
                double v = rec[i].LastValue / (Markers[i].StartsWith("GC") ? 1024.0 : 1e6);
                sum[i] += v;
                max[i] = Math.Max(max[i], v);
            }
        }
        foreach (var r in rec) r.Dispose();
        log.Append(name.PadRight(24));
        for (int i = 0; i < Markers.Length; i++) log.Append(" | " + (sum[i] / frames).ToString("0.00") + " (" + max[i].ToString("0.0") + ")");
        log.AppendLine();
    }
}
