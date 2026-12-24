using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Passe la scène Main au nouveau style (mélange A1 + A3). À lancer une seule fois, sur la scène d'avant (Backups/avant_nouvelle_ui_2026-12-23.zip).
public static class BuildMainUI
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

    [MenuItem("Supernova TCG/Nouveau style dans Main")]
    public static void Build()
    {
        if (AssetDatabase.IsValidFolder("Assets/Art/TestUI")) { var e = AssetDatabase.MoveAsset("Assets/Art/TestUI", "Assets/Art/UI"); if (e != "") throw new Exception(e); }
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" }))
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
            if (ti == null || (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && !ti.mipmapEnabled)) continue;
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png"); star = Icon("star");
        if (regular == null || bold == null || star == null || Icon("gear") == null) throw new Exception("images ou police absentes");

        Prefabs();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas");
        Restyle(canvas);
        foreach (var b in canvas.GetComponentsInChildren<JuicyButton>(true)) if (b.bg != null && b.label != null && b.GetComponent<LevelNode>() == null) Tint(b, b.bg.color);
        // Fond : noir, étoiles gardées, nuages à peine visibles
        var back = canvas.transform.Find("World/Background");
        var grad = Get<RawImage>(back, "Gradient"); grad.texture = null; grad.color = Black;
        foreach (var n in new[] { "Cloud1", "Cloud2", "Cloud3" }) Get<Image>(back, n).color = new Color(.25f, .35f, .6f, .06f);

        var gm = scene.GetRootGameObjects().Select(o => o.GetComponent<GameManager>()).First(x => x != null);
        T Screen<T>() where T : GameScreen => (T)gm.screens.First(s => s is T);
        var home = Screen<HomeScreen>();
        Home(home);
        Collection(Screen<CollectionScreen>());
        BattleUI(Screen<BattleScreen>());
        Nav(gm, home, Screen<CollectionScreen>(), Screen<SkyMapScreen>(), Screen<QuizScreen>());
        Others(Screen<SkyMapScreen>(), Screen<QuizScreen>(), Screen<TowerScreen>());
        foreach (var c in canvas.GetComponentsInChildren<Component>(true)) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("[Nouveau style] terminé");
    }

    static void Prefabs()
    {
        Prefab("Button", g => { Restyle(g); g.transform.Find("Lip").gameObject.SetActive(false); g.transform.Find("Bg/Highlight").gameObject.SetActive(false); Tint(g.GetComponent<JuicyButton>(), Gui.Gold); });
        Prefab("DustCounter", g => { Restyle(g); g.GetComponent<Image>().color = new Color(0, 0, 0, 0); var i = Get<Image>(g.transform, "Icon"); i.sprite = star; i.material = null; i.rectTransform.sizeDelta = Vector2.one * 46; i.GetComponent<Spinner>().enabled = false; i.transform.localRotation = Quaternion.identity; i.rectTransform.anchorMin = i.rectTransform.anchorMax = new Vector2(1, .5f); i.rectTransform.pivot = new Vector2(1, .5f); i.rectTransform.anchoredPosition = new Vector2(-18, 0); var v = Get<Text>(g.transform, "Value"); v.alignment = TextAnchor.MiddleRight; Fill(v.rectTransform, 0, 0, 76, 0); });
        Prefab("TeamPickCell", g => { Restyle(g); Get<Text>(g.transform, "InTeam/Text").color = Gui.Ink; });
        Prefab("LevelNode", g => {
            Restyle(g); g.transform.Find("Lip").gameObject.SetActive(false); var n = new SerializedObject(g.GetComponent<LevelNode>());
            n.FindProperty("lockedColor").colorValue = Hex("181A22"); n.FindProperty("openColor").colorValue = Gui.Ivory; n.FindProperty("clearedColor").colorValue = Gui.Gold; n.ApplyModifiedPropertiesWithoutUndo();
            Get<Text>(g.transform, "Number").color = Gui.Ink; foreach (var p in new[] { "Lock/Body", "Lock/Shackle" }) Get<Image>(g.transform, p).color = Hex("6B6E7A"); });
        Prefab("CollectionCell", g => {
            Restyle(g); const float strip = 50;
            ((RectTransform)g.transform).sizeDelta = new Vector2(CollectionCell.W, CollectionCell.H);
            Fill((RectTransform)g.transform.Find("CardSlot"), 0, 0, 0, strip); Fill((RectTransform)g.transform.Find("Silhouette"), 0, 0, 0, strip); Fill((RectTransform)g.transform.Find("MasterFrame"), -10, -10, -10, strip - 10);
            foreach (var n in new[] { "HyperBadge", "CountBadge" }) ((RectTransform)g.transform.Find(n)).anchoredPosition += new Vector2(0, strip / 2);
            Get<Image>(g.transform, "CountBadge").color = Black;
            var s = Img("Rareté", g.transform, null, Gui.Gold, 12); var r = s.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(0, 40); r.anchoredPosition = Vector2.zero; r.SetSiblingIndex(1);
            var t = Txt("Nom", r, "SUPERNOVA", 25, bold, Gui.Ink);
            Set(g.GetComponent<CollectionCell>(), "rarityStrip", s); Set(g.GetComponent<CollectionCell>(), "rarityText", t); });
        Prefab("FighterView", g => {
            var fv = g.GetComponent<FighterView>(); Restyle(g); ((RectTransform)g.transform).sizeDelta = new Vector2(180, 216);
            foreach (var n in new[] { "CardSlot", "Role" }) Clear(g.transform, n);
            var ring = Img("Anneau", g.transform, circle, Gui.Gold); Mid(ring, .5f, 1, 0, -78, 156, 156); ring.transform.SetAsFirstSibling();
            var dark = Img("Noir", ring.transform, circle, Black); Fill(dark.rectTransform, 7, 7, 7, 7);
            var mask = Img("Rond", ring.transform, circle, Color.white); Fill(mask.rectTransform, 11, 11, 11, 11); mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var ph = Raw("Photo", mask.transform); Set(fv, "photo", ph); Set(fv, "ring", ring);
            var hp = Get<Image>(g.transform, "HpBack"); hp.sprite = null; hp.color = Line; At(hp, .5f, 1, 0, -166, 150, 12); var fill = Get<Image>(hp.transform, "HpFill"); fill.sprite = null; Fill(fill.rectTransform);
            var tx = Get<Text>(hp.transform, "HpText"); tx.fontSize = 26; tx.color = Gui.Ivory; At(tx, .5f, 1, 0, -14, 150, 34); foreach (var o in tx.GetComponents<Outline>()) Object.DestroyImmediate(o);
            var so = new SerializedObject(fv); so.FindProperty("hpHigh").colorValue = Green; so.FindProperty("hpEnemy").colorValue = Red; so.ApplyModifiedPropertiesWithoutUndo();
            var ko = Get<Text>(g.transform, "KO"); ko.fontSize = 54; Mid(ko, .5f, 1, 0, -78, 180, 90); });
    }

    // ---------- Accueil ----------
    static void Home(HomeScreen s)
    {
        foreach (var n in new[] { "Showcase", "Btn_COLLECTION", "Btn_COMBAT", "Btn_QUIZ", "Btn_ALBUM", "Btn_MISSIONS", "Subtitle" }) Clear(s, n);
        s.transform.Find("Floater/Rays").gameObject.SetActive(false);
        // Décor, plus grand que l'écran (encoche, zoom à l'ouverture)
        var bg = Node("Décor", s.transform); Fill(bg, -80, -320, -80, -320); bg.SetAsFirstSibling();
        var touch = Img("Zone_glisser", bg, null, new Color(0, 0, 0, 0)); touch.raycastTarget = true;
        var photo = Raw("Photo", bg); var fit = Fit(photo);
        var globe = Raw("Astre", bg); Mid(globe, .5f, 0, 0, 430, 2100, 2100); globe.texture = Sp(Art + "Jupiter.png").texture;
        Fade("Fondu_haut", bg, Black, 1000, true); Fade("Fondu_bas", bg, Black, 1300, false);
        Set(s, "photo", photo); Set(s, "photoFitter", fit); Set(s, "globe", globe);
        var so = new SerializedObject(s); var looks = so.FindProperty("looks");
        var L = new[] { new[]{"","","messier:m42"}, new[]{"SYSTÈME SOLAIRE","Jupiter",""}, new[]{"CONSTELLATIONS","","constellation:ori"}, new[]{"ÉTOILES CÉLÈBRES","Soleil",""}, new[]{"CIEL PROFOND","","messier:m16"}, new[]{"CALDWELL","","caldwell:c49"}, new[]{"NGC","","ngc:3324"}, new[]{"EXPLORATION","Terre",""}, new[]{"ASTRONAUTES","Lune",""} };
        looks.arraySize = L.Length;
        for (int i = 0; i < L.Length; i++) { var e = looks.GetArrayElementAtIndex(i); e.FindPropertyRelative("set").stringValue = L[i][0]; e.FindPropertyRelative("globe").objectReferenceValue = L[i][1] == "" ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Art + L[i][1] + ".png"); e.FindPropertyRelative("photoKey").stringValue = L[i][2]; }
        so.ApplyModifiedPropertiesWithoutUndo();

        Mid(s.transform.Find("Logo"), .5f, 1, 0, -120, 470, 155);
        At(s.transform.Find("DustCounter"), 1, 1, -30, -65, 260, 80);
        var title = Txt("Album", s.transform, "Tous les albums", 112, bold, Gui.Ivory); At(title, .5f, 1, 0, -225, 1000, 130); title.resizeTextForBestFit = true; title.resizeTextMaxSize = 112; title.resizeTextMinSize = 60; title.horizontalOverflow = HorizontalWrapMode.Wrap; title.verticalOverflow = VerticalWrapMode.Truncate;
        var count = Txt("Compte", s.transform, "0 cartes sur 0", 42, regular, Gui.Ivory); At(count, .5f, 1, 0, -360, 1000, 54);
        var show = Txt("Vitrine", s.transform, "", 34, regular, Gui.Gold); At(show, .5f, 1, 0, -416, 1000, 46);
        Set(s, "albumTitle", title); Set(s, "albumCount", count); Set(s, "showcaseText", show);

        var area = Node("Zone_booster", s.transform); Fill(area, 0, 480, 0, 655); Set(s, "packArea", area);
        area.SetSiblingIndex(s.transform.Find("Floater").GetSiblingIndex());
        var fl = (RectTransform)s.transform.Find("Floater"); fl.SetParent(area, false); Mid(fl, .5f, .5f, 0, 0, 10, 10);
        for (int side = -1; side <= 1; side += 2)
        {
            var b = Bare(side < 0 ? "Btn_AlbumPrécédent" : "Btn_AlbumSuivant", area); Mid(b, side < 0 ? 0 : 1, .5f, side < 0 ? 40 : -40, 30, 250, 250);
            var m = Img("Rond", b.transform, circle, Color.white); m.gameObject.AddComponent<Mask>().showMaskGraphic = false; Img("Noir", m.transform, null, Black);
            Set(s, side < 0 ? "prevDisc" : "nextDisc", Raw("Image", m.transform));
            if (side < 0) UnityEventTools.AddPersistentListener(b.onPressed, s.PreviousAlbum); else UnityEventTools.AddPersistentListener(b.onPressed, s.NextAlbum);
            b.transform.SetAsFirstSibling();
        }

        // Boutons, du bas vers le haut (la barre de menu fait 232 de haut)
        var open = Get<JuicyButton>(s, "Btn_OUVRIR"); Mid(open, .5f, 0, 0, 345, 970, 160); Str(open.label, "Ouvrir un booster"); Font(open.label, bold, 56); Tint(open, Gui.Gold);
        var spe = Get<JuicyButton>(s, "Btn_SPECIAUX"); Mid(spe, 1, 0, -217, 345, 325, 160); Font(spe.label, bold, 38); Tint(spe, Gui.Surface); Round(open, 80); Round(spe, 80);
        var timer = Get<Text>(s, "Timer"); At(timer, .5f, 0, 0, 440, 1000, 50); Col(timer, Gui.Ivory); Font(timer, regular, 34);
        var ev = Get<JuicyButton>(s, "Btn_EVENEMENT"); Mid(ev, .5f, 0, 0, 570, 970, 136); Tint(ev, A(Black, .82f), Gui.Ivory); Round(ev, 68);
        Font(ev.label, bold, 38); Align(ev.label, TextAnchor.MiddleLeft); Fill(ev.label.rectTransform, 130, 0, 180, 0);
        At(Img("Étoile", ev.transform, star, Gui.Gold), 0, .5f, 46, 0, 54, 54); var go = Txt("Ouvrir", ev.transform, "Ouvrir", 40, bold, Gui.Gold, TextAnchor.MiddleRight); At(go, 1, .5f, -46, 0, 160, 60); Set(s, "eventOpen", go.gameObject);
        var gear = Get<JuicyButton>(s, "Btn_REGLAGES"); Mid(gear, 0, 1, 80, -105, 120, 110); Tint(gear, new Color(0, 0, 0, 0)); Str(gear.label, ""); Mid(Img("Icône", gear.transform, Icon("gear"), Gui.Ivory), .5f, .5f, 0, 0, 68, 68);
        Mid(s.transform.Find("Btn_Cheat+5"), 0, 1, 90, -400, 140, 70); Mid(s.transform.Find("Btn_Cheat+SPE"), 1, 1, -90, -400, 140, 70);
        var badge = (RectTransform)new SerializedObject(s).FindProperty("badge").objectReferenceValue; var bi = badge.GetComponent<Image>(); if (bi != null) Col(bi, Gui.Gold); foreach (var t in badge.GetComponentsInChildren<Text>(true)) Col(t, Gui.Ink);
        s.transform.Find("MissionsPanel").SetAsLastSibling();
    }
    static void Round(JuicyButton b, float radius) { var so = new SerializedObject(b.bg); so.FindProperty("m_PixelsPerUnitMultiplier").floatValue = 42f / radius; so.ApplyModifiedPropertiesWithoutUndo(); }

    // ---------- Barre de menu ----------
    static void Nav(GameManager gm, HomeScreen home, params GameScreen[] others)
    {
        var bar = Img("NavBar", home.transform.parent.parent, null, Black); bar.raycastTarget = true; var r = bar.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(0, 232); r.anchoredPosition = Vector2.zero;
        var under = Img("Dessous", r, null, Black).rectTransform; under.anchorMax = new Vector2(1, 0); under.pivot = new Vector2(.5f, 1); under.sizeDelta = new Vector2(200, 320); under.anchoredPosition = Vector2.zero;
        var line = Img("Trait", r, null, Hex("23252E")).rectTransform; line.anchorMin = new Vector2(0, 1); line.sizeDelta = new Vector2(0, 3);
        var nav = bar.gameObject.AddComponent<NavBar>(); var so = new SerializedObject(nav); so.FindProperty("home").objectReferenceValue = home; var tabs = so.FindProperty("tabs"); tabs.arraySize = 5;
        string[] ic = { "pack", "cards", "fight", "quiz", "check" }, nm = { "Boosters", "Collection", "Combat", "Quiz", "Missions" };
        var screens = new GameScreen[] { home, others[0], others[1], others[2], null };
        for (int i = 0; i < 5; i++)
        {
            var b = Bare("Onglet_" + nm[i], r); Mid(b, .5f, .5f, (i - 2) * 206, 14, 206, 190);
            var icon = Img("Icône", b.transform, Icon(ic[i]), Gui.Mute); Mid(icon, .5f, .5f, 0, 28, 70, 70);
            var t = Txt("Nom", b.transform, nm[i], 34, bold, Gui.Mute); Mid(t, .5f, .5f, 0, -42, 200, 44);
            var dot = Img("Pastille", b.transform, circle, Gui.Gold); Mid(dot, .5f, .5f, 44, 60, 24, 24);
            UnityEventTools.AddIntPersistentListener(b.onPressed, nav.Go, i);
            var e = tabs.GetArrayElementAtIndex(i); e.FindPropertyRelative("button").objectReferenceValue = b; e.FindPropertyRelative("icon").objectReferenceValue = icon; e.FindPropertyRelative("label").objectReferenceValue = t; e.FindPropertyRelative("dot").objectReferenceValue = dot.gameObject; e.FindPropertyRelative("screen").objectReferenceValue = screens[i];
            dot.gameObject.SetActive(false);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Set(gm, "nav", nav);
    }

    // ---------- Collection ----------
    static void Collection(CollectionScreen s)
    {
        foreach (var n in new[] { "Title", "Btn_RETOUR" }) Clear(s, n);
        var alb = Get<JuicyButton>(s, "Btn_Album"); Mid(alb, 0, 1, 400, -100, 720, 110); Tint(alb, new Color(0, 0, 0, 0), Gui.Ivory); Font(alb.label, bold, 72); Align(alb.label, TextAnchor.MiddleLeft); Fill(alb.label.rectTransform, 10, 0, 70, 0);
        var lso = new SerializedObject(alb.label); lso.FindProperty("m_FontData.m_BestFit").boolValue = true; lso.FindProperty("m_FontData.m_MaxSize").intValue = 72; lso.FindProperty("m_FontData.m_MinSize").intValue = 40; lso.ApplyModifiedPropertiesWithoutUndo();
        At(Img("Flèche", alb.transform, Icon("down"), Gui.Ivory), 1, .5f, 0, 0, 56, 56);
        At(s.transform.Find("DustCounter"), 1, 1, -30, -60, 260, 80);
        var pr = Get<Text>(s, "Progress"); At(pr, 0, 1, 50, -160, 980, 50); Align(pr, TextAnchor.MiddleLeft); Font(pr, regular, 34);
        At(s.transform.Find("ProgressBar"), .5f, 1, 0, -222, 980, 12); Get<Image>(s, "ProgressBar").pixelsPerUnitMultiplier = 7; Get<Image>(s, "ProgressBar/Fill").pixelsPerUnitMultiplier = 7;
        Mid(s.transform.Find("Btn_CADEAU"), 1, 1, -170, -178, 270, 70);
        Mid(s.transform.Find("Filters"), .5f, 1, 0, -300, 1040, 104);
        foreach (Transform c in s.transform.Find("Filters")) { var b = c.GetComponent<JuicyButton>(); b.RT.sizeDelta = new Vector2(166, 100); var i = c.Find("Icon"); if (i != null) i.gameObject.SetActive(false); Font(b.label, bold, 27); Fill(b.label.rectTransform); c.GetComponent<CanvasGroup>().alpha = 1; Round(b, 22); }
        var so = new SerializedObject(s); so.FindProperty("chipSpacing").floatValue = 170; so.FindProperty("chipWidth").floatValue = 160; so.FindProperty("chipSpacingWithHyper").floatValue = 146; so.FindProperty("chipWidthWithHyper").floatValue = 138; so.ApplyModifiedPropertiesWithoutUndo();
        foreach (var n in new[] { "SearchField", "Btn_Tri", "Btn_Type" }) { var r = (RectTransform)s.transform.Find(n); r.anchoredPosition = new Vector2(r.anchoredPosition.x, -405); }
        Fill((RectTransform)s.transform.Find("Grid"), 20, 460, 20, 362);
        Mid(s.transform.Find("Btn_MES CARTES"), .5f, 0, -345, 297, 300, 96); Font(Get<JuicyButton>(s, "Btn_MES CARTES").label, bold, 34);
        string[] pg = { "Btn_Page <<", "Btn_Page <", "Btn_Page >", "Btn_Page >>" }; float[] x = { -120, -15, 345, 450 };
        for (int i = 0; i < 4; i++) { Mid(s.transform.Find(pg[i]), .5f, 0, x[i], 297, 95, 96); Tint(Get<JuicyButton>(s, pg[i]), Gui.Surface); }
        Mid(s.transform.Find("Page"), .5f, 0, 165, 297, 250, 80); Font(Get<Text>(s, "Page"), regular, 32);
    }

    // ---------- Combat ----------
    static void BattleUI(BattleScreen s)
    {
        foreach (var n in new[] { "EnemyLabel", "TeamLabel" }) Clear(s, n);
        var bg = Img("Fond", s.transform, null, Color.black); Fill(bg.rectTransform, -80, -320, -80, -320); bg.transform.SetAsFirstSibling(); bg.raycastTarget = true;
        var duel = Node("Duel", s.transform); Fill(duel, 0, 0, 0, 288); duel.SetSiblingIndex(1);
        // Adversaire en haut
        var up = Node("Adversaire", duel); up.anchorMin = new Vector2(0, .5f); up.offsetMin = new Vector2(-20, 0); up.offsetMax = new Vector2(20, 100); up.gameObject.AddComponent<RectMask2D>();
        var p1 = Raw("Photo", up); var f1 = Fit(p1);
        // Ta carte en bas, coupée en diagonale
        const float Ht = 1330, D = 56f / 406 * Ht;
        var cut = Img("TaCarte", duel, Sp(Art + "Diagonale.png"), Color.white); cut.gameObject.AddComponent<Mask>().showMaskGraphic = false; Img("Noir", cut.transform, null, Color.black);
        var cr = cut.rectTransform; cr.anchorMin = cr.anchorMax = new Vector2(.5f, .5f); cr.pivot = new Vector2(.5f, 1); cr.sizeDelta = new Vector2(1120, Ht); cr.anchoredPosition = new Vector2(0, D / 2);
        var hold = Node("Cadre", cut.transform); hold.anchorMin = new Vector2(0, 1); hold.pivot = new Vector2(.5f, 1); hold.sizeDelta = new Vector2(0, 1110); hold.anchoredPosition = Vector2.zero;
        var p2 = Raw("Photo", hold); var f2 = Fit(p2);
        for (int i = 0; i < 2; i++) Fade("Fondu_haut", duel, Color.black, 830, true);
        for (int i = 0; i < 3; i++) Fade("Fondu_bas", duel, Color.black, 940, false);
        var ln = Img("Trait", duel, null, Gui.Gold).rectTransform; ln.anchorMin = ln.anchorMax = Vector2.one * .5f; ln.sizeDelta = new Vector2(1160, 7); ln.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(D, 1120) * Mathf.Rad2Deg);
        Side(s, "enemyDuel", up.gameObject, duel, p1, f1, Red, true); Side(s, "playerDuel", cut.gameObject, duel, p2, f2, Green, false);

        float[] xs = { -404, -202, 0, 202, 404 };
        for (int i = 0; i < 5; i++) { Mid(s.transform.Find("Arena/Enemy" + (i + 1)), .5f, 1, xs[i], -270, 180, 216); Mid(s.transform.Find("Arena/Player" + (i + 1)), .5f, 0, xs[i], 418, 180, 216); }
        Mid(s.transform.Find("Title"), .5f, 1, 0, -92, 560, 100); Font(Get<Text>(s, "Title"), bold, 36);
        foreach (var n in new[] { "Btn_Vitesse", "Btn_PASSER" }) Tint(Get<JuicyButton>(s, n), A(Gui.Surface, .75f), Gui.Ivory);
        var rd = Get<Text>(s, "Round"); Mid(rd, 0, .5f, 200, 158, 340, 60); Align(rd, TextAnchor.MiddleLeft); Font(rd, bold, 42); Col(rd, Gui.Gold);
        Mid(s.transform.Find("Banner"), .5f, .5f, 0, 144, 1120, 230);
        string[] bn = { "Btn_METEORE", "Btn_SOIN", "Btn_BOUCLIER" }, ic = { "meteor", "heal", "shield" }, tx = { "Météore\n<size=30>-12 % de PV</size>", "Soin\n<size=30>+20 % de PV</size>", "Bouclier\n<size=30>dégâts ÷ 2</size>" };
        for (int i = 0; i < 3; i++) { var b = Get<JuicyButton>(s, bn[i]); Mid(b, .5f, 0, (i - 1) * 345, 150, 330, 230); Tint(b, Hex("14161D"), Gui.Ivory); Str(b.label, tx[i]); Font(b.label, bold, 40); Fill(b.label.rectTransform, 0, 80, 0, 10); Mid(Img("Icône", b.transform, Icon(ic[i]), Gui.Gold), .5f, 1, 0, -52, 72, 72); }
    }
    static void Side(BattleScreen s, string field, GameObject go, Transform duel, RawImage photo, AspectRatioFitter fit, Color c, bool top)
    {
        var d = go.AddComponent<DuelPanel>(); var box = Node(top ? "Nom_adversaire" : "Nom_ta_carte", duel); At(box, 0, top ? 1 : 0, 50, top ? -400 : 265, 640, 240);
        var info = Txt("Rareté", box, "", 34, bold, Gui.Gold, TextAnchor.MiddleLeft); At(info, 0, 1, 0, 0, 640, 46);
        var n = Txt("Nom", box, "", 96, bold, Gui.Ivory, TextAnchor.MiddleLeft); At(n, 0, 1, 0, -44, 640, 110); n.resizeTextForBestFit = true; n.resizeTextMaxSize = 96; n.resizeTextMinSize = 44; n.horizontalOverflow = HorizontalWrapMode.Wrap; n.verticalOverflow = VerticalWrapMode.Truncate;
        var b = Img("PV", box, null, Line); At(b, 0, 1, 0, -164, 600, 14); var f = Img("Plein", b.transform, null, c);
        var hp = Txt("PV_texte", box, "", 40, bold, Gui.Ivory, TextAnchor.MiddleLeft); At(hp, 0, 1, 0, -188, 600, 50);
        var pt = Node(top ? "Dégâts_adversaire" : "Dégâts_ta_carte", duel); pt.anchorMin = pt.anchorMax = Vector2.one * .5f; pt.sizeDelta = Vector2.zero; pt.anchoredPosition = top ? new Vector2(300, 190) : new Vector2(300, -160);
        foreach (var (k, v) in new (string, Object)[] { ("photo", photo), ("fitter", fit), ("nameText", n), ("infoText", info), ("hpText", hp), ("hpFill", f.rectTransform), ("popupPoint", pt) }) Set(d, k, v);
        Set(s, field, d);
    }

    // ---------- Carte du ciel, quiz, tour ----------
    static void Others(SkyMapScreen map, QuizScreen quiz, TowerScreen tower)
    {
        Clear(map, "Btn_RETOUR"); Clear(quiz, "Btn_RETOUR");
        var tour = Get<JuicyButton>(map, "Btn_TOUR"); Mid(tour, .5f, 0, 0, 315, 970, 120); Font(tour.label, bold, 44); Str(tour.label, "TOUR SANS FIN");
        var path = (RectTransform)map.transform.Find("Path"); Fill(path, 0, 440, 0, 390);
        Mid(quiz.transform.Find("Btn_SUIVANTE"), .5f, 0, 0, 310, 970, 110);
        foreach (var n in new[] { "Question", "Result", "Btn_Reponse1", "Btn_Reponse2", "Btn_Reponse3", "Btn_Reponse4" }) { var r = (RectTransform)quiz.transform.Find(n); r.anchoredPosition += new Vector2(0, 130); }
        var pa = (RectTransform)quiz.transform.Find("PhotoArea"); pa.offsetMin += new Vector2(0, 130);
    }

    // 2e passage, après les premières captures
    [MenuItem("Supernova TCG/Retouches du style")]
    public static void Fix()
    {
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png"); star = Icon("star");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas"); var log = "";
        foreach (var b in canvas.GetComponentsInChildren<JuicyButton>(true))
            foreach (var n in new[] { "Lip", "Bg/Highlight" }) { var t = b.transform.Find(n); if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false); }
        foreach (var o in canvas.GetComponentsInChildren<Outline>(true))
        {
            if (o.GetComponentInParent<CardView>(true) != null) continue;
            var c = o.effectColor; log += o.transform.parent.name + "/" + o.name + "=" + ColorUtility.ToHtmlStringRGBA(c) + " ";
            if (c.b > c.g + .1f && c.b > .3f) o.effectColor = A(Line, c.a);
        }
        foreach (var i in canvas.GetComponentsInChildren<Image>(true)) if (i.name == "Window" || i.name.StartsWith("Row")) log += i.transform.parent.name + "/" + i.name + ":" + ColorUtility.ToHtmlStringRGBA(i.color) + " ";
        var home = canvas.GetComponentInChildren<HomeScreen>(true); var bg = home.transform.Find("Décor");
        Fade("Fondu_bas2", bg, Black, 1050, false);
        var so = new SerializedObject(home); so.FindProperty("looks").GetArrayElementAtIndex(2).FindPropertyRelative("photoKey").stringValue = "constellation:cru"; so.ApplyModifiedPropertiesWithoutUndo();
        foreach (var d in canvas.GetComponentsInChildren<CardDetailPopup>(true)) { var im = d.GetComponent<Image>(); if (im != null) { log += "Detail:" + ColorUtility.ToHtmlStringRGBA(im.color); im.color = A(Black, .95f); } }
        foreach (var c in canvas.GetComponentsInChildren<Component>(true)) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("[Retouches] " + log);
    }
}
