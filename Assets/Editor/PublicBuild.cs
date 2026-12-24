using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fabrique l'APK publique : le jeu avec VERSION_PUBLIQUE (SkyMap.PublicBuild) et sans aucune photo d'astronaute dans le fichier.
// Le projet ne change pas : les photos sont mises de côté pendant la fabrication puis remises ; une APK normale garde tout.
public class PublicBuild : IProcessSceneWithReport
{
    const string Photos = "Assets/Resources/Cards/Photos", Aside = "Assets/AstronautesDeCote";
    static bool building;

    [MenuItem("Supernova TCG/Fabriquer l'APK publique")]
    static void FromMenu() => Debug.Log(Build("APK/Publique/SupernovaTCG_v" + PlayerSettings.bundleVersion + "_" + DateTime.Now.ToString("yyyy-MM-dd") + "_publique.apk"));

    public static string Build(string path)
    {
        PutBack();   // fabrication précédente interrompue
        try
        {
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(Aside));
            Move(Photos, Aside);
            building = true;
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = path,
                target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                extraScriptingDefines = new[] { "VERSION_PUBLIQUE" },
            }).summary;
            return s.result + " erreurs=" + s.totalErrors + " duree=" + s.totalTime;
        }
        finally
        {
            building = false;
            PutBack();
        }
    }

    static void PutBack()
    {
        if (!AssetDatabase.IsValidFolder(Aside)) return;
        Move(Aside, Photos);
        if (Directory.GetFiles(Aside).Length == 0) AssetDatabase.DeleteAsset(Aside);
        else Debug.LogError("[PublicBuild] Photos d'astronautes à remettre à la main : " + Aside + " -> " + Photos);
    }

    static void Move(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from, "astronaut_*"))
        {
            if (file.EndsWith(".meta")) continue;
            string error = AssetDatabase.MoveAsset(from + "/" + Path.GetFileName(file), to + "/" + Path.GetFileName(file));
            if (error != "") throw new BuildFailedException(error);
        }
    }

    // Le sachet de l'album montre un astronaute : retiré de la scène mise dans l'APK (le fichier de la scène ne change pas)
    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!building) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Pack3DStudio>(true)) RemoveAlbum(c, "looks");
            foreach (var c in root.GetComponentsInChildren<PackCarousel>(true)) RemoveAlbum(c, "images");
        }
    }

    static void RemoveAlbum(Component c, string list)
    {
        var so = new SerializedObject(c);
        var a = so.FindProperty(list);
        for (int i = a.arraySize - 1; i >= 0; i--)
            if (a.GetArrayElementAtIndex(i).FindPropertyRelative("set").stringValue == CardDatabase.Astronauts) a.DeleteArrayElementAtIndex(i);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
