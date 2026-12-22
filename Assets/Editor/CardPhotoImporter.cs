using UnityEditor;
using UnityEngine;

// Réglage automatique de toutes les photos de cartes (Resources/Cards/Photos) à l'import :
// 1024 px max (la carte fait ~880 px à l'écran en vue 3D), compressées, sans mipmaps.
// Indispensable pour 1000 cartes : en 2048 px l'appli pèserait plusieurs Go.
public class CardPhotoImporter : AssetPostprocessor
{
    const int MaxSize = 1024;

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Cards/Photos/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = MaxSize;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Compressed;
        // ASTC sur mobile : l'ETC2 par défaut laisse brutes (RGB24, 2-3 Mo) les photos dont la taille n'est pas un multiple de 4
        foreach (var platform in new[] { "Android", "iPhone" })
        {
            var s = ti.GetPlatformTextureSettings(platform);
            s.overridden = true;
            s.maxTextureSize = MaxSize;
            s.format = TextureImporterFormat.ASTC_6x6;
            ti.SetPlatformTextureSettings(s);
        }
    }
}
