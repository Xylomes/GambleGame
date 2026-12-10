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
        foreach (var platform in new[] { "Android", "iPhone", "Standalone" })
        {
            var s = ti.GetPlatformTextureSettings(platform);
            if (s.overridden) { s.maxTextureSize = MaxSize; ti.SetPlatformTextureSettings(s); }
        }
    }
}
