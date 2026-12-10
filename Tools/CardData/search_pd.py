import json, sys, time, subprocess, urllib.parse

UA = "CielProfondCardTool/0.1 (card game asset research)"
CAPI = "https://commons.wikimedia.org/w/api.php"

def get(params):
    full = CAPI + "?" + urllib.parse.urlencode(params)
    for attempt in range(6):
        time.sleep(1.5 + attempt * 4)
        r = subprocess.run(["curl", "-s", "--fail", "-A", UA, full], capture_output=True)
        if r.returncode == 0: return json.loads(r.stdout)
    raise RuntimeError("failed " + full)

# key -> Commons search query (searches file pages)
QUERIES = {
    "star:sun": "Sun Solar Dynamics Observatory AIA full disk",
    "planet:earth": "Earth Apollo 17 Blue Marble",
    "moon:moon": "Moon nearside Lunar Reconnaissance Orbiter full",
    "planet:mars": "Mars Viking global mosaic Valles Marineris",
    "moon:europa": "Europa moon Galileo true color",
    "moon:ganymede": "Ganymede Galileo true color full disk",
    "moon:callisto": "Callisto Galileo full disk",
    "moon:titan": "Titan natural color Cassini",
    "moon:miranda": "Miranda Voyager 2 moon",
    "moon:titania": "Titania moon Voyager 2",
    "moon:triton": "Triton moon mosaic Voyager 2",
    "dwarf:makemake": "Makemake Hubble",
    "dwarf:eris": "Eris Dysnomia Hubble",
}

PD = ("public domain", "pd", "cc0")
out = {}
for key, q in QUERIES.items():
    d = get({"action": "query", "format": "json", "generator": "search", "gsrsearch": q + " filetype:bitmap",
             "gsrnamespace": 6, "gsrlimit": 15, "prop": "imageinfo", "iiprop": "url|extmetadata|size", "iiurlwidth": 1024})
    pages = sorted(d.get("query", {}).get("pages", {}).values(), key=lambda p: p.get("index", 99))
    found = []
    for p in pages:
        ii = p["imageinfo"][0]; m = ii.get("extmetadata", {})
        lic = m.get("LicenseShortName", {}).get("value", "")
        if lic.lower().startswith(PD) or "public domain" in lic.lower():
            found.append({"file": p["title"][5:], "license": lic, "artist": m.get("Artist", {}).get("value", ""),
                          "credit": m.get("Credit", {}).get("value", ""), "url": ii.get("thumburl") or ii["url"],
                          "w": ii["width"], "h": ii["height"], "page": ii.get("descriptionurl")})
    out[key] = found
    print("==", key)
    for f in found[:8]: print("   ", f["w"], "x", f["h"], "|", f["file"], "|", f["license"])

json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
