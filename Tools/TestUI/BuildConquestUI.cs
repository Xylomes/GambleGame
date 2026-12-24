using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Construit l'écran Conquête (scène Main) et le prefab ConquestTile (style « Face à face », 24/12/2026). Relancer refait l'écran à zéro.
public static class BuildConquestUI
{
    const string Art = "Assets/Art/UI/", P = "Assets/Prefabs/";
    static readonly Color Black = Hex("07080C"), Panel = Hex("12131A"), Row = Hex("1E2029"), Line = Hex("33353F"), Red = Hex("FF7B62"), Green = Hex("7BD9A2");
    static Font regular, bold; static Sprite rounded, circle, star;
    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }
    static Sprite Sp(string p) => AssetDatabase.LoadAssetAtPath<Sprite>(p);
    static Sprite TypeIcon(int kind) => kind == 0 ? null : Sp(Art + "Type_" + kind + ".png");   // Tools/UI/make_type_icons.py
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

    static void Lab(JuicyButton b, string s, int size = 0) { Str(b.label, s); if (size > 0) Font(b.label, bold, size); }
    static void Round(JuicyButton b, float radius) { var so = new SerializedObject(b.bg); so.FindProperty("m_PixelsPerUnitMultiplier").floatValue = 42f / radius; so.ApplyModifiedPropertiesWithoutUndo(); }
    // Bouton RETOUR → flèche ronde en haut à gauche
    static void BackArrow(Component s)
    {
        var b = Get<JuicyButton>(s, "Btn_RETOUR"); Mid(b, 0, 1, 95, -85, 110, 110); Round(b, 55); Tint(b, A(Row, .9f)); Str(b.label, "");
        var i = Img("Icône", b.transform, Icon("back"), Gui.Ivory); Mid(i, .5f, .5f, -3, 0, 54, 54); b.transform.SetAsLastSibling();
    }
    static JuicyButton Btn(string n, Transform p, string label, int size, Color c, UnityEngine.Events.UnityAction act)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "Button.prefab"), p);
        g.name = n; var b = g.GetComponent<JuicyButton>(); Lab(b, label, size); Tint(b, c); if (act != null) UnityEventTools.AddPersistentListener(b.onPressed, act); return b;
    }
    static void Arr(Object o, string prop, Object[] v) { var so = new SerializedObject(o); var a = so.FindProperty(prop); if (a == null) throw new Exception(o + "." + prop); a.arraySize = v.Length; for (int i = 0; i < v.Length; i++) a.GetArrayElementAtIndex(i).objectReferenceValue = v[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
    static Text Best(Text t, int min) { t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; return t; }

    static GameObject Tile()
    {
        var g = new GameObject("ConquestTile", typeof(RectTransform)); g.layer = 5; var r = (RectTransform)g.transform; r.sizeDelta = new Vector2(205, 260);
        var border = g.AddComponent<Image>(); border.sprite = rounded; border.type = Image.Type.Sliced; border.pixelsPerUnitMultiplier = 42f / 20f; border.raycastTarget = true;
        var b = g.AddComponent<JuicyButton>(); b.bg = border;
        var mask = Img("Cadre", r, null, Panel, 16); Fill(mask.rectTransform, 5, 5, 5, 5); mask.gameObject.AddComponent<Mask>();
        var photo = Raw("Photo", mask.transform);
        var fade = Fade("Fondu", mask.transform, Black, 120, false);
        var name = Best(Txt("Nom", r, "Nom", 26, bold, Gui.Ivory, TextAnchor.LowerCenter), 15); name.rectTransform.anchorMax = new Vector2(1, 0); name.rectTransform.pivot = new Vector2(.5f, 0); name.rectTransform.offsetMin = new Vector2(10, 9); name.rectTransform.offsetMax = new Vector2(-10, 71);
        var pow = Img("Force", r, circle, Gui.Gold); Mid(pow, 1, 1, -31, -31, 56, 56); var pt = Txt("Texte", pow.transform, "0", 34, bold, Gui.Ink);
        var cost = Img("Prix", r, circle, Hex("2F7BE0")); Mid(cost, 0, 1, 31, -31, 56, 56); var ct = Txt("Texte", cost.transform, "0", 34, bold, Color.white);
        var type = Img("Type", r, circle, Gui.Gold); Mid(type, 0, 1, 38, -98, 70, 70); var tb = Img("Fond", type.transform, circle, Black); Fill(tb.rectTransform, 3, 3, 3, 3); var ti = Img("Icône", type.transform, TypeIcon(3), Gui.Ivory); Fill(ti.rectTransform, 8, 8, 8, 8);
        var x2 = Img("Explosée", r, null, Hex("FF8033"), 16); Mid(x2, 1, 1, -36, -28, 62, 44); Txt("Texte", x2.transform, "×2", 32, bold, Gui.Ink); x2.gameObject.SetActive(false);
        var shade = Img("Ombre", r, null, A(Black, .6f), 20); shade.gameObject.SetActive(false); type.transform.SetAsLastSibling();   // le type reste clair même si la carte est trop chère
        var t = g.AddComponent<ConquestTile>(); t.button = b;
        Set(t, "border", border); Set(t, "photo", photo); Set(t, "nameText", name); Set(t, "powerText", pt); Set(t, "costText", ct); Set(t, "costBadge", cost.gameObject); Set(t, "costImage", cost); Set(t, "powerBadge", pow); Set(t, "typeIcon", ti); Set(t, "explodedMark", x2.gameObject); Set(t, "shade", shade.gameObject);
        Arr(t, "typeIcons", Enumerable.Range(0, CardDatabase.Kinds.Length).Select(k => (Object)TypeIcon(k)).ToArray());
        var pre = PrefabUtility.SaveAsPrefabAsset(g, P + "ConquestTile.prefab"); Object.DestroyImmediate(g); return pre;
    }

    const string Rules = "Gagne 2 lieux sur 3 en 5 tours. Un lieu va à celui qui y a le plus de points.\n\nRond de droite : les points de la carte. Rond bleu : son prix en énergie. Chaque lieu donne un bonus à certains types.\n\nExplosion : une fois par partie, double les points d'une de tes cartes posées. Ensuite, tu ne peux plus rien poser sur ce lieu.";

    // Bulles du tuto (SafeArea/Tuto), à partir de Tutorial.ConquestStep : leurs cibles sont dans l'écran qu'on vient de refaire
    static void TutorialSteps(ConquestScreen s, JuicyButton ask, DeckScreen deck)
    {
        var t = Object.FindAnyObjectByType<Tutorial>(FindObjectsInactive.Include); var so = new SerializedObject(t); var st = so.FindProperty("steps"); int i = Tutorial.ConquestStep;
        var first = st.GetArrayElementAtIndex(i); Object home = first.FindPropertyRelative("screen").objectReferenceValue, tab = first.FindPropertyRelative("target").objectReferenceValue;
        st.arraySize = i;
        void Add(string title, string text, string target, bool tap, Object screen = null, Object exact = null, string button = "Suivant")
        {
            st.arraySize = i + 1; var e = st.GetArrayElementAtIndex(i++); var tr = exact != null ? exact : s.transform.Find(target); if (tr == null) throw new Exception("cible du tuto : " + target);
            e.FindPropertyRelative("title").stringValue = title; e.FindPropertyRelative("text").stringValue = text; e.FindPropertyRelative("screen").objectReferenceValue = screen != null ? screen : s; e.FindPropertyRelative("target").objectReferenceValue = tr;
            e.FindPropertyRelative("tap").boolValue = tap; e.FindPropertyRelative("during").intValue = 0; e.FindPropertyRelative("button").stringValue = button; e.FindPropertyRelative("resume").intValue = Tutorial.ConquestStep; e.FindPropertyRelative("onShow.m_PersistentCalls.m_Calls").arraySize = 0;
        }
        Add("Nouveau combat !", "Le combat est débloqué. Touche ici, je t'explique comment jouer.", null, true, home, tab);
        Add("Ton paquet", "Tu joues avec 10 cartes. Pour ta première partie, je les ai choisies pour toi.", null, false, deck, deck.transform.Find("Paquet"));
        Add("Changer une carte", "Touche une carte de ton paquet pour l'enlever, puis une de tes cartes, plus bas, pour la remplacer.", null, false, deck, deck.transform.Find("Paquet"));
        Add("C'est parti !", "Quand tu as 10 cartes, touche ici.", null, true, deck, deck.transform.Find("Btn_COMBAT"));
        Add("Le but", "Tes cartes vont à gauche, celles de l'adversaire à droite.\n\nGagne 2 lieux sur 3 en 5 tours !", "Lieux", false);
        Add("Qui gagne un lieu ?", "Celui qui y a le plus de points à la fin.\n\nL'anneau montre qui est devant : ta couleur si c'est toi, rouge si c'est l'adversaire.", "Lieux/Lieu_1/Milieu", false);
        Add("Le bonus", "Chaque lieu aime certaines cartes.\n\nSur Mars, les engins et les astronautes valent 3 points de plus.", "Lieux/Lieu_1/Milieu", false);
        Add("Tes cartes", "Rond de droite : les points de la carte.\n\nRond bleu : son prix en énergie.", "Main/Carte_1", false);
        Add("Son type", "La petite icône à gauche montre le type de la carte : étoile, galaxie, astronaute…\n\nChaque type a son pouvoir.", "Main/Carte_1", false);
        Add("Ton énergie", "Elle sert à poser des cartes. Tu en as 2 à ce tour, puis 1 de plus à chaque tour.\n\nUne carte grisée coûte trop cher pour ce tour.", "Énergie", false);
        Add("Choisis une carte", "Touche celle-ci : tu as assez d'énergie.", "Main/Carte_1", true);
        Add("Son pouvoir", "Quand tu touches une carte, son pouvoir s'affiche ici. Ça marche aussi avec celles de l'adversaire.", "Infos", false);
        Add("Pose-la sur Mars", "Le « + » montre combien de points tu vas gagner ici.", "Lieux/Lieu_1", true);
        Add("Tu es devant !", "L'anneau a pris ta couleur : tu as plus de points que l'adversaire ici.", "Lieux/Lieu_1", false);
        Add("Termine ton tour", "L'adversaire joue en même temps que toi, sans voir tes cartes. Touche ici pour découvrir les siennes.", "Btn_FIN_DU_TOUR", true);
        Add("Et on recommence", "À chaque tour, tu reçois une carte et plus d'énergie.\n\nAu bout de 5 tours, on compte les points.", "Main", false);
        Add("Ton Explosion", "Une fois par partie : touche une de tes cartes posées, puis ce bouton. Ses points doublent.\n\nMais tu ne pourras plus rien poser sur ce lieu.", "Infos/Btn_EXPLOSION", false);
        Add("Un conseil", "Pas besoin de gagner partout : 2 lieux suffisent. Abandonne celui où tu es trop loin derrière.\n\nPour revoir les règles et les pouvoirs, touche ce « ? ».", null, false, null, ask.transform, "Jouer");
        so.ApplyModifiedPropertiesWithoutUndo();
        var step = ((Array)typeof(Tutorial).GetField("steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(t)).GetValue(Tutorial.ConquestStep + 4);   // « Le but » : 1re bulle dans le combat
        UnityEventTools.AddPersistentListener((UnityEngine.Events.UnityEvent)step.GetType().GetField("onShow").GetValue(step), s.TutorialStart); EditorUtility.SetDirty(t);
    }

    // Écran du choix des 10 cartes
    static DeckScreen Deck(Transform screens, GameObject tile)
    {
        var old = screens.Find("DeckScreen"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = Node("DeckScreen", screens); root.gameObject.AddComponent<CanvasGroup>(); var s = root.gameObject.AddComponent<DeckScreen>();
        var ti = Txt("Titre", root, "Ton paquet", 60, bold, Gui.Ivory); Mid(ti, .5f, 1, 0, -72, 760, 76);
        var count = Txt("Nombre", root, "10 / 10 cartes", 34, regular, Gui.Mute); Mid(count, .5f, 1, 0, -130, 760, 44);

        var box = Node("Paquet", root); At(box, .5f, 1, 0, -172, 1010, 452); var slots = new Object[Conquest.DeckSize];
        for (int i = 0; i < slots.Length; i++)
        {
            var frame = Img("Case_" + (i + 1), box, null, A(Row, .7f), 20); Mid(frame, .5f, 1, (i % 5 - 2) * 200, -113 - i / 5 * 226, 188, 214);
            var plus = Txt("Plus", frame.transform, "+", 70, regular, Line);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, frame.transform); g.name = "Carte"; Mid(g.transform, .5f, .5f, 0, 0, 188, 214); slots[i] = g.GetComponent<ConquestTile>();
        }
        var tip = Best(Txt("Conseil", root, "Ton paquet est équilibré.", 32, regular, Gui.Ivory), 20); Mid(tip, .5f, 1, 0, -658, 1000, 52);
        var sug = Btn("Btn_CONSEIL", root, "Paquet conseillé", 36, Row, s.SuggestDeck); Mid(sug, .5f, 1, -252, -734, 492, 84);
        var pl = Btn("Btn_LIEU", root, "Toutes les cartes", 36, Row, s.NextPlace); Mid(pl, .5f, 1, 252, -734, 492, 84); Best(pl.label, 20);

        var costs = new Object[5];
        for (int i = 0; i < 5; i++) { var b = Btn("Btn_PRIX_" + (i + 1), root, (i + 1).ToString(), 42, Hex("2F7BE0"), null); Mid(b, .5f, 1, -456 + i * 100, -834, 84, 84); Round(b, 42); Col(b.label, Color.white); costs[i] = b; }
        var prev = Btn("Btn_PagePrev", root, "<", 48, Row, s.PrevPage); Mid(prev, .5f, 1, 180, -834, 84, 84);
        var pt = Txt("Page", root, "1 / 1", 36, regular, Gui.Ivory); Mid(pt, .5f, 1, 318, -834, 180, 60);
        var nxt = Btn("Btn_PageNext", root, ">", 48, Row, s.NextPage); Mid(nxt, .5f, 1, 456, -834, 84, 84);

        var pick = Node("Tes_cartes", root); Fill(pick, 40, 892, 40, 176);
        var empty = Txt("Vide", pick, "Aucune carte avec ce filtre.", 36, regular, Gui.Mute); empty.gameObject.SetActive(false);
        var go = Btn("Btn_COMBAT", root, "Combattre", 50, Gui.Gold, s.Fight); Mid(go, .5f, 0, 0, 95, 1000, 116);
        Btn("Btn_RETOUR", root, "", 0, Row, s.Back); BackArrow(s);
        Set(s, "countText", count); Set(s, "tipText", tip); Set(s, "pageText", pt); Set(s, "emptyText", empty); Arr(s, "deckTiles", slots); Arr(s, "costBtns", costs); Set(s, "placeBtn", pl); Set(s, "fightBtn", go); Set(s, "pickArea", pick); Set(s, "tilePrefab", tile.GetComponent<ConquestTile>());
        root.gameObject.SetActive(false); return s;
    }

    [MenuItem("Supernova TCG/Construire l'écran Conquête")]
    public static void Build()
    {
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png");
        var scene = EditorSceneManager.GetActiveScene(); if (scene.name != "Main") throw new Exception("ouvrir Main");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas");
        var screens = canvas.GetComponentInChildren<QuizScreen>(true).transform.parent;
        var old = screens.Find("ConquestScreen"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var tile = Tile();

        var root = Node("ConquestScreen", screens); root.gameObject.AddComponent<CanvasGroup>(); var s = root.gameObject.AddComponent<ConquestScreen>();
        var turn = Txt("Tour", root, "Tour 1 / 5", 52, bold, Gui.Ivory); Mid(turn, .5f, 1, 0, -66, 700, 66);
        var bars = new Object[Conquest.Turns];
        for (int i = 0; i < bars.Length; i++) { var bar = Img("Barre_" + (i + 1), root, null, Line, 5); Mid(bar, .5f, 1, (i - 2) * 92, -118, 80, 10); bars[i] = bar; }
        var you = Best(Txt("Toi", root, "Toi", 34, bold, Gui.Gold, TextAnchor.MiddleLeft), 20); At(you, 0, 1, 40, -156, 360, 44);
        var him = Best(Txt("Adversaire", root, "Adversaire", 34, bold, Red, TextAnchor.MiddleRight), 20); At(him, 1, 1, -40, -156, 360, 44);

        // Lieux : l'un sous l'autre, toi à gauche, l'adversaire à droite
        var area = Node("Lieux", root); Fill(area, 20, 202, 20, 606); var lanes = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            var frame = Img("Lieu_" + (i + 1), area, null, A(Row, .4f), 28); frame.raycastTarget = true; var fr = frame.rectTransform; fr.anchorMin = new Vector2(0, (2 - i) / 3f); fr.anchorMax = new Vector2(1, (3 - i) / 3f); fr.offsetMin = new Vector2(0, 5); fr.offsetMax = new Vector2(0, -5);
            var btn = frame.gameObject.AddComponent<JuicyButton>(); btn.bg = frame; var lane = frame.gameObject.AddComponent<ConquestLane>(); lane.button = btn;
            var hi = Img("Surbrillance", fr, null, A(Gui.Gold, .16f), 28); hi.rectTransform.anchorMax = new Vector2(.345f, 1); hi.enabled = false;
            RectTransform Side(string n, float x) { var side = Node(n, fr); side.anchorMin = new Vector2(x, 0); side.anchorMax = new Vector2(x, 1); side.pivot = new Vector2(x, .5f); side.sizeDelta = new Vector2(345, 0); side.anchoredPosition = new Vector2(x == 0 ? 10 : -10, 0); return side; }
            Object[] Tiles(RectTransform side)
            {
                var l = new Object[Conquest.MaxPerPlace];
                for (int k = 0; k < l.Length; k++) { var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, side); g.name = "Carte_" + (k + 1); Mid(g.transform, .5f, .5f, 0, 0, 205, 285); g.SetActive(false); l[k] = g.GetComponent<ConquestTile>(); }
                return l;
            }
            var mid = Node("Milieu", fr); Mid(mid, .5f, .5f, 0, 0, 350, 356);
            var halo = Img("Halo", mid, Sp("Assets/Resources/UI/Glow.png"), Color.clear); Mid(halo, .5f, .5f, 0, 72, 390, 390);
            var disc = Node("Planète", mid); Mid(disc, .5f, .5f, 0, 72, 200, 200);
            var ring = Img("Anneau", disc, circle, Line);
            var gold = Img("Anneau_toi", disc, circle, Gui.Gold); gold.type = Image.Type.Filled; gold.fillMethod = Image.FillMethod.Radial360; gold.fillOrigin = (int)Image.Origin360.Left; gold.fillClockwise = true; gold.enabled = false;
            Fill(Img("Noir", disc, circle, Black).rectTransform, 10, 10, 10, 10);
            var mask = Img("Cadre", disc, circle, Black); Fill(mask.rectTransform, 15, 15, 15, 15); mask.gameObject.AddComponent<Mask>(); var photo = Raw("Photo", mask.transform); var fit = Fit(photo);
            var title = Best(Txt("Nom", mid, "Mars", 34, bold, Gui.Gold), 20); Mid(title, .5f, .5f, 0, -102, 346, 38);
            var hint = Best(Txt("Bonus", mid, "Engins et astronautes  +3", 26, regular, Gui.Ivory), 17); Mid(hint, .5f, .5f, 0, -148, 346, 58);
            // Logos des types aimés, sous la planète (remplis par ConquestLane.Setup)
            var row = Node("Logos", mid); Mid(row, .5f, .5f, 0, -45, 170, 74); var lg = row.gameObject.AddComponent<HorizontalLayoutGroup>(); lg.childAlignment = TextAnchor.MiddleCenter; lg.spacing = 8; lg.childControlWidth = lg.childControlHeight = lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            var logos = new Object[2];
            for (int k = 0; k < 2; k++) { var o = Img("Logo_" + (k + 1), row, circle, Gui.Gold); Mid(o, 0, 1, 0, 0, 74, 74); Fill(Img("Fond", o.transform, circle, Black).rectTransform, 4, 4, 4, 4); var ic2 = Img("Icône", o.transform, TypeIcon(6), Gui.Ivory); Fill(ic2.rectTransform, 11, 11, 11, 11); logos[k] = ic2; }
            Arr(lane, "logos", logos); Set(lane, "rarityIcon", Icon("star"));
            var my = Side("Toi", 0); var his = Side("Adversaire", 1); Arr(lane, "mine", Tiles(my)); Arr(lane, "enemies", Tiles(his));
            (Text score, Text gain) Score(string n, float x, Color col, Color text)
            {
                var o = Img(n, fr, circle, col); Mid(o, .5f, .5f, x, 72, 86, 86); Fill(Img("Fond", o.transform, circle, Black).rectTransform, 5, 5, 5, 5); var t = Txt("Score", o.transform, "0", 44, bold, text);
                var gain = Txt(n + "_gain", fr, "+5", 38, bold, Green); Mid(gain, .5f, .5f, x * 1.16f, 142, 120, 48); var ol = gain.gameObject.AddComponent<Outline>(); ol.effectColor = Black; ol.effectDistance = new Vector2(3, -3); gain.enabled = false; return (t, gain);
            }
            var a = Score("Score_toi", -112, Gui.Gold, Gui.Ivory); var d = Score("Score_adversaire", 112, Red, Gui.Ivory);
            Set(lane, "highlight", hi); Set(lane, "disc", disc); Set(lane, "ring", ring); Set(lane, "ringMine", gold); Set(lane, "halo", halo); Set(lane, "photo", photo); Set(lane, "photoFitter", fit); Set(lane, "title", title); Set(lane, "hint", hint);
            Set(lane, "myScore", a.score); Set(lane, "enemyScore", d.score); Set(lane, "myGain", a.gain); Set(lane, "enemyGain", d.gain); Set(lane, "mySide", my); Set(lane, "enemySide", his); lanes[i] = lane;
        }

        // Message, pouvoir de la carte choisie, Explosion et Annuler
        var info = Img("Infos", root, null, A(Panel, .95f), 28); var ir = info.rectTransform; ir.anchorMin = Vector2.zero; ir.anchorMax = new Vector2(1, 0); ir.offsetMin = new Vector2(20, 478); ir.offsetMax = new Vector2(-20, 594);
        var badge = Img("Type", ir, circle, Gui.Gold); Mid(badge, 0, .5f, 78, 0, 92, 92); Fill(Img("Fond", badge.transform, circle, Black).rectTransform, 4, 4, 4, 4); var ic = Img("Icône", badge.transform, TypeIcon(3), Gui.Ivory); Fill(ic.rectTransform, 15, 15, 15, 15);
        var msg = Best(Txt("Message", ir, "Touche une carte, puis un lieu.", 34, regular, Gui.Ivory, TextAnchor.MiddleLeft), 20); Fill(msg.rectTransform, 40, 6, 280, 6);
        var boom = Btn("Btn_EXPLOSION", ir, "Explosion", 34, Gui.Grey, s.Explode); Mid(boom, 1, .5f, -138, 0, 244, 88); Best(boom.label, 20);
        var undo = Btn("Btn_ANNULER", ir, "Annuler", 32, Gui.Surface, s.Undo); Mid(undo, 1, .5f, -368, 0, 196, 88); Best(undo.label, 20); undo.gameObject.SetActive(false);

        var hand = Node("Main", root); hand.anchorMin = Vector2.zero; hand.anchorMax = new Vector2(1, 0); hand.offsetMin = new Vector2(20, 172); hand.offsetMax = new Vector2(-20, 446);
        var tiles = new Object[Conquest.DeckSize];
        for (int i = 0; i < tiles.Length; i++) { var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, hand); g.name = "Carte_" + (i + 1); Mid(g.transform, .5f, .5f, 0, 0, 205, 274); tiles[i] = g.GetComponent<ConquestTile>(); }
        var gem = Img("Énergie", root, null, Hex("2F7BE0"), 58); Mid(gem, 0, 0, 165, 88, 270, 116); Fill(Img("Fond", gem.transform, null, Black, 54).rectTransform, 4, 4, 4, 4);
        var en = Txt("Valeur", gem.transform, "2", 60, bold, Hex("7DB2FF")); Fill(en.rectTransform, 20, 0, 180, 0); var lab = Best(Txt("Nom", gem.transform, "énergie", 32, regular, Gui.Ivory, TextAnchor.MiddleLeft), 18); Fill(lab.rectTransform, 96, 0, 20, 0);
        var end = Btn("Btn_FIN_DU_TOUR", root, "Fin du tour", 48, Gui.Gold, s.EndTurn); var er = (RectTransform)end.transform; er.anchorMin = Vector2.zero; er.anchorMax = new Vector2(1, 0); er.pivot = Vector2.one * .5f; er.offsetMin = new Vector2(320, 30); er.offsetMax = new Vector2(-30, 146);
        Btn("Btn_RETOUR", root, "", 0, Row, s.Back); BackArrow(s);

        // Résultat
        var res = Img("Résultat", root, null, A(Black, .86f)); res.raycastTarget = true; Fill(res.rectTransform, -80, -320, -80, -320); var rg = res.gameObject.AddComponent<CanvasGroup>();
        var box = Img("Cadre", res.transform, null, Panel, 40); Mid(box, .5f, .5f, 0, 0, 940, 860);
        var rt = Txt("Titre", box.transform, "VICTOIRE !", 100, bold, Gui.Gold); Mid(rt, .5f, 1, 0, -105, 880, 120);
        var rx = Txt("Texte", box.transform, "Lieux gagnés : toi 2, adversaire 1", 42, regular, Gui.Ivory); Mid(rx, .5f, 1, 0, -340, 880, 330);
        var note = Txt("Note", box.transform, "Partie d'essai : rien à gagner pour l'instant.", 32, regular, Gui.Mute); Mid(note, .5f, 0, 0, 305, 880, 50);
        var again = Btn("Btn_REJOUER", box.transform, "Rejouer", 48, Gui.Gold, s.Replay); Mid(again, .5f, 0, 0, 205, 840, 112);
        var quit = Btn("Btn_QUITTER", box.transform, "Changer mes cartes", 48, Gui.Surface, s.Back); Mid(quit, .5f, 0, 0, 78, 840, 112);
        res.gameObject.SetActive(false);

        // Aide « ? »
        var ask = Btn("Btn_AIDE", root, "?", 60, A(Row, .9f), s.Help); Mid(ask, 1, 1, -95, -85, 110, 110); Round(ask, 55); ask.transform.SetSiblingIndex(res.transform.GetSiblingIndex());
        var help = Img("Aide", root, null, A(Black, .86f)); help.raycastTarget = true; Fill(help.rectTransform, -80, -320, -80, -320); var hg = help.gameObject.AddComponent<CanvasGroup>();
        var hb = Img("Cadre", help.transform, null, Panel, 40); Mid(hb, .5f, .5f, 0, 0, 1000, 1720);
        var ht = Txt("Titre", hb.transform, "Comment jouer", 66, bold, Gui.Gold); Mid(ht, .5f, 1, 0, -90, 900, 90);
        var hx = Best(Txt("Règles", hb.transform, Rules, 34, regular, Gui.Ivory, TextAnchor.UpperLeft), 22); Fill(hx.rectTransform, 60, 150, 60, 1190);
        for (int k = 1; k < CardDatabase.Kinds.Length; k++)
        {
            var line = Node("Pouvoir_" + k, hb.transform); Mid(line, .5f, 1, 0, -592 - (k - 1) * 106, 900, 100);
            var o = Img("Type", line, circle, Gui.Gold); Mid(o, 0, .5f, 42, 0, 80, 80); Fill(Img("Fond", o.transform, circle, Black).rectTransform, 4, 4, 4, 4); Fill(Img("Icône", o.transform, TypeIcon(k), Gui.Ivory).rectTransform, 13, 13, 13, 13);
            var pn = Best(Txt("Nom", line, Conquest.PowerNames[k], 34, bold, Gui.Gold, TextAnchor.MiddleLeft), 20); At(pn, 0, 1, 104, -6, 230, 44);
            var kn = CardDatabase.Kinds[k]; var ty = Best(Txt("Cartes", line, kn.Substring(0, 1) + kn.Substring(1).ToLowerInvariant(), 28, regular, Gui.Mute, TextAnchor.MiddleLeft), 18); At(ty, 0, 1, 344, -6, 550, 44);
            var pd = Best(Txt("Effet", line, Conquest.PowerTexts[k], 30, regular, Gui.Ivory, TextAnchor.MiddleLeft), 18); At(pd, 0, 1, 104, -50, 790, 44);
        }
        var ok = Btn("Btn_COMPRIS", hb.transform, "Compris", 48, Gui.Gold, s.CloseHelp); Mid(ok, .5f, 0, 0, 88, 860, 108);
        help.gameObject.SetActive(false); Set(s, "helpPanel", hg);

        Set(s, "turnText", turn); Set(s, "energyText", en); Arr(s, "turnBars", bars); Set(s, "infoBadge", badge.gameObject); Set(s, "infoIcon", ic); Set(s, "explodeBtn", boom); Set(s, "undoBtn", undo); Set(s, "message", msg); Arr(s, "lanes", lanes); Set(s, "handArea", hand); Arr(s, "handTiles", tiles); Set(s, "endBtn", end); Set(s, "resultPanel", rg); Set(s, "resultTitle", rt); Set(s, "resultText", rx);
        root.gameObject.SetActive(false);
        var deck = Deck(screens, tile);
        TutorialSteps(s, ask, deck);

        var gm = Object.FindAnyObjectByType<GameManager>(); Arr(gm, "screens", gm.screens.Where(x => x != null && !(x is ConquestScreen) && !(x is DeckScreen)).Concat(new GameScreen[] { s, deck }).ToArray());
        foreach (var c in root.GetComponentsInChildren<Component>(true).Concat(deck.GetComponentsInChildren<Component>(true))) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[Conquête] écran construit, écrans=" + gm.screens.Length);
    }
}
