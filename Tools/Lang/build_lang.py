# Fabrique Assets/Resources/Lang/<code>.txt (lus par Lang.cs) et vérifie qu'aucun texte n'est oublié.
#   python Tools/Lang/build_lang.py
# Sources : interface.txt et infos.txt (une colonne par langue), cartes_<code>.txt (clé|nom|phrase ; nom vide = comme en français).
# Nouvelle carte : ajouter sa ligne dans chaque cartes_<code>.txt.
# Nouvelle langue : une colonne de plus dans interface.txt et infos.txt, un cartes_<code>.txt, une ligne dans LANGS et RULES,
# le code et le nom dans Lang.cs, un bouton dans SettingsScreen/LangPanel, et les images des boosters (Tools/Pack3D/make_pack_proposals.py langues).
import glob, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, "..", "..")
LANGS = ["en", "es", "de", "it", "pt"]
SEP = " ‖ "

# Règles pour les valeurs des statistiques : (expression, remplacement), appliquées dans l'ordre
RULES = {
    "en": [(r"^environ ", "about "), (r"^plus de ", "over "), (r"^jusqu'à ", "up to "), (r"^tous les ([\d,. ]+) ans", r"every \1 years"), (r"\(1re\)", "(1st)"), (r"\((\d+)e\)", lambda m: "(" + m[1] + ({1: "st", 2: "nd", 3: "rd"}.get(int(m[1]) % 10, "th") if int(m[1]) % 100 not in (11, 12, 13) else "th") + ")"),
           (r"milliards? d'années", "billion years"), (r"milliards? d'a\.-l\.", "billion ly"), (r"millions? d'années", "million years"), (r"milliards? de km", "billion km"), (r"millions? de km", "million km"), (r"millions? d'a\.-l\.", "million ly"), (r"a\.-l\.", "ly"), (r"× le Soleil", "× the Sun"), (r"km de long", "km long"), (r"\bjours\b", "days"), (r"\bjour\b", "day"), (r"\bans\b", "years")],
    "es": [(r"^environ ", "aprox. "), (r"^plus de ", "más de "), (r"^jusqu'à ", "hasta "), (r"^tous les ([\d,. ]+) ans", r"cada \1 años"), (r"\(1re\)", "(1.ª)"), (r"\((\d+)e\)", r"(\1.ª)"),
           (r"milliards? d'années", "mil millones de años"), (r"milliards? d'a\.-l\.", "mil millones de a. l."), (r"millions? d'années", "millones de años"), (r"milliards? de km", "mil millones de km"), (r"millions? de km", "millones de km"), (r"millions? d'a\.-l\.", "millones de a. l."), (r"a\.-l\.", "a. l."), (r"× le Soleil", "× el Sol"), (r"km de long", "km de largo"), (r"\bjours\b", "días"), (r"\bjour\b", "día"), (r"\bans\b", "años")],
    "de": [(r"^environ ", "etwa "), (r"^plus de ", "über "), (r"^jusqu'à ", "bis zu "), (r"^tous les ([\d,. ]+) ans", r"alle \1 Jahre"), (r"\(1re\)", "(1.)"), (r"\((\d+)e\)", r"(\1.)"),
           (r"milliards? d'années", "Mrd. Jahre"), (r"milliards? d'a\.-l\.", "Mrd. Lj."), (r"millions? d'années", "Mio. Jahre"), (r"milliards? de km", "Mrd. km"), (r"millions? de km", "Mio. km"), (r"millions? d'a\.-l\.", "Mio. Lj."), (r"a\.-l\.", "Lj."), (r"× le Soleil", "× Sonne"), (r"km de long", "km lang"), (r"\bjours\b", "Tage"), (r"\bjour\b", "Tag"), (r"\bans\b", "Jahre")],
    "it": [(r"^environ ", "circa "), (r"^plus de ", "più di "), (r"^jusqu'à ", "fino a "), (r"^tous les ([\d,. ]+) ans", r"ogni \1 anni"), (r"\(1re\)", "(1ª)"), (r"\((\d+)e\)", r"(\1ª)"),
           (r"milliards? d'années", "miliardi di anni"), (r"milliards? d'a\.-l\.", "miliardi di a.l."), (r"millions? d'années", "milioni di anni"), (r"milliards? de km", "miliardi di km"), (r"millions? de km", "milioni di km"), (r"millions? d'a\.-l\.", "milioni di a.l."), (r"a\.-l\.", "a.l."), (r"× le Soleil", "× il Sole"), (r"km de long", "km di lunghezza"), (r"\bjours\b", "giorni"), (r"\bjour\b", "giorno"), (r"\bans\b", "anni")],
    "pt": [(r"^environ ", "cerca de "), (r"^plus de ", "mais de "), (r"^jusqu'à ", "até "), (r"^tous les ([\d,. ]+) ans", r"a cada \1 anos"), (r"\(1re\)", "(1ª)"), (r"\((\d+)e\)", r"(\1ª)"),
           (r"milliards d'années", "bilhões de anos"), (r"milliard d'années", "bilhão de anos"), (r"milliards? d'a\.-l\.", "bilhões de a.l."), (r"millions d'années", "milhões de anos"), (r"milliards de km", "bilhões de km"), (r"milliard de km", "bilhão de km"), (r"millions de km", "milhões de km"), (r"millions d'a\.-l\.", "milhões de a.l."), (r"million d'a\.-l\.", "milhão de a.l."), (r"a\.-l\.", "a.l."), (r"× le Soleil", "× o Sol"), (r"km de long", "km de comprimento"), (r"\bjours\b", "dias"), (r"\bjour\b", "dia"), (r"\bans\b", "anos")],
}


def number(m, lang):       # « 1 392 700 » et « 4,6 » dans l'écriture du pays
    whole, dec = m[1], m[2] or ""
    if lang == "es": return whole + dec
    if lang == "en": return whole.replace(" ", ",") + dec.replace(",", ".")
    return whole.replace(" ", ".") + dec


def value(v, lang, words):
    if v in words: return words[v]
    parts = v.split(" / ")
    if len(parts) > 1: return " / ".join(words.get(p, p) for p in parts)
    if v.startswith(("Messier", "Caldwell", "NGC", "IC ")): return v
    r = re.sub(r"(?<![\d(])(\d{1,3}(?: \d{3})+|\d+)(,\d+)?(?![\d)])", lambda m: number(m, lang), v)
    for a, b in RULES[lang]: r = re.sub(a, b, r)
    return r


def table(name):
    rows = {}
    for n, l in enumerate(open(os.path.join(HERE, name), encoding="utf-8"), 1):
        l = l.rstrip("\n")
        if not l.strip() or l.startswith("# "): continue
        c = l.split(SEP)
        assert len(c) == 1 + len(LANGS), f"{name} ligne {n} : {len(c)} colonnes"
        assert c[0] not in rows or rows[c[0]] == c[1:], f"{name} ligne {n} : « {c[0]} » en double"
        rows[c[0]] = c[1:]
    return rows


def code_texts():          # textes entre guillemets dans Lang.T(...) et Lang.F(...)
    for f in glob.glob(os.path.join(ROOT, "Assets/Scripts/**/*.cs"), recursive=True):
        if f.endswith("Lang.cs"): continue
        s = open(f, encoding="utf-8-sig").read()
        for m in re.finditer(r"Lang\.[TF]\(", s):
            i, depth, quoted, cur = m.end(), 1, False, ""
            while depth:
                ch = s[i]
                if quoted:
                    if ch == "\\": cur += s[i:i + 2]; i += 1
                    elif ch == '"':
                        quoted = False
                        if re.search(r"[^\W\d_]{2}", cur): yield cur
                    else: cur += ch
                elif ch == '"': quoted, cur = True, ""
                elif ch == "(": depth += 1
                elif ch == ")": depth -= 1
                i += 1


def main():
    cards = json.load(open(os.path.join(ROOT, "Assets/Resources/Cards/cards.json"), encoding="utf-8-sig"))["cards"]
    ui, infos = table("interface.txt"), table("infos.txt"); errors = []
    known = {**infos, **ui}
    need = set(code_texts()) | {c["family"] for c in cards} | {s["label"] for c in cards for s in c["stats"]}
    errors += [f"pas de traduction : {t}" for t in sorted(need - set(known))]
    for fr, tr in known.items():
        for lang, t in zip(LANGS, tr):
            if sorted(set(re.findall(r"\{\d\}", fr))) != sorted(set(re.findall(r"\{\d\}", t))) or not t.strip(): errors.append(f"{lang} : trous différents dans « {fr} »")
            if re.findall(r"</?(?:b|color|size)[^>]*>", fr) != re.findall(r"</?(?:b|color|size)[^>]*>", t): errors.append(f"{lang} : balises différentes dans « {fr[:60]} »")
    for i, lang in enumerate(LANGS):
        out = {fr: tr[i] for fr, tr in known.items()}
        words = {fr: tr[i] for fr, tr in infos.items()}
        names = {}
        rows = {}
        for l in open(os.path.join(HERE, f"cartes_{lang}.txt"), encoding="utf-8"):
            if l.strip(): k, n, f = l.rstrip("\n").split("|"); rows[k] = (n, f)
        for c in cards:
            if c["key"] not in rows: errors.append(f"{lang} : carte sans traduction {c['key']}"); continue
            n, f = rows.pop(c["key"])
            if not f: errors.append(f"{lang} : phrase vide {c['key']}")
            if n: out["@" + c["key"]] = n
            names.setdefault(c["name"], n or c["name"]) if not c["key"].startswith("constellation:") else names.__setitem__(c["name"], n or c["name"])
            out["@" + c["key"] + "#"] = f
        errors += [f"{lang} : carte inconnue {k}" for k in rows]
        same = set()
        for c in cards:
            for s in c["stats"]:
                v = s["value"]; r = names.get(v, v) if s["label"] in ("Constellation", "Étoile principale") and v in names else value(v, lang, words)
                out[v] = r
                if r == v and re.search(r"[^\W\d_]{4}", v) and s["label"] not in ("Catalogue",): same.add(v)
        if "-v" in sys.argv: print(lang, "valeurs identiques au français :", sorted(same))
        path = os.path.join(ROOT, "Assets/Resources/Lang", lang + ".txt"); os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            for k, v in out.items(): f.write(k + "\t" + v + "\n")
        print(lang, len(out), "textes")
    for e in errors: print("ERREUR", e)
    sys.exit(1 if errors else 0)


if __name__ == "__main__": main()
