using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Construit une fois la scène d'essai Assets/Scenes/TestUI.unity (mélange A1 + A3). Mesures en unités de la maquette (390 de large).
public static class BuildTestUI
{
    const float K = 1080f / 390f;
    const string Art = "Assets/Art/UI/";
    static readonly Color Black = Hex("07080C"), Ivory = Hex("F4F0E6"), Gold = Hex("EFBB55"), Mute = Hex("B4B6C0"), Line = Hex("33353F"), Ink = Hex("1A1206"), Red = Hex("FF7B62"), Green = Hex("7BD9A2");
    static readonly string[] RarityHex = { "B9BEDC", "49C5F0", "FFC73A", "C98BFF", "FF7A45" };
    static readonly string[] RarityName = { "Poussière", "Lunaire", "Stellaire", "Nébuleuse", "Supernova" };
    static Font regular, medium, bold;
    static Sprite rounded, circle, sparkle;

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }
    static Sprite Sp(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(p);
    static Sprite Icon(string n) => Sp(Art + "Icone_" + n + ".png");

    // ---------- Outils ----------
    static RectTransform Node(string name, Transform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.gameObject.layer = 5;
        rt.SetParent(parent, false);
        return Fill(rt);
    }
    static RectTransform Fill(RectTransform r, float l = 0, float t = 0, float rr = 0, float b = 0)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(l, b) * K; r.offsetMax = new Vector2(-rr, -t) * K;
        return r;
    }
    // x, y depuis le haut gauche (top) ou le bas gauche (bottom : y = distance entre le bas de l'écran et le bas de l'objet)
    static RectTransform Top(RectTransform r, float x, float y, float w, float h)
    { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y) * K; r.sizeDelta = new Vector2(w, h) * K; return r; }
    static RectTransform Bottom(RectTransform r, float x, float y, float w, float h)
    { r.anchorMin = r.anchorMax = r.pivot = Vector2.zero; r.anchoredPosition = new Vector2(x, y) * K; r.sizeDelta = new Vector2(w, h) * K; return r; }

    static Image Img(string name, Transform p, Sprite s, Color c, float radius = 0)
    {
        var i = Node(name, p).gameObject.AddComponent<Image>();
        i.sprite = s; i.color = c; i.raycastTarget = false;
        if (radius > 0) { i.sprite = rounded; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 42f / (radius * K); }
        return i;
    }
    static Text Txt(string name, Transform p, string s, float size, Font f, Color c, TextAnchor a = TextAnchor.MiddleLeft)
    {
        var t = Node(name, p).gameObject.AddComponent<Text>();
        t.text = s; t.font = f; t.fontSize = Mathf.RoundToInt(size * K); t.color = c; t.alignment = a; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
    // Titre un peu resserré, comme sur la maquette
    static Text Title(string name, Transform p, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft) => Txt(name, p, s, size, bold, c, a);
    static void Squeeze(Text t) { var r = t.rectTransform; float w = r.sizeDelta.x; r.localScale = new Vector3(0.86f, 1, 1); r.sizeDelta = new Vector2(w / 0.86f, r.sizeDelta.y); }

    static Button Click(Graphic g)
    {
        g.raycastTarget = true;
        var b = g.gameObject.AddComponent<Button>();
        b.targetGraphic = g;
        var c = b.colors; c.highlightedColor = Color.white; c.selectedColor = Color.white; c.pressedColor = new Color(0.72f, 0.72f, 0.72f); b.colors = c;
        return b;
    }
    // Zone de clic invisible, plus grande que le dessin
    static Button Hit(string name, Transform p) { var i = Img(name, p, null, new Color(1, 1, 1, 0)); var b = Click(i); b.transition = Selectable.Transition.None; return b; }
    static void Show(Button b, GameObject go, bool on) => UnityEventTools.AddBoolPersistentListener(b.onClick, go.SetActive, on);

    static Texture Photo(string key)
    {
        string f = CardDatabase.ByKey(key).photo;
        return Resources.Load<Texture2D>("Cards/Photos/" + f);
    }
    // Photo qui remplit tout le cadre, sans déformation
    static RectTransform Cover(string name, Transform p, Texture t, Sprite mask = null, float radius = 0)
    {
        RectTransform box;
        if (mask != null || radius > 0) { var m = Img(name, p, mask, Color.white, radius); m.gameObject.AddComponent<Mask>().showMaskGraphic = false; box = m.rectTransform; }
        else { box = Node(name, p); box.gameObject.AddComponent<RectMask2D>(); }
        Img("Fond", box, null, Color.black);
        var r = Node("Photo", box).gameObject.AddComponent<RawImage>();
        r.texture = t; r.raycastTarget = false;
        var a = r.gameObject.AddComponent<AspectRatioFitter>(); a.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; a.aspectRatio = (float)t.width / t.height;
        return box;
    }
    static Image Fade(string name, Transform p, Color c, bool flip = false)
    {
        var i = Img(name, p, Sp(Art + "Fondu.png"), c);
        if (flip) i.rectTransform.localScale = new Vector3(1, -1, 1);
        return i;
    }
    static void Star(Transform p, float x, float y, float s, Color c) => Top(Img("Étoile", p, sparkle, c).rectTransform, x, y, s, s);
    static void Bar(Transform p, float x, float yBottom, float w, float v, Color c)
    {
        var b = Img("PV", p, null, Line); Bottom(b.rectTransform, x, yBottom, w, 4);
        var f = Img("Plein", b.transform, null, c).rectTransform; f.anchorMax = new Vector2(v, 1); f.offsetMin = f.offsetMax = Vector2.zero;
    }

    static readonly string[] TabIcons = { "pack", "cards", "fight", "quiz", "check" }, TabNames = { "Boosters", "Collection", "Combat", "Quiz", "Missions" };
    static List<Button[]> navs = new List<Button[]>();
    static void Nav(Transform p, int on)
    {
        var bar = Img("Menu", p, null, Black); var r = bar.rectTransform; bar.raycastTarget = true;
        r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(0, 84 * K); r.anchoredPosition = Vector2.zero;
        var line = Img("Trait", r, null, Hex("23252E")).rectTransform; line.anchorMin = new Vector2(0, 1); line.offsetMin = new Vector2(0, -3); line.offsetMax = Vector2.zero;
        var list = new Button[5];
        for (int i = 0; i < 5; i++)
        {
            var b = Hit("Onglet_" + TabNames[i], r); Bottom((RectTransform)b.transform, 10 + i * 74, 14, 74, 66);
            var c = i == on ? Gold : Mute;
            Top(Img("Icône", b.transform, Icon(TabIcons[i]), c).rectTransform, 25, 7, 24, 24);
            Top(Txt("Nom", b.transform, TabNames[i], 12, medium, c, TextAnchor.MiddleCenter).rectTransform, 0, 36, 74, 18);
            if (i == 4) Top(Img("Pastille", b.transform, circle, Gold).rectTransform, 46, 4, 8, 8);
            list[i] = b;
        }
        navs.Add(list);
    }

    static string Count(string set)
    {
        var cards = CardDatabase.InSet(set);
        return cards.FindAll(c => Save.Owned(c.id) > 0).Count + " cartes sur " + cards.Count;
    }

    [MenuItem("Supernova TCG/Construire TestUI")]
    public static void Build()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art.TrimEnd('/') }))
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (ti == null) continue;   // les polices contiennent aussi une texture
            if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && !ti.mipmapEnabled) continue;
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); medium = AssetDatabase.LoadAssetAtPath<Font>(Art + "Roboto-Medium.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png"); sparkle = Icon("star");
        Save.Load(); navs.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.orthographic = true; cam.cullingMask = 0;
        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        var cv = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); cv.layer = 5;
        cv.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cv.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        // Colonne de 1080 de large : tout l'écran sur un téléphone, au milieu dans une fenêtre large
        var phone = Node("Téléphone", cv.transform); phone.anchorMin = new Vector2(.5f, 0); phone.anchorMax = new Vector2(.5f, 1); phone.sizeDelta = new Vector2(1080, 0); phone.gameObject.AddComponent<RectMask2D>();
        Img("Fond", phone, null, Black);

        var home = Home(phone); var coll = Collection(phone); var fight = Fight(phone);
        var screens = new[] { home, coll, fight };
        foreach (var nav in navs)
            for (int i = 0; i < 3; i++) { for (int s = 0; s < 3; s++) if (s != i) Show(nav[i], screens[s], false); Show(nav[i], screens[i], true); }
        var back = fight.transform.Find("Btn_RETOUR").GetComponent<Button>(); Show(back, fight, false); Show(back, home, true);
        coll.SetActive(false); fight.SetActive(false);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestUI.unity");
        Debug.Log("[TestUI] scène construite");
    }

    // ---------- Accueil : albums à la A1, photo plein écran de la A3 ----------
    static GameObject Home(Transform phone)
    {
        var root = Node("Accueil", phone);
        string[] sets = { "SYSTÈME SOLAIRE", "CIEL PROFOND", "EXPLORATION" }, names = { "Système solaire", "Ciel profond", "Exploration" };
        var pages = new GameObject[3];
        var pagesRoot = Node("Albums", root);
        for (int i = 0; i < 3; i++)
        {
            var pg = Node("Album_" + names[i], pagesRoot); pages[i] = pg.gameObject;
            if (i == 1) Cover("Photo_Aigle", pg, Photo("messier:m16"));
            else
            {
                var pl = Img(i == 0 ? "Jupiter" : "Lune", pg, Sp(Art + (i == 0 ? "Jupiter.png" : "Lune.png")), Color.white).rectTransform;
                pl.anchorMin = pl.anchorMax = new Vector2(.5f, 0); pl.sizeDelta = Vector2.one * 760 * K; pl.anchoredPosition = new Vector2(0, 40 * K);
            }
            var up = Fade("Fondu_haut", pg, Black, true).rectTransform; up.anchorMin = new Vector2(0, 1); up.pivot = new Vector2(.5f, .5f); up.sizeDelta = new Vector2(0, 230 * K); up.anchoredPosition = new Vector2(0, -115 * K);
            var dn = Fade("Fondu_bas", pg, Black).rectTransform; dn.anchorMax = new Vector2(1, 0); dn.pivot = new Vector2(.5f, 0); dn.sizeDelta = new Vector2(0, 330 * K); dn.anchoredPosition = Vector2.zero;
            var t = Title("Titre", pg, names[i], 42, Ivory, TextAnchor.MiddleCenter); Top(t.rectTransform, 0, 104, 390, 50); t.rectTransform.pivot = new Vector2(.5f, 1); t.rectTransform.anchoredPosition = new Vector2(195, -104) * K; Squeeze(t);
            Top(Txt("Compte", pg, Count(sets[i]), 15, regular, i == 1 ? Ivory : Mute, TextAnchor.MiddleCenter).rectTransform, 0, 154, 390, 22);
        }
        // Les albums voisins, à toucher sur les côtés
        for (int i = 0; i < 3; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                int to = (i + side + 3) % 3;
                RectTransform d = to == 1 ? Cover("Vers_" + names[to], pages[i].transform, Photo("messier:m16"), circle) : Img("Vers_" + names[to], pages[i].transform, Sp(Art + (to == 0 ? "Jupiter.png" : "Lune.png")), Color.white).rectTransform;
                d.anchorMin = d.anchorMax = new Vector2(side < 0 ? 0 : 1, .5f); d.sizeDelta = Vector2.one * 92 * K; d.anchoredPosition = new Vector2(side < 0 ? 4 : -4, 24) * K;
                var h = Hit("Zone", d); Show(h, pages[i], false); Show(h, pages[to], true);
            }
        pages[1].SetActive(false); pages[2].SetActive(false);

        Top(Img("Réglages", root, Icon("gear"), Ivory).rectTransform, 20, 50, 24, 24);
        var logo = Img("Logo", root, Sp("Assets/Art/Logo/Logo.png"), Color.white); logo.preserveAspect = true; Top(logo.rectTransform, 110, 36, 170, 56);
        Star(root, 316, 54, 17, Gold); Top(Txt("Poussière", root, Save.Data.dust.ToString(), 17, bold, Ivory, TextAnchor.MiddleRight).rectTransform, 330, 50, 40, 24);

        var area = Node("Zone_booster", root); Fill(area, 74, 190, 74, 268);
        var pack = Img("Booster", area, Sp(Art + "Booster.png"), Color.white); pack.preserveAspect = true;

        var ev = Img("Btn_ÉVÉNEMENT", root, null, new Color(Black.r, Black.g, Black.b, .82f), 26); Bottom(ev.rectTransform, 20, 188, 350, 52); Click(ev);
        Star(ev.transform, 18, 17, 18, Gold); Top(Txt("Texte", ev.transform, "Ursides : un booster offert", 15, medium, Ivory).rectTransform, 48, 0, 200, 52); Top(Txt("Ouvrir", ev.transform, "Ouvrir", 15, bold, Gold, TextAnchor.MiddleRight).rectTransform, 270, 0, 62, 52);
        var go = Img("Btn_OUVRIR", root, null, Gold, 32); Bottom(go.rectTransform, 20, 108, 350, 66); Click(go);
        Top(Txt("Texte", go.transform, "Ouvrir un booster", 21, medium, Ink, TextAnchor.MiddleCenter).rectTransform, 0, 9, 350, 28); Top(Txt("Réserve", go.transform, Save.Data.packs + " en réserve", 15, regular, Ink, TextAnchor.MiddleCenter).rectTransform, 0, 36, 350, 20);
        Nav(root, 0);
        return root.gameObject;
    }

    // ---------- Collection : mosaïque de la A3, fiche de la A1 ----------
    static GameObject Collection(Transform phone)
    {
        var root = Node("Collection", phone);
        var grid = Node("Mosaïque", root);
        var ttl = Title("Album", grid, "Système solaire", 30, Ivory); Top(ttl.rectTransform, 20, 42, 260, 36); Squeeze(ttl);
        Top(Img("Choisir", grid, Icon("down"), Ivory).rectTransform, 212, 52, 20, 20);
        Top(Txt("Compte", grid, Count("SYSTÈME SOLAIRE"), 15, regular, Mute).rectTransform, 20, 78, 250, 20);
        Top(Img("Chercher", grid, Icon("search"), Ivory).rectTransform, 346, 56, 24, 24);

        var view = Node("Défilement", grid); Fill(view, 0, 111, 0, 84); view.gameObject.AddComponent<RectMask2D>(); var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var sr = view.gameObject.AddComponent<ScrollRect>(); sr.horizontal = false; sr.scrollSensitivity = 60;
        const float U = 130.5f;
        var content = Node("Cartes", view); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, 7 * U * K); content.anchoredPosition = Vector2.zero; sr.content = content;
        // clé, colonne, ligne, taille
        object[][] tiles = {
            new object[]{"star:sun",0,0,2}, new object[]{"planet:mercury",2,0,1}, new object[]{"planet:venus",2,1,1}, new object[]{"moon:phobos",0,2,1}, new object[]{"moon:deimos",0,3,1}, new object[]{"planet:earth",1,2,2},
            new object[]{"planet:mars",0,4,1}, new object[]{"planet:jupiter",1,4,1}, new object[]{"planet:saturn",2,4,1}, new object[]{"moon:moon",0,5,2}, new object[]{"planet:uranus",2,5,1}, new object[]{"planet:neptune",2,6,1} };
        var fiches = Node("Fiches", root);
        var sheets = new List<GameObject>(); var openers = new List<Button>(); var defs = new List<CardDef>();
        foreach (var o in tiles)
        {
            var c = CardDatabase.ByKey((string)o[0]); if (c == null) { Debug.LogError("[TestUI] carte absente : " + o[0]); continue; }
            int s = (int)o[3]; float size = s * U - 1.5f;
            var tile = Cover("Carte_" + c.name, content, Photo(c.key)); Top(tile, (int)o[1] * U, (int)o[2] * U, size, size);
            var fd = Fade("Fondu", tile, Color.black).rectTransform; fd.anchorMax = new Vector2(1, 0); fd.pivot = new Vector2(.5f, 0); fd.sizeDelta = new Vector2(0, (s > 1 ? 90 : 56) * K); fd.anchoredPosition = Vector2.zero;
            Bottom(Img("Rareté", tile, sparkle, Hex(RarityHex[(int)c.rarity])).rectTransform, 10, s > 1 ? 15 : 11, s > 1 ? 20 : 13, s > 1 ? 20 : 13);
            var n = Txt("Nom", tile, c.name, s > 1 ? 27 : 15, s > 1 ? bold : medium, Ivory); Bottom(n.rectTransform, s > 1 ? 36 : 28, s > 1 ? 8 : 7, 100, s > 1 ? 34 : 20);
            openers.Add(Hit("Zone", tile)); defs.Add(c); sheets.Add(Sheet(fiches, c));
        }
        for (int i = 0; i < sheets.Count; i++)
        {
            Show(openers[i], sheets[i], true);
            var f = sheets[i].transform; Show(f.Find("Btn_RETOUR").GetComponent<Button>(), sheets[i], false);
            int prev = (i + sheets.Count - 1) % sheets.Count, next = (i + 1) % sheets.Count;
            Neighbour(f, defs[prev], -1, sheets[i], sheets[prev]); Neighbour(f, defs[next], 1, sheets[i], sheets[next]);
            for (int k = -2; k <= 2; k++)
            {
                int j = (i + k + sheets.Count) % sheets.Count; float x = 20 + (k + 2) * 72;
                if (k == 0) Bottom(Img("Choisie", f, circle, Gold).rectTransform, x - 3, 107, 68, 68);
                var d = Cover("Pastille_" + defs[j].name, f, Photo(defs[j].key), circle); Bottom(d, x, 110, 62, 62);
                if (k != 0) { var h = Hit("Zone", d); Show(h, sheets[i], false); Show(h, sheets[j], true); }
            }
            sheets[i].SetActive(false);
        }
        Nav(root, 1);
        return root.gameObject;
    }

    static void Neighbour(Transform f, CardDef c, int side, GameObject from, GameObject to)
    {
        var r = Cover("Voisine_" + c.name, f.Find("Zone_carte"), Photo(c.key), null, 10);
        r.anchorMin = new Vector2(.5f, .09f); r.anchorMax = new Vector2(.5f, .91f); r.sizeDelta = new Vector2(176 * K, 0); r.anchoredPosition = new Vector2(side * 225 * K, 0); r.SetAsFirstSibling();
        Img("Voile", r, null, new Color(Black.r, Black.g, Black.b, .6f));
        var h = Hit("Zone", r); Show(h, from, false); Show(h, to, true);
    }

    static GameObject Sheet(Transform parent, CardDef c)
    {
        var f = Node("Fiche_" + c.name, parent); var bg = Img("Fond", f, null, Black); bg.raycastTarget = true;
        var area = Node("Zone_carte", f); Fill(area, 0, 96, 0, 386);
        var frame = Img("Cadre", area, null, Hex(RarityHex[(int)c.rarity]), 13); var ar = frame.gameObject.AddComponent<AspectRatioFitter>(); ar.aspectMode = AspectRatioFitter.AspectMode.FitInParent; ar.aspectRatio = .75f;
        Fill(Cover("Photo", frame.transform, Photo(c.key), null, 11.5f), 1.5f, 1.5f, 1.5f, 1.5f);
        var back = Hit("Btn_RETOUR", f); Top((RectTransform)back.transform, 10, 40, 260, 48); Top(Img("Flèche", back.transform, Icon("back"), Ivory).rectTransform, 6, 12, 24, 24); Top(Txt("Texte", back.transform, "Système solaire", 17, medium, Ivory).rectTransform, 36, 0, 200, 48);
        var n = Title("Nom", f, c.name, 38, Ivory, TextAnchor.MiddleCenter); Bottom(n.rectTransform, 0, 336, 390, 44); n.rectTransform.pivot = new Vector2(.5f, 0); n.rectTransform.anchoredPosition = new Vector2(195, 336) * K; Squeeze(n);
        Bottom(Txt("Rareté", f, RarityName[(int)c.rarity], 15, medium, Hex(RarityHex[(int)c.rarity]), TextAnchor.MiddleCenter).rectTransform, 0, 312, 390, 22);
        var fl = Txt("Phrase", f, c.flavor, 15, regular, Hex("D5D6DC"), TextAnchor.MiddleCenter); fl.horizontalOverflow = HorizontalWrapMode.Wrap; Bottom(fl.rectTransform, 24, 252, 342, 56);
        Bottom(Img("Trait", f, null, Hex("2B2D37")).rectTransform, 20, 246, 350, 1);
        for (int i = 0; i < c.stats.Length && i < 3; i++)
        {
            var a = i == 0 ? TextAnchor.MiddleLeft : i == 1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight; float x = i == 0 ? 20 : i == 1 ? 150 : 270, w = i == 1 ? 130 : 100;
            Bottom(Txt("Info_" + i, f, c.stats[i].label, 12.5f, regular, Mute, a).rectTransform, x, 218, w, 20); Bottom(Txt("Valeur_" + i, f, c.stats[i].value, 14, medium, Ivory, a).rectTransform, x, 196, w, 22);
        }
        Top(Txt("Numéro", f, (CardDatabase.InSet(c.set).IndexOf(c) + 1) + " sur " + CardDatabase.InSet(c.set).Count, 15, regular, Mute, TextAnchor.MiddleRight).rectTransform, 270, 40, 100, 48);
        return f.gameObject;
    }

    // ---------- Combat : écran coupé en deux de la A3, équipes en ronds de la A1 ----------
    static GameObject Fight(Transform phone)
    {
        var root = Node("Combat", phone); var bg = Img("Fond", root, null, Color.black); bg.raycastTarget = true;
        var area = Node("Terrain", root); Fill(area, 0, 0, 0, 104);
        var up = Cover("Adversaire", area, Photo("planet:saturn")); up.anchorMin = new Vector2(0, .5f); Fill2(up, 0, 0);
        for (int i = 0; i < 2; i++) { var f1 = Fade("Fondu_haut", area, Color.black, true).rectTransform; f1.anchorMin = new Vector2(0, 1); f1.pivot = new Vector2(.5f, .5f); f1.sizeDelta = new Vector2(0, 300 * K); f1.anchoredPosition = new Vector2(0, -150 * K); }
        var cut = Img("Ta_carte", area, Sp(Art + "Diagonale.png"), Color.white); cut.gameObject.AddComponent<Mask>().showMaskGraphic = false; Img("Fond", cut.transform, null, Color.black);
        const float H = 480, D = 56f / 406 * H;   // hauteur du morceau, et pente de la diagonale
        var down = cut.rectTransform; down.anchorMin = down.anchorMax = new Vector2(.5f, .5f); down.pivot = new Vector2(.5f, 1); down.sizeDelta = new Vector2(390, H) * K; down.anchoredPosition = new Vector2(0, D / 2 * K);
        Top(Cover("Photo", down, Photo("explo:apollo-11")), 0, 0, 390, 400);
        for (int i = 0; i < 3; i++) { var f2 = Fade("Fondu_bas", area, Color.black).rectTransform; f2.anchorMax = new Vector2(1, 0); f2.pivot = new Vector2(.5f, 0); f2.sizeDelta = new Vector2(0, 340 * K); f2.anchoredPosition = Vector2.zero; }
        var ln = Img("Trait", area, null, Gold).rectTransform; ln.anchorMin = ln.anchorMax = new Vector2(.5f, .5f); ln.sizeDelta = new Vector2(410 * K, 3 * K); ln.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(D, 390) * Mathf.Rad2Deg);

        var back = Hit("Btn_RETOUR", root); Top((RectTransform)back.transform, 10, 40, 60, 44); Top(Img("Flèche", back.transform, Icon("back"), Ivory).rectTransform, 8, 10, 24, 24);
        Top(Txt("Titre", root, "Tour, étage 33", 20, bold, Ivory, TextAnchor.MiddleCenter).rectTransform, 80, 40, 230, 44);
        Top(Txt("Passer", root, "Passer", 16, medium, Ivory, TextAnchor.MiddleRight).rectTransform, 300, 40, 70, 44);

        string[] foe = { "planet:mars", "planet:saturn", "planet:jupiter", "comet:67p", "comet:hale-bopp" }, me = { "messier:m31", "explo:apollo-11", "explo:hubble", "explo:iss", "messier:m42" };
        Team(area, foe, new[] { 1f, .64f, 1f, .37f, 1f }, Red, true); Team(area, me, new[] { 1f, .73f, 1f, 1f, .71f }, Green, false);
        Name(area, "Saturne", "190 / 297 PV", .64f, Red, true); Name(area, "Apollo 11", "168 / 231 PV", .73f, Green, false);
        var hit = Title("Dégâts", area, "-64", 62, Gold, TextAnchor.MiddleRight); var hr = hit.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(1, .5f); hr.pivot = new Vector2(1, .5f); hr.sizeDelta = new Vector2(150, 70) * K; hr.anchoredPosition = new Vector2(-20, -14) * K;

        var bar = Img("Pouvoirs", root, null, Black).rectTransform; bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(.5f, 0); bar.sizeDelta = new Vector2(0, 104 * K); bar.anchoredPosition = Vector2.zero;
        string[] ic = { "meteor", "heal", "shield" }, nm = { "Météore", "Soin", "Bouclier" }, ds = { "-12 % de PV", "+20 % de PV", "dégâts ÷ 2" };
        for (int i = 0; i < 3; i++)
        {
            var b = Img("Btn_" + nm[i], bar, null, Black); Bottom(b.rectTransform, i * 130, 10, 130, 94); Click(b);
            Top(Img("Icône", b.transform, Icon(ic[i]), Gold).rectTransform, 52, 9, 26, 26); Top(Txt("Nom", b.transform, nm[i], 16, medium, Ivory, TextAnchor.MiddleCenter).rectTransform, 0, 38, 130, 22); Top(Txt("Effet", b.transform, ds[i], 13, regular, Mute, TextAnchor.MiddleCenter).rectTransform, 0, 60, 130, 18);
            if (i > 0) Bottom(Img("Trait", bar, null, Line).rectTransform, i * 130, 22, 1, 66);
        }
        return root.gameObject;
    }
    static void Fill2(RectTransform r, float a, float b) { r.offsetMin = new Vector2(0, a); r.offsetMax = new Vector2(0, b); }

    static void Team(Transform p, string[] keys, float[] hp, Color c, bool top)
    {
        var row = Node(top ? "Équipe_adverse" : "Ton_équipe", p);
        if (top) Top(row, 20, 92, 350, 64); else Bottom(row, 20, 14, 350, 64);
        for (int i = 0; i < 5; i++)
        {
            float x = i * 74;
            if (i == 1) Bottom(Img("Active", row, circle, Ivory).rectTransform, x - 2, 9, 58, 58);
            Bottom(Cover("Carte_" + CardDatabase.ByKey(keys[i]).name, row, Photo(keys[i]), circle), x, 11, 54, 54);
            Bar(row, x, 0, 54, hp[i], c);
        }
    }
    static void Name(Transform p, string n, string hp, float v, Color c, bool top)
    {
        var box = Node(top ? "Nom_adverse" : "Ton_nom", p);
        if (top) Top(box, 20, 170, 230, 78); else Bottom(box, 20, 90, 230, 78);
        var t = Title("Nom", box, n, 38, Ivory); Top(t.rectTransform, 0, 0, 230, 44); Squeeze(t);
        Bar(box, 0, 26, 210, v, c);
        Bottom(Txt("PV", box, hp, 15, medium, Ivory).rectTransform, 0, 0, 230, 20);
    }
}
