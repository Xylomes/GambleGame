using UnityEditor;
using UnityEngine;

// Réglage automatique de toutes les photos de cartes (Resources/Cards/Photos) à l'import :
// 1024 px max (la carte fait ~880 px à l'écran en vue 3D), compressées, sans mipmaps.
// Indispensable pour 1000 cartes : en 2048 px l'appli pèserait plusieurs Go.
public class CardPhotoImporter : AssetPostprocessor
{
    const int MaxSize = 1024;
    // Images des boosters, dos des cartes, fonds de la fiche et logo : brutes, elles prenaient 75 Mo de mémoire en permanence
    static readonly string[] Art = { "Assets/Art/Pack3D/", "Assets/Art/CardBacks/", "Assets/Art/Logo/Logo.png", "Assets/Art/UI/Cockpit", "Assets/Art/UI/Fonds/", "Assets/Resources/UI/CardBack.png" };

    void OnPreprocessTexture()
    {
        var ti = (TextureImporter)assetImporter;
        if (System.Array.Exists(Art, assetPath.StartsWith))
        {
            ti.mipmapEnabled = false;   // avec des mipmaps, Unity laisse brute une image dont la taille n'est pas une puissance de 2
            Astc(ti, ti.maxTextureSize, TextureImporterFormat.ASTC_5x5);
        }
        if (!assetPath.Contains("/Resources/Cards/Photos/")) return;
        ti.maxTextureSize = MaxSize;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Compressed;
        // 8x8 : 45 % plus léger que 6x6, différence invisible à l'œil (comparé en zoom x2 le 23/12/2026)
        Astc(ti, MaxSize, TextureImporterFormat.ASTC_8x8);
    }

    // ASTC sur mobile : l'ETC2 par défaut laisse brutes (RGB24, 2-3 Mo) les images dont la taille n'est pas un multiple de 4
    static void Astc(TextureImporter ti, int max, TextureImporterFormat format)
    {
        foreach (var platform in new[] { "Android", "iPhone" })
        {
            var s = ti.GetPlatformTextureSettings(platform);
            s.overridden = true;
            s.maxTextureSize = max;
            s.format = format;
            ti.SetPlatformTextureSettings(s);
        }
    }
}
