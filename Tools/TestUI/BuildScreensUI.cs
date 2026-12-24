using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Nouvelle mise en page de la carte du ciel, de la tour, de l'équipe, du quiz et des réglages (23/12/2026). À lancer une seule fois, après BuildMainUI.
public static class BuildScreensUI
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
    // Bouton RETOUR → flèche ronde en haut à gauche
    static void BackArrow(Component s)
    {
        var b = Get<JuicyButton>(s, "Btn_RETOUR"); Mid(b, 0, 1, 95, -85, 110, 110); Round(b, 55); Tint(b, A(Row, .9f)); Str(b.label, "");
        var i = Img("Icône", b.transform, Icon("back"), Gui.Ivory); Mid(i, .5f, .5f, -3, 0, 54, 54); b.transform.SetAsLastSibling();
    }
    // Photo plein écran assombrie, avec fondus haut et bas (dépasse de la zone sûre, comme le Décor de l'accueil)
    static RawImage Back(Component s, float light)
    {
        var d = Node("Décor", s.transform); Fill(d, -80, -320, -80, -320); d.SetAsFirstSibling();
        var p = Raw("Photo", d); p.color = new Color(light, light, light, 1); Fit(p);
        Fade("Fondu_haut", d, Black, 1000, true); Fade("Fondu_bas", d, Black, 1300, false);
        return p;
    }

    [MenuItem("Supernova TCG/Nouvelle mise en page des écrans")]
    public static void Build()
    {
        regular = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Regular.ttf"); bold = AssetDatabase.LoadAssetAtPath<Font>(Art + "ChakraPetch-Bold.ttf");
        rounded = Sp("Assets/Resources/UI/Rounded.png"); circle = Sp("Assets/Resources/UI/Circle.png"); star = Icon("star");
        var scene = EditorSceneManager.GetActiveScene(); if (scene.name != "Main") throw new Exception("ouvrir Main");
        var canvas = scene.GetRootGameObjects().First(o => o.name == "Canvas");
        T S<T>() where T : Component => canvas.GetComponentInChildren<T>(true);
        Map_(S<SkyMapScreen>()); Tower_(S<TowerScreen>()); Team_(S<TeamScreen>()); Quiz_(S<QuizScreen>()); Settings_(S<SettingsScreen>());
        foreach (var c in canvas.GetComponentsInChildren<Component>(true)) if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    static void Map_(SkyMapScreen s)
    {
        var p = Back(s, .34f); Set(s, "back", p); Set(s, "backFitter", p.GetComponent<AspectRatioFitter>());
        Clear(s, "Title");
        var n = Get<Text>(s, "ZoneName"); Font(n, bold, 72); Col(n, Gui.Ivory); Mid(n, .5f, 1, 0, -175, 740, 100);
        var so = new SerializedObject(n); so.FindProperty("m_FontData.m_BestFit").boolValue = true; so.FindProperty("m_FontData.m_MinSize").intValue = 40; so.FindProperty("m_FontData.m_MaxSize").intValue = 72; so.ApplyModifiedPropertiesWithoutUndo();
        foreach (var x in new[] { "Btn_Prev", "Btn_Next" }) { var b = Get<JuicyButton>(s, x); Mid(b, .5f, 1, x == "Btn_Prev" ? -450 : 450, -175, 110, 110); Round(b, 55); }
        Mid(s.transform.Find("ZoneInfo"), .5f, 1, 0, -250, 900, 50);
        var bar = Img("Barre", s.transform, null, A(Color.white, .16f)); Mid(bar, .5f, 1, 0, -293, 560, 8);
        var fill = Img("Plein", bar.transform, null, Gui.Gold); Set(s, "progressFill", fill.rectTransform);
        Mid(s.transform.Find("ZoneTitle"), .5f, 1, 0, -335, 1000, 50);
        Fill((RectTransform)s.transform.Find("Path"), 0, 395, 0, 430);
        var boss = (RectTransform)s.transform.Find("Path/Level10"); boss.sizeDelta = Vector2.one * 230; Col(Get<Image>(boss, "Ring"), Red); Get<RectTransform>(boss, "BossLabel").anchoredPosition = new Vector2(0, -136); Str(Get<Text>(boss, "BossLabel"), "Boss"); Col(Get<Text>(boss, "BossLabel"), Red);
        var t = Get<JuicyButton>(s, "Btn_TOUR"); Mid(t, .5f, 0, -175, 328, 620, 160); Round(t, 40); Tint(t, Gui.Gold); Font(t.label, bold, 46); Align(t.label, TextAnchor.MiddleLeft); Fill(t.label.rectTransform, 190, 0, 20, 0); Set(s, "towerText", t.label);
        var im = Img("Image", t.transform, Sp("Assets/Art/Tower/Tower.png"), Color.white); im.preserveAspect = true; Mid(im, 0, .5f, 100, 22, 150, 220);
        var ti = Get<JuicyButton>(s, "Btn_TITRES"); Mid(ti, .5f, 0, 320, 328, 330, 160); Round(ti, 40); Tint(ti, A(Row, .92f)); Font(ti.label, bold, 42);
    }

    static void Tower_(TowerScreen s)
    {
        BackArrow(s);
        var t = Get<Text>(s, "Title"); Str(t, "Tour sans fin"); Font(t, bold, 66); Mid(t, .5f, 1, 0, -85, 800, 90);
        Mid(s.transform.Find("Record"), .5f, 1, 0, -150, 900, 50);
        var tw = (RectTransform)s.transform.Find("Tower"); tw.anchorMin = Vector2.zero; tw.anchorMax = new Vector2(.62f, 1); tw.offsetMin = new Vector2(10, 480); tw.offsetMax = new Vector2(0, -210);
        // Échelle des prochains étages : celui à battre en bas, en doré
        var box = Node("Étages", s.transform); box.anchorMin = new Vector2(.62f, 0); box.offsetMin = new Vector2(0, 520); box.offsetMax = new Vector2(-50, -230);
        var so = new SerializedObject(s); var arr = so.FindProperty("ladder"); arr.arraySize = 6;
        for (int i = 0; i < 6; i++)
        {
            var row = Img("Étage_" + (i + 1), box, null, i == 0 ? Gui.Gold : A(Row, .9f - i * .12f), 30); var r = row.rectTransform; r.anchorMin = new Vector2(0, i / 6f); r.anchorMax = new Vector2(1, (i + 1) / 6f); r.offsetMin = new Vector2(0, 9); r.offsetMax = new Vector2(0, -9);
            arr.GetArrayElementAtIndex(i).objectReferenceValue = Txt("Texte", r, "Étage " + (i + 1), 42, bold, i == 0 ? Gui.Ink : A(Gui.Ivory, 1 - i * .1f));
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Font(Get<Text>(s, "Floor"), bold, 80); Mid(s.transform.Find("Floor"), .5f, 0, 0, 410, 1000, 96); Mid(s.transform.Find("Info"), .5f, 0, 0, 335, 1000, 56); Mid(s.transform.Find("Reward"), .5f, 0, 0, 280, 1000, 56);
        var b = Get<JuicyButton>(s, "Btn_COMBATTRE"); Mid(b, .5f, 0, 0, 145, 970, 150); Round(b, 75); Lab(b, "Combattre", 56);
    }

    static void Team_(TeamScreen s)
    {
        BackArrow(s);
        Font(Get<Text>(s, "Title"), bold, 66); Mid(s.transform.Find("Title"), .5f, 1, 0, -80, 800, 86); Mid(s.transform.Find("Subtitle"), .5f, 1, 0, -143, 900, 46);
        var el = Get<Text>(s, "EnemyLabel"); Str(el, "Adversaires"); Font(el, bold, 32); Align(el, TextAnchor.MiddleLeft); Mid(el, .5f, 1, 0, -205, 980, 44);
        for (int i = 0; i < 5; i++) { Mid(s.transform.Find("Enemy" + (i + 1)), .5f, 1, (i - 2) * 176, -345, 160, 224); Mid(s.transform.Find("Slot" + (i + 1)), .5f, 1, (i - 2) * 202, -650, 190, 266); }
        var tl = Get<Text>(s, "TeamLabel"); Str(tl, "Ton équipe   <size=28><color=#B3B5BF>la carte de gauche est devant</color></size>"); Font(tl, bold, 32); Align(tl, TextAnchor.MiddleLeft); Mid(tl, .5f, 1, 0, -490, 980, 44);
        Mid(s.transform.Find("Synergies"), .5f, 1, 0, -822, 1000, 66);
        foreach (var x in new[] { "Btn_CONSEIL", "Btn_RANGER" }) { var b = Get<JuicyButton>(s, x); Mid(b, .5f, 1, x == "Btn_CONSEIL" ? -248 : 248, -902, 480, 84); Round(b, 42); Lab(b, x == "Btn_CONSEIL" ? "Équipe conseillée" : "Ranger l'équipe", 34); }
        var pl = Get<Text>(s, "PickLabel"); Str(pl, "Tes cartes"); Font(pl, bold, 38); Col(pl, Gui.Ivory); Align(pl, TextAnchor.MiddleLeft); Mid(pl, .5f, 1, -240, -1002, 500, 60);
        foreach (var x in new[] { "Btn_PagePrev", "Btn_PageNext" }) { var b = Get<JuicyButton>(s, x); Mid(b, .5f, 1, x == "Btn_PagePrev" ? 180 : 450, -1002, 84, 84); Round(b, 42); }
        Mid(s.transform.Find("Page"), .5f, 1, 315, -1002, 190, 60);
        var pa = (RectTransform)s.transform.Find("PickArea"); pa.anchorMin = new Vector2(.5f, 0); pa.anchorMax = new Vector2(.5f, 1); pa.offsetMin = new Vector2(-500, 205); pa.offsetMax = new Vector2(500, -1056);
        var c = Get<JuicyButton>(s, "Btn_COMBAT"); Mid(c, .5f, 0, 0, 115, 970, 140); Round(c, 70); Lab(c, "Combattre", 56);
    }

    static void Quiz_(QuizScreen s)
    {
        var pa = (RectTransform)s.transform.Find("PhotoArea"); pa.SetAsFirstSibling(); Fill(pa, -80, -320, -80, 1130); if (pa.GetComponent<RectMask2D>() == null) pa.gameObject.AddComponent<RectMask2D>();
        var ph = pa.Find("Photo"); var f = ph.GetComponent<AspectRatioFitter>(); f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        Fade("Fondu_haut", pa, Black, 950, true); Fade("Fondu_haut2", pa, Black, 800, true); Fade("Fondu_bas", pa, Black, 420, false);
        var t = Get<Text>(s, "Title"); Str(t, "Quiz de l'espace"); Font(t, bold, 60); Align(t, TextAnchor.MiddleLeft); Mid(t, .5f, 1, -140, -75, 700, 80);
        var st = Get<Text>(s, "Status"); Align(st, TextAnchor.MiddleLeft); Col(st, Gui.Ivory); Mid(st, .5f, 1, 10, -138, 1000, 50);
        var q = Get<Text>(s, "Question"); Font(q, bold, 52); Col(q, Gui.Ivory); Mid(q, .5f, 0, 0, 1130, 1000, 150);
        for (int i = 0; i < 4; i++) { var b = Get<JuicyButton>(s, "Btn_Reponse" + (i + 1)); Mid(b, .5f, 0, 0, 975 - i * 128, 970, 112); Round(b, 36); Font(b.label, bold, 42); }
        Mid(s.transform.Find("Result"), .5f, 0, 0, 448, 980, 130);
        var n = Get<JuicyButton>(s, "Btn_SUIVANTE"); Mid(n, .5f, 0, 0, 312, 970, 116); Round(n, 58); Lab(n, "Question suivante", 46);
    }

    static void Settings_(SettingsScreen s)
    {
        BackArrow(s);
        var t = Get<Text>(s, "Title"); Str(t, "Réglages"); Font(t, bold, 66); Mid(t, .5f, 1, 0, -85, 800, 90);
        RectTransform Box(string n, float top, float h) { var i = Img(n, s.transform, null, Panel, 40); Mid(i, .5f, 1, 0, -top - h / 2, 980, h); i.transform.SetAsFirstSibling(); return i.rectTransform; }
        Box("Cadre_son", 200, 400); Box("Cadre_jeu", 630, 210);
        void Y(string n, float y) { var r = (RectTransform)s.transform.Find(n); r.anchoredPosition = new Vector2(r.anchoredPosition.x, y); }
        foreach (var x in new[] { "Music", "Sfx" }) { float y = x == "Music" ? -262 : -440; Str(Get<Text>(s, x + "Label"), x == "Music" ? "Musique" : "Effets sonores"); Y(x + "Label", y); Y(x + "Value", y); Y(x + "Slider", y - 70); }
        Y("NotifToggle", -688); Y("CheatToggle", -782);
        foreach (var x in new[] { "NotifToggle", "CheatToggle" }) { var l = Get<Text>(s, x + "/Label"); Str(l, l.text.Replace("NOTIFICATIONS", "Notifications").Replace("CHEAT MODE", "Cheat mode")); Col(l, Gui.Ivory); }
        var c = Get<JuicyButton>(s, "Btn_CREDITS"); Mid(c, .5f, 1, 0, -930, 980, 116); Round(c, 40); Tint(c, Panel, Gui.Ivory); Lab(c, "Crédits", 40);
        Str(Get<Text>(s, "ConsoleLabel"), "Console de debug"); Y("ConsoleLabel", -1060); Y("Btn_COMMANDES", -1060); Lab(Get<JuicyButton>(s, "Btn_COMMANDES"), "Commandes"); Y("CommandField", -1165); Y("Btn_OK", -1165);
        var o = (RectTransform)s.transform.Find("OutputPanel"); o.anchoredPosition = new Vector2(0, -1235); o.sizeDelta = new Vector2(980, -1290);
        foreach (var x in new[] { "HelpPanel", "CreditsPanel" }) s.transform.Find(x).SetAsLastSibling();
    }
}
