using System.Collections.Generic;
using UnityEngine;

// Traduit le nom écrit sur un booster : le sachet reste l'image française, une petite bande (Resources/Packs/<langue>) est collée dessus.
// Bandes fabriquées par « python Tools/Pack3D/make_pack_proposals.py langues », puis le menu « Supernova TCG > Refaire les images des boosters ».
public static class PackText
{
    // Place de la bande sur l'image (0..1, à partir du bas)
    public static readonly Rect OnFront = new Rect(64f / 1024f, 155f / 1463f, 896f / 1024f, 184f / 1463f);
    public static readonly Rect OnImage = new Rect(72f / 560f, 124f / 780f, 416f / 560f, 84f / 780f);

    class Copy { public RenderTexture image; public Texture french, strip; public Rect place; public float glow; }
    static readonly Dictionary<string, Copy> copies = new Dictionary<string, Copy>();
    static Material paste;

    // slot : une seule image gardée en mémoire par nom, redessinée à chaque appel
    // glow > 0 : image de la lueur (le nom brille de cette force, « 5 cartes » ne brille pas)
    public static Texture Write(string slot, Texture french, Rect place, string strip, float glow = 0f)
    {
        var words = Lang.Code == "fr" ? null : Resources.Load<Texture2D>("Packs/" + Lang.Code + "/" + strip);
        if (words == null) return french;
        if (!copies.TryGetValue(slot, out var c)) copies[slot] = c = new Copy();
        if (c.image == null) c.image = new RenderTexture(french.width, french.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = slot, useMipMap = french.mipmapCount > 1, wrapMode = TextureWrapMode.Clamp, filterMode = french.filterMode, anisoLevel = french.anisoLevel, mipMapBias = french.mipMapBias };
        c.french = french; c.strip = words; c.place = place; c.glow = glow;
        Draw(c);
        return c.image;
    }

    static void Draw(Copy c)
    {
        if (paste == null)
        {
            paste = new Material(Resources.Load<Shader>("Packs/PackText"));
            Application.focusChanged += on => { if (on) foreach (var x in copies.Values) if (x.image != null) Draw(x); };   // Android peut vider ces images quand le jeu est mis de côté
        }
        paste.SetTexture("_Strip", c.strip);
        paste.SetVector("_Place", new Vector4(c.place.x, c.place.y, c.place.width, c.place.height));
        paste.SetFloat("_Glow", c.glow);
        Graphics.Blit(c.french, c.image, paste);
    }
}
