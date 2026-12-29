using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Photographie chaque booster 3D bien droit, pour les voisins du carrousel de l'accueil (PackCarousel).
// À relancer quand l'image d'un booster change.
public static class PackImages
{
    const string Folder = "Assets/Art/Pack3D/Sets/", Strips = "Assets/Resources/Packs/";

    [MenuItem("Supernova TCG/Refaire les images des boosters")]
    static void Build()
    {
        if (Application.isPlaying) { Debug.LogError("À lancer hors du mode Play"); return; }
        var studio = Pack3DStudio.I;
        var so = new SerializedObject(studio);
        var cams = new[] { (Camera)so.FindProperty("bodyCamera").objectReferenceValue, (Camera)so.FindProperty("topCamera").objectReferenceValue };
        var pivot = (Transform)so.FindProperty("pivot").objectReferenceValue;
        var size = so.FindProperty("resolution").vector2IntValue;
        var looks = so.FindProperty("looks");
        var pose = pivot.localRotation;
        pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
        string language = Lang.Code;
        foreach (var code in Lang.Codes)
        for (int i = -1; i < looks.arraySize; i++)
        {
            var look = i < 0 ? null : looks.GetArrayElementAtIndex(i);
            if (look != null && !CardDatabase.Sets.Contains(look.FindPropertyRelative("set").stringValue)) continue;   // rare et événement : pas dans le carrousel
            Lang.Use(code);
            studio.SetAlbum(look == null ? "" : look.FindPropertyRelative("set").stringValue);
            string name = look == null ? "Pack_tous" : look.FindPropertyRelative("front").objectReferenceValue.name;
            Color[] under = Shoot(cams[0], size), over = Shoot(cams[1], size);
            for (int p = 0; p < under.Length; p++)
            {
                float a = over[p].a, rest = under[p].a * (1f - a), sum = a + rest;
                var c = sum > 0f ? (over[p] * a + under[p] * rest) / sum : Color.clear;
                c.a = sum;
                under[p] = c;
            }
            // en français : l'image entière ; autres langues : seulement la bande avec les noms
            var r = code == "fr" ? new Rect(0, 0, 1, 1) : PackText.OnImage;
            int x = Mathf.RoundToInt(r.x * size.x), y = Mathf.RoundToInt(r.y * size.y), w = Mathf.RoundToInt(r.width * size.x), h = Mathf.RoundToInt(r.height * size.y);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int row = 0; row < h; row++) tex.SetPixels(0, row, w, 1, new System.ArraySegment<Color>(under, (y + row) * size.x + x, w).ToArray());
            File.WriteAllBytes(code == "fr" ? Folder + name + "_Image.png" : Strips + code + "/" + name + "_Image.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        Lang.Use("fr");
        studio.SetAlbum("");
        Lang.Use(language);
        pivot.localRotation = pose;
        AssetDatabase.Refresh();
        foreach (var file in Directory.GetFiles(Folder, "*_Image.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        foreach (var file in Directory.GetFiles(Strips, "*.png", SearchOption.AllDirectories))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(file);
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_8x8 });
            imp.SaveAndReimport();
        }
    }

    static Color[] Shoot(Camera cam, Vector2Int size)
    {
        var rt = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };
        var flat = new RenderTexture(size.x, size.y, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = old;
        Graphics.Blit(rt, flat);
        RenderTexture.active = flat;
        var tex = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        RenderTexture.active = null;
        var pixels = tex.GetPixels();
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(flat);
        return pixels;
    }
}
