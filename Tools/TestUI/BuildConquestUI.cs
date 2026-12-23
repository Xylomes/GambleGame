using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Construit l'écran Conquête (scène Main) et le prefab ConquestTile (23/12/2026). Relancer refait l'écran à zéro.
public static class BuildConquestUI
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
        var pow = Img("Force", r, circle, Gui.Gold); Mid(pow, 1, 1, -31, -31, 54, 54); var pt = Txt("Texte", pow.transform, "0", 34, bold, Gui.Ink);
        var cost = Img("Prix", r, circle, Hex("2F7BE0")); Mid(cost, 0, 1, 31, -31, 54, 54); var ct = Txt("Texte", cost.transform, "0", 34, bold, Color.white);
        var shade = Img("Ombre", r, null, A(Black, .72f), 20); shade.gameObject.SetActive(false);
        var t = g.AddComponent<ConquestTile>(); t.button = b;
        Set(t, "border", border); Set(t, "photo", photo); Set(t, "nameText", name); Set(t, "powerText", pt); Set(t, "costText", ct); Set(t, "costBadge", cost.gameObject); Set(t, "powerBadge", pow); Set(t, "shade", shade.gameObject);
        var pre = PrefabUtility.SaveAsPrefabAsset(g, P + "ConquestTile.prefab"); Object.DestroyImmediate(g); return pre;
    }

    [MenuItem("Supernova TCG/Construire l'écran Conquête")]
    public static void Build()
    {
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "Roboto-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "Roboto-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png");
        var scene = EditorSceneManager.GetActiveScene(); if (scene.name != "Main") throw new Exception("ouvrir Main");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas");
        var screens = canvas.GetComponentInChildren<QuizScreen>(true).transform.parent;
        var old = screens.Find("ConquestScreen"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var tile = Tile();

        var root = Node("ConquestScreen", screens); root.gameObject.AddComponent<CanvasGroup>(); var s = root.gameObject.AddComponent<ConquestScreen>();
        var turn = Txt("Tour", root, "Tour 1 / 5", 60, bold, Gui.Ivory); Mid(turn, .5f, 1, 0, -85, 700, 80);

        // Lieux : adversaire en haut, toi en bas
        var area = Node("Lieux", root); Fill(area, 20, 150, 20, 590); var lanes = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            var frame = Img("Lieu_" + (i + 1), area, null, A(Row, .55f), 28); frame.raycastTarget = true; var fr = frame.rectTransform; fr.anchorMin = new Vector2(i / 3f, 0); fr.anchorMax = new Vector2((i + 1) / 3f, 1); fr.offsetMin = new Vector2(6, 0); fr.offsetMax = new Vector2(-6, 0);
            var btn = frame.gameObject.AddComponent<JuicyButton>(); btn.bg = frame; var lane = frame.gameObject.AddComponent<ConquestLane>(); lane.button = btn;
            var mid = Img("Milieu", fr, null, Black, 22); var mr = mid.rectTransform; mr.anchorMin = new Vector2(0, .5f); mr.anchorMax = new Vector2(1, .5f); mr.offsetMin = new Vector2(8, -125); mr.offsetMax = new Vector2(-8, 125); mid.gameObject.AddComponent<Mask>();
            var photo = Raw("Photo", mr); var fit = Fit(photo); Img("Ombre", mr, null, A(Black, .62f));
            var foe = Txt("Score_adversaire", mr, "0", 58, bold, Gui.Ivory); Mid(foe, .5f, 1, 0, -36, 300, 60);
            var title = Best(Txt("Nom", mr, "Mars", 36, bold, Gui.Gold), 22); Mid(title, .5f, .5f, 0, 28, 310, 46);
            var hint = Best(Txt("Bonus", mr, "Engins et astronautes  +3", 26, regular, Gui.Ivory), 18); Mid(hint, .5f, .5f, 0, -26, 306, 62);
            var my = Txt("Score_toi", mr, "0", 58, bold, Gui.Ivory); Mid(my, .5f, 0, 0, 36, 300, 60);
            Object[] Side(string n, bool top)
            {
                var side = Node(n, fr); side.anchorMin = new Vector2(0, top ? .5f : 0); side.anchorMax = new Vector2(1, top ? 1 : .5f); side.offsetMin = new Vector2(8, top ? 131 : 6); side.offsetMax = new Vector2(-8, top ? -6 : -131);
                var l = new Object[Conquest.MaxPerPlace];
                for (int k = 0; k < l.Length; k++)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, side); g.name = "Carte_" + (k + 1); var r = (RectTransform)g.transform; int row = top ? k : l.Length - 1 - k;   // la 1re près du milieu
                    r.anchorMin = new Vector2(0, row / 3f); r.anchorMax = new Vector2(1, (row + 1) / 3f); r.offsetMin = new Vector2(0, 4); r.offsetMax = new Vector2(0, -4);
                    g.GetComponent<Image>().raycastTarget = false; g.SetActive(false); l[k] = g.GetComponent<ConquestTile>();
                }
                return l;
            }
            Arr(lane, "enemies", Side("Adversaire", true));
            var hi = Img("Surbrillance", fr, null, A(Gui.Gold, .13f), 28); hi.rectTransform.anchorMax = new Vector2(1, .5f); hi.rectTransform.offsetMax = new Vector2(0, -129); hi.enabled = false;
            Arr(lane, "mine", Side("Toi", false));
            Set(lane, "highlight", hi); Set(lane, "photo", photo); Set(lane, "photoFitter", fit); Set(lane, "title", title); Set(lane, "hint", hint); Set(lane, "myScore", my); Set(lane, "enemyScore", foe); lanes[i] = lane;
        }

        // Énergie et message
        var gem = Img("Énergie", root, circle, Hex("2F7BE0")); Mid(gem, 0, 0, 80, 532, 92, 92); var en = Txt("Valeur", gem.transform, "2", 56, bold, Color.white);
        var lab = Txt("Énergie_nom", root, "énergie", 32, regular, Gui.Mute, TextAnchor.MiddleLeft); At(lab, 0, .5f, 140, 0, 160, 50); lab.rectTransform.anchorMin = lab.rectTransform.anchorMax = Vector2.zero; lab.rectTransform.anchoredPosition = new Vector2(140, 532);
        var msg = Best(Txt("Message", root, "Touche une carte, puis un lieu.", 38, regular, Gui.Ivory, TextAnchor.MiddleRight), 26); var ms = msg.rectTransform; ms.anchorMin = Vector2.zero; ms.anchorMax = new Vector2(1, 0); ms.offsetMin = new Vector2(290, 497); ms.offsetMax = new Vector2(-40, 567);

        var hand = Node("Main", root); hand.anchorMin = Vector2.zero; hand.anchorMax = new Vector2(1, 0); hand.offsetMin = new Vector2(20, 180); hand.offsetMax = new Vector2(-20, 445);
        var tiles = new Object[Conquest.StartHand + Conquest.Turns - 1];
        for (int i = 0; i < tiles.Length; i++) { var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, hand); g.name = "Carte_" + (i + 1); Mid(g.transform, .5f, .5f, 0, 0, 205, 265); tiles[i] = g.GetComponent<ConquestTile>(); }
        var end = Btn("Btn_FIN_DU_TOUR", root, "Fin du tour", 50, Gui.Gold, s.EndTurn); Mid(end, .5f, 0, 0, 95, 1000, 116);
        Btn("Btn_RETOUR", root, "", 0, Row, s.Back); BackArrow(s);

        // Résultat
        var res = Img("Résultat", root, null, A(Black, .86f)); res.raycastTarget = true; Fill(res.rectTransform, -80, -320, -80, -320); var rg = res.gameObject.AddComponent<CanvasGroup>();
        var box = Img("Cadre", res.transform, null, Panel, 40); Mid(box, .5f, .5f, 0, 0, 940, 640);
        var rt = Txt("Titre", box.transform, "VICTOIRE !", 100, bold, Gui.Gold); Mid(rt, .5f, 1, 0, -105, 880, 120);
        var rx = Txt("Texte", box.transform, "Lieux gagnés : toi 2, adversaire 1", 42, regular, Gui.Ivory); Mid(rx, .5f, 1, 0, -235, 880, 120);
        var note = Txt("Note", box.transform, "Partie d'essai : rien à gagner pour l'instant.", 32, regular, Gui.Mute); Mid(note, .5f, 1, 0, -335, 880, 50);
        var again = Btn("Btn_REJOUER", box.transform, "Rejouer", 48, Gui.Gold, s.Replay); Mid(again, .5f, 0, 0, 205, 840, 112);
        var quit = Btn("Btn_QUITTER", box.transform, "Retour", 48, Gui.Surface, s.Back); Mid(quit, .5f, 0, 0, 78, 840, 112);
        res.gameObject.SetActive(false);

        Set(s, "turnText", turn); Set(s, "energyText", en); Set(s, "message", msg); Arr(s, "lanes", lanes); Set(s, "handArea", hand); Arr(s, "handTiles", tiles); Set(s, "endBtn", end); Set(s, "resultPanel", rg); Set(s, "resultTitle", rt); Set(s, "resultText", rx);
        root.gameObject.SetActive(false);

        var gm = Object.FindAnyObjectByType<GameManager>(); Arr(gm, "screens", gm.screens.Where(x => x != null && !(x is ConquestScreen)).Concat(new GameScreen[] { s }).ToArray());
        foreach (var c in root.GetComponentsInChildren<Component>(true)) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[Conquête] écran construit, écrans=" + gm.screens.Length);
    }
}
