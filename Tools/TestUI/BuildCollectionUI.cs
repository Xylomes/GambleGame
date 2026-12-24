using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Collection : étagères par rareté + vitrine (23/12/2026). À lancer une seule fois, après BuildScreensUI.
public static class BuildCollectionUI
{
    const string Art = "Assets/Art/UI/", P = "Assets/Prefabs/";
    static readonly Color Black = Hex("07080C"), Panel = Hex("12131A"), Row = Hex("1E2029"), Line = Hex("33353F"), Red = Hex("FF7B62"), Green = Hex("7BD9A2");
    static Font regular, bold; static Sprite rounded, circle, star;
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }
    static Sprite Sp(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(p);
    static Sprite Icon(string n) => Sp(Art + "Icone_" + n + ".png");

    // ---------- Outils ----------
    static void Set(Object o, string prop, Object v) { var so = new SerializedObject(o); var p = so.FindProperty(prop); if (p == null) throw new Exception(o + "." + prop); p.objectReferenceValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Col(Graphic g, Color c) { var so = new SerializedObject(g); so.FindProperty("m_Color").colorValue = c; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Font(Text t, Font f, int size = 0, FontStyle st = FontStyle.Normal) { var so = new SerializedObject(t); so.FindProperty("m_FontData.m_Font").objectReferenceValue = f; so.FindProperty("m_FontData.m_FontStyle").intValue = (int)st; if (size > 0) so.FindProperty("m_FontData.m_FontSize").intValue = size; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Str(Text t, string s) { var so = new SerializedObject(t); so.FindProperty("m_Text").stringValue = s; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Align(Text t, TextAnchor a) { var so = new SerializedObject(t); so.FindProperty("m_FontData.m_Alignment").intValue = (int)a; so.ApplyModifiedPropertiesWithoutUndo(); }
    static RectTransform Node(string n, Transform p) { var r = (RectTransform)new GameObject(n, typeof(RectTransform)).transform; r.gameObject.layer = p.gameObject.layer; r.SetParent(p, false); return Fill(r); }
    static RectTransform Fill(RectTransform r, float l = 0, float t = 0, float rr = 0, float b = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); return r; }
    // ax, ay = ancre et pivot (0 à 1) ; x, y = position
    static RectTransform At(Component c, float ax, float ay, float x, float y, float w, float h) { var r = (RectTransform)c.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
    // comme At, mais garde le pivot au centre (boutons qui grossissent)
    static RectTransform Mid(Component c, float ax, float ay, float x, float y, float w, float h) { var r = (RectTransform)c.transform; r.anchorMin = r.anchorMax = new Vector2(ax, ay); r.pivot = Vector2.one * .5f; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
    static Image Img(string n, Transform p, Sprite s, Color c, float radius = 0) { var i = Node(n, p).gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; if (radius > 0) { i.sprite = rounded; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 42f / radius; } return i; }
    static RawImage Raw(string n, Transform p) { var r = Node(n, p).gameObject.AddComponent<RawImage>(); r.raycastTarget = false; return r; }
    static Text Txt(string n, Transform p, string s, int size, Font f, Color c, TextAnchor a = TextAnchor.MiddleCenter) { var t = Node(n, p).gameObject.AddComponent<Text>(); t.text = s; t.font = f; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false; t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
    static Image Fade(string n, Transform p, Color c, float h, bool top) { var i = Img(n, p, Sp(Art + "Fondu.png"), c); var r = i.rectTransform; r.anchorMin = new Vector2(0, top ? 1 : 0); r.anchorMax = new Vector2(1, top ? 1 : 0); r.pivot = Vector2.one * .5f; r.sizeDelta = new Vector2(0, h); r.anchoredPosition = new Vector2(0, top ? -h / 2 : h / 2); if (top) r.localScale = new Vector3(1, -1, 1); return i; }
    static AspectRatioFitter Fit(Component c) { var a = c.gameObject.AddComponent<AspectRatioFitter>(); a.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; a.aspectRatio = 1; return a; }
    static JuicyButton Bare(string n, Transform p, float raycastAlpha = 0) { var i = Img(n, p, null, new Color(1, 1, 1, raycastAlpha)); i.raycastTarget = true; return i.gameObject.AddComponent<JuicyButton>(); }
    static void Tint(JuicyButton b, Color c, Color? label = null) { if (b.bg != null) Col(b.bg, c); if (b.label != null) Col(b.label, label ?? (c.grayscale > .5f && c.a > .5f ? Gui.Ink : Gui.Ivory)); }
    static void Clear(Component c, string child) { var t = c.transform.Find(child); if (t == null) throw new Exception("introuvable : " + c.name + "/" + child); Object.DestroyImmediate(t.gameObject); }
    static T Get<T>(Component c, string path) where T : Component { var t = c.transform.Find(path); if (t == null) throw new Exception("introuvable : " + c.name + "/" + path); var r = t.GetComponent<T>(); if (r == null) throw new Exception(typeof(T).Name + " absent : " + path); return r; }

    static void Prefab(string name, Action<GameObject> edit) { var g = PrefabUtility.LoadPrefabContents(P + name + ".prefab"); try { edit(g); PrefabUtility.SaveAsPrefabAsset(g, P + name + ".prefab"); } finally { PrefabUtility.UnloadPrefabContents(g); } }

    // Police, ombres et couleurs violettes → nouveau style
    static readonly Dictionary<string, string> Map = new Dictionary<string, string> {
        {"734CF2","2A2D39"},{"52526B","181A22"},{"FFB22E","EFBB55"},{"8C73FF","EFBB55"},{"B280FF","EFBB55"},{"14122E","12131A"},{"140F2E","12131A"},{"292452","1E2029"},{"0F0F1F","181A22"},{"080814","101218"},{"0D081F","0B0C11"},{"FFD14C","EFBB55"},{"FFD966","EFBB55"},{"402980","07080C"},{"12142E","15171F"} };
    static void Restyle(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            if (t.GetComponentInParent<CardView>(true) != null) continue;
            if (t.font != regular && t.font != bold) Font(t, t.fontStyle == FontStyle.Bold ? bold : regular, 0, t.fontStyle == FontStyle.Italic ? FontStyle.Italic : FontStyle.Normal);
            foreach (var s in t.GetComponents<Shadow>()) if (s.GetType() == typeof(Shadow) && s.enabled) { var so = new SerializedObject(s); so.FindProperty("m_Enabled").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
            var c = t.color;
            if (c == Color.white) Col(t, Gui.Ivory);
            else if (c.r > .6f && c.b > c.r + .05f && c.g < c.b) Col(t, A(Gui.Mute, c.a));   // lavande
            else if (c.r > .95f && c.g > .65f && c.g < .9f && c.b < .5f) Col(t, A(Gui.Gold, c.a));
        }
        foreach (var i in root.GetComponentsInChildren<Image>(true))
        {
            if (i.GetComponentInParent<CardView>(true) != null) continue;
            if (Map.TryGetValue(ColorUtility.ToHtmlStringRGB(i.color), out var h)) Col(i, A(Hex(h), i.color.a));
        }
    }

    static void Lab(JuicyButton b, string s, int size = 0) { Str(b.label, s); if (size > 0) Font(b.label, bold, size); }
    static void Round(JuicyButton b, float radius) { var so = new SerializedObject(b.bg); so.FindProperty("m_PixelsPerUnitMultiplier").floatValue = 42f / radius; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void List(Object o, string prop, params Object[] v) { var so = new SerializedObject(o); var p = so.FindProperty(prop); p.arraySize = v.Length; for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Num(Object o, string prop, float v) { var so = new SerializedObject(o); so.FindProperty(prop).floatValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }

    [MenuItem("Supernova TCG/Nouvelle collection")]
    public static void Build()
    {
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png"); star = Icon("star");
        var scene = EditorSceneManager.GetActiveScene(); if (scene.name != "Main") throw new Exception("ouvrir Main");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas");
        var s = canvas.GetComponentInChildren<CollectionScreen>(true);
        if (s.transform.Find("Étagères") != null) throw new Exception("déjà fait");
        Shelves(s); Vitrine(s.GetComponentInChildren<CardDetailPopup>(true));
        foreach (var c in canvas.GetComponentsInChildren<Component>(true)) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    static void Shelves(CollectionScreen s)
    {
        // Une seule ligne : recherche, type, tri, mes cartes
        Mid(s.transform.Find("SearchField"), .5f, 1, -362, -405, 316, 76); Str(Get<Text>(s, "SearchField/Placeholder"), "Chercher…");
        Mid(s.transform.Find("Btn_Type"), .5f, 1, -58, -405, 272, 76); Mid(s.transform.Find("Btn_Tri"), .5f, 1, 188, -405, 200, 76);
        var own = Get<JuicyButton>(s, "Btn_MES CARTES"); Mid(own, .5f, 1, 408, -405, 220, 76); Lab(own, "Mes cartes", 32);
        // Pages (une rareté choisie)
        string[] pg = { "Btn_Page <<", "Btn_Page <", "Page", "Btn_Page >", "Btn_Page >>" }; float[] px = { -340, -230, 0, 230, 340 };
        for (int i = 0; i < 5; i++) ((RectTransform)s.transform.Find(pg[i])).anchoredPosition = new Vector2(px[i], 297);
        List(s, "pageObjects", pg.Select(n => (Object)s.transform.Find(n).gameObject).ToArray());

        var root = Node("Étagères", s.transform); Fill(root, -80, 458, -80, 234); root.SetSiblingIndex(s.transform.Find("Grid").GetSiblingIndex() + 1);
        var hit = root.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); root.gameObject.AddComponent<RectMask2D>();
        var content = Node("Contenu", root); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, 2600); content.anchoredPosition = Vector2.zero;
        var v = root.gameObject.AddComponent<ScrollRect>(); v.horizontal = false; v.viewport = root; v.content = content; v.scrollSensitivity = 60; v.decelerationRate = .13f;
        UnityEventTools.AddVoidPersistentListener(v.onValueChanged, s.UpdateShelves);
        float[] widths = { 196, 222, 254, 296, 350 }; var made = new List<Object>(); float y = 0;
        for (int r = 4; r >= 0; r--)
        {
            float cardH = widths[r] * 1.4f, h = 84 + cardH + 44; var rc = RarityInfo.GetColor((Rarity)r);
            var sh = Node("Étagère_" + RarityInfo.Name((Rarity)r), content); sh.anchorMin = new Vector2(0, 1); sh.anchorMax = Vector2.one; sh.pivot = new Vector2(.5f, 1); sh.sizeDelta = new Vector2(0, h); sh.anchoredPosition = new Vector2(0, -y); y += h;
            var shelf = sh.gameObject.AddComponent<CardShelf>();
            // Titre : étoiles, nom, nombre, « Tout voir »
            for (int k = 0; k <= r; k++) { var st = Img("Étoile", sh, star, rc); At(st, 0, 1, 130 + k * 40, -24, 36, 36); }
            var name = Txt("Nom", sh, RarityInfo.Name((Rarity)r), 46, bold, rc, TextAnchor.MiddleLeft); At(name, 0, 1, 130 + (r + 1) * 40 + 14, -12, 400, 60);
            var all = Bare("Btn_Tout voir", sh); Mid(all, 1, 1, -270, -42, 330, 80); UnityEventTools.AddIntPersistentListener(all.onPressed, s.SetFilter, r);
            var cnt = Txt("Nombre", all.transform, "0 / 0", 34, regular, Gui.Mute, TextAnchor.MiddleRight); Fill(cnt.rectTransform, 0, 0, 56, 0);
            var ar = Img("Flèche", all.transform, Icon("back"), Gui.Mute); Mid(ar, 1, .5f, -26, 0, 34, 34); ar.transform.localScale = new Vector3(-1, 1, 1);
            // Cartes
            var view = Node("Cartes", sh); Fill(view, 0, 84, 0, 0); var vi = view.gameObject.AddComponent<Image>(); vi.color = new Color(0, 0, 0, 0); view.gameObject.AddComponent<RectMask2D>();
            var row = Node("Contenu", view); row.anchorMin = row.anchorMax = row.pivot = new Vector2(0, .5f); row.sizeDelta = new Vector2(1000, 370); row.anchoredPosition = Vector2.zero;
            var sc = view.gameObject.AddComponent<ShelfScroll>(); sc.vertical = false; sc.viewport = view; sc.content = row; sc.decelerationRate = .13f;
            var so = new SerializedObject(shelf); so.FindProperty("rarity").intValue = r; so.FindProperty("cardWidth").floatValue = widths[r]; so.FindProperty("countText").objectReferenceValue = cnt; so.FindProperty("scroll").objectReferenceValue = sc; so.ApplyModifiedPropertiesWithoutUndo();
            made.Add(shelf);
        }
        List(s, "shelves", made.ToArray()); Set(s, "shelvesScroll", v);
    }

    static void Vitrine(CardDetailPopup d)
    {
        Col(Get<Image>(d, "Dim"), Black);
        var halo = Img("Halo", d.transform, Sp("Assets/Resources/UI/Glow.png"), Gui.Gold); Mid(halo, .5f, .5f, 0, 400, 1900, 1900); halo.transform.SetSiblingIndex(1); Set(d, "halo", halo);
        ((RectTransform)d.transform.Find("Pop")).anchoredPosition = new Vector2(0, 390);
        // Rareté en grand
        var stars = new List<Object>(); for (int i = 0; i < 5; i++) { var st = Img("Étoile" + (i + 1), d.transform, star, Gui.Gold); Mid(st, .5f, .5f, (i - 2) * 62, -92, 52, 52); stars.Add(st); }
        List(d, "stars", stars.ToArray());
        var rt = Txt("Rareté", d.transform, "Supernova", 72, bold, Gui.Gold); Mid(rt, .5f, .5f, 0, -162, 1000, 90); Set(d, "rarityText", rt);
        var fl = Txt("Phrase", d.transform, "", 36, regular, Gui.Ivory); fl.horizontalOverflow = HorizontalWrapMode.Wrap; Mid(fl, .5f, .5f, 0, -262, 900, 100); Set(d, "flavorText", fl);
        var info = Get<Text>(d, "Info"); Font(info, regular, 32); Col(info, Gui.Mute); Mid(info, .5f, .5f, 0, -372, 1000, 100);
        // Boutons
        foreach (var n in new[] { "Btn_CRÉER", "Btn_VITRINE" }) { var b = Get<JuicyButton>(d, n); Mid(b, .5f, 0, 0, 352, 640, 110); Round(b, 55); Font(b.label, bold, 40); }
        var close = Get<JuicyButton>(d, "Btn_FERMER"); Mid(close, 0, 1, 95, -85, 110, 110); Round(close, 55); Tint(close, A(Row, .9f)); Str(close.label, "");
        var ic = Img("Icône", close.transform, Icon("back"), Gui.Ivory); Mid(ic, .5f, .5f, -3, 0, 54, 54);
        // Flèches de chaque côté
        foreach (int dir in new[] { -1, 1 })
        {
            var b = Bare(dir < 0 ? "Btn_Précédente" : "Btn_Suivante", d.transform); Mid(b, .5f, .5f, dir * 455, 390, 150, 300);
            var a = Img("Icône", b.transform, Icon("back"), Gui.Ivory); Mid(a, .5f, .5f, 0, 0, 72, 72); a.transform.localScale = new Vector3(-dir, 1, 1);
            UnityEventTools.AddIntPersistentListener(b.onPressed, d.Step, dir); Set(d, dir < 0 ? "prevBtn" : "nextBtn", b);
        }
        // Petites photos des voisines, celle du milieu plus grande
        var so = new SerializedObject(d); var arr = so.FindProperty("thumbs"); arr.arraySize = 7;
        for (int i = 0; i < 7; i++)
        {
            bool mid = i == 3; float w = mid ? 156 : 126, h = w * 1.4f;
            var b = Bare("Voisine" + (i + 1), d.transform); Mid(b, .5f, 0, (i - 3) * 144 + (i == 3 ? 0 : i < 3 ? -12 : 12), 158, w, h);
            var fr = b.GetComponent<Image>(); fr.sprite = rounded; fr.type = Image.Type.Sliced; fr.pixelsPerUnitMultiplier = 42f / 18f; fr.color = Gui.Gold; b.bg = null;
            var mask = Img("Fond", b.transform, null, Black, 14); float e = mid ? 6 : 4; Fill(mask.rectTransform, e, e, e, e); mask.gameObject.AddComponent<Mask>();
            var ph = Raw("Photo", mask.transform); var fit = Fit(ph);
            var q = Txt("Manquante", mask.transform, "?", 56, bold, Gui.Mute);
            UnityEventTools.AddIntPersistentListener(b.onPressed, d.Step, i - 3);
            var t = arr.GetArrayElementAtIndex(i); t.FindPropertyRelative("button").objectReferenceValue = b; t.FindPropertyRelative("frame").objectReferenceValue = fr; t.FindPropertyRelative("photo").objectReferenceValue = ph; t.FindPropertyRelative("fitter").objectReferenceValue = fit; t.FindPropertyRelative("missing").objectReferenceValue = q.gameObject;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        d.transform.Find("DustCounter").SetAsLastSibling(); close.transform.SetAsLastSibling();
    }
}
