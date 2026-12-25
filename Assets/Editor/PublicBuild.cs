using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Fabrique l'APK publique : le jeu avec VERSION_PUBLIQUE (SkyMap.PublicBuild : pas de triche) et l'identifiant Android public.
// Le projet ne change pas : l'identifiant est remis après la fabrication.
public static class PublicBuild
{
    const string PublicId = "com.xylomes.supernovatcg";   // définitif dès la première publication sur Google Play

    // Toutes les versions : depuis Unity 6.7, le moteur envoie des diagnostics sans l'accord du joueur.
    // Ce réglage est rangé dans Library (pas dans git), donc on le remet ici.
    [InitializeOnLoadMethod]
    static void NoEngineDiagnostics() => UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled = false;

    [MenuItem("Supernova TCG/Fabriquer l'APK publique")]
    static void FromMenu() => Debug.Log(Build("APK/Publique/SupernovaTCG_v" + PlayerSettings.bundleVersion + "_" + DateTime.Now.ToString("yyyy-MM-dd") + "_publique.apk"));

    // Le fichier à envoyer à Google Play, signé avec la clé de l'utilisateur (Docs/Boutique/cle-de-signature.md)
    [MenuItem("Supernova TCG/Fabriquer le fichier Google Play (AAB)")]
    static void BundleFromMenu()
    {
        if (!PlayerSettings.Android.useCustomKeystore || PlayerSettings.Android.keystorePass == "" || PlayerSettings.Android.keyaliasPass == "")
        {
            EditorUtility.DisplayDialog("Clé de signature", "Choisis d'abord ta clé et tape ses 2 mots de passe :\nProject Settings > Player > Android > Publishing Settings.\n\nLe guide est dans Docs/Boutique/cle-de-signature.md", "OK");
            return;
        }
        string path = "Builds/GooglePlay/SupernovaTCG_v" + PlayerSettings.bundleVersion + ".aab", result = Build(path);
        Debug.Log(result);
        if (result.StartsWith("Succeeded")) EditorUtility.RevealInFinder(path);
        else EditorUtility.DisplayDialog("Fabrication ratée", result, "OK");
    }

    // Google refuse un numéro déjà envoyé : 1.21 -> 1021, donc chaque envoi demande une nouvelle version
    static int VersionCode()
    {
        var v = new Version(PlayerSettings.bundleVersion);
        return v.Major * 1000 + v.Minor;
    }

    // path : .apk, ou .aab pour Google Play. target : Android, ou StandaloneWindows64 (réglages de la fenêtre à faire avant : Docs/Architecture.md)
    public static string Build(string path, BuildTarget target = BuildTarget.Android)
    {
        string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        int code = PlayerSettings.Android.bundleVersionCode;
        bool bundle = path.EndsWith(".aab");
        try
        {
            EditorUserBuildSettings.buildAppBundle = bundle;
            PlayerSettings.Android.useCustomKeystore = bundle;   // les APK gardent la clé de test, sinon elles ne s'installent plus par-dessus les anciennes
            if (bundle) PlayerSettings.Android.bundleVersionCode = VersionCode();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PublicId);
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = path,
                target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = target == BuildTarget.Android ? BuildOptions.None : BuildOptions.CompressWithLz4HC,
                extraScriptingDefines = new[] { "VERSION_PUBLIQUE" },
            }).summary;
            return s.result + " erreurs=" + s.totalErrors + " duree=" + s.totalTime;
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
            AssetDatabase.SaveAssets();   // la fabrication a écrit l'identifiant public dans ProjectSettings
        }
    }
}
