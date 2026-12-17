import json, sys, os, re, time, subprocess, html

UA = "CielProfondCardTool/0.1 (card game asset research)"
scr = os.path.dirname(os.path.abspath(__file__))
dest = sys.argv[1]
os.makedirs(dest, exist_ok=True)

pool = {}
for v in json.load(open(os.path.join(scr, "photos.json"), encoding="utf-8")).values():
    if v and "url" in v: pool[v["file"].replace("_", " ")] = v
for lst in json.load(open(os.path.join(scr, "pd_candidates.json"), encoding="utf-8")).values():
    for v in lst: pool[v["file"].replace("_", " ")] = v
for v in json.load(open(os.path.join(scr, "files1.json"), encoding="utf-8")).values():
    pool[v["file"].replace("_", " ")] = v

CHOICE = {
    "star:sun": "The Sun by the Atmospheric Imaging Assembly of NASA's Solar Dynamics Observatory - 20100819.jpg",
    "planet:mercury": "Mercury in true color.jpg", "planet:venus": "Venus from Mariner 10.jpg",
    "planet:earth": "The Earth seen from Apollo 17.jpg", "moon:moon": "Moon nearside LRO 5000.jpg",
    "planet:mars": "Mars Valles Marineris.jpeg", "moon:phobos": "Phobos colour 2008.jpg",
    "moon:deimos": "NASA-Deimos-MarsMoon-20090221.jpg", "dwarf:ceres": "Ceres - RC3 - Haulani Crater (22381131691) (cropped).jpg",
    "planet:jupiter": "Jupiter OPAL 2024.png", "moon:io": "Io highest resolution natural color.png",
    "moon:europa": "Europa-moon.jpg", "moon:ganymede": "Ganymede g1 true-edit1.jpg", "moon:callisto": "Callisto.jpg",
    "planet:saturn": "Saturn with auroras.jpg"   # 17/12/2026 : l'ancienne (2,5 fois plus large que haute) était trop coupée en pleine carte, "moon:mimas": "Mimas Masked.jpg",
    "moon:enceladus": "PIA17202 - Approaching Enceladus.jpg", "moon:rhea": "PIA07763 Rhea full globe5.jpg",
    "moon:titan": "Titan in true color.jpg", "moon:iapetus": "Iapetus as seen by Cassini True Color.png",
    "planet:uranus": "Uranus Voyager2 color calibrated.png", "moon:miranda": "Voyager 2's best image of Miranda.jpg",
    "moon:titania": "Titania (moon) color.jpg", "planet:neptune": "Neptune Voyager2 color calibrated.png",
    "moon:triton": "Triton moon mosaic Voyager 2 (large).jpg", "dwarf:pluto": "Pluto in True Color - High-Res.png",
    "moon:charon": "Charon in True Color - High-Res.png",
    "dwarf:haumea": "Haumea Hubble.png", "dwarf:makemake": "Makemake moon Hubble image only.jpg",
    "dwarf:eris": "Eris and Dysnomia (captured by the Hubble Space Telescope).jpg",
}

def clean(s):
    s = re.sub(r"<[^>]+>", "", s or "")
    return re.sub(r"\s+", " ", html.unescape(s)).strip()

credits = []
for key, f in CHOICE.items():
    v = pool[f]
    lic = v["license"]
    assert "public domain" in lic.lower() or lic.lower().startswith(("pd", "cc0")), (key, lic)
    ext = os.path.splitext(v["url"].split("?")[0])[1].lower()
    name = key.replace(":", "_") + ext
    out = os.path.join(dest, name)
    for attempt in range(6):
        if os.path.exists(out) and os.path.getsize(out) > 1000: break  # déjà téléchargée
        time.sleep(1.5 + attempt * 4)
        r = subprocess.run(["curl", "-s", "--fail", "-L", "-A", UA, "-o", out, v["url"]])
        if r.returncode == 0: break
    else:
        raise RuntimeError("download failed " + key)
    credits.append({"key": key, "photo": name, "file": v["file"], "license": lic,
                    "artist": clean(v["artist"])[:200], "credit": clean(v["credit"])[:200], "source": v["page"],
                    "w": v["w"], "h": v["h"]})
    print(key, "->", name, os.path.getsize(out) // 1024, "Ko |", lic, "|", clean(v["artist"])[:70])

json.dump(credits, open(os.path.join(scr, "credits.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
