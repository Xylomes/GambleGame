import json, sys, urllib.request, urllib.parse

UA = {"User-Agent": "CielProfondCardTool/0.1 (card game asset research)"}
API = "https://en.wikipedia.org/w/api.php"
CAPI = "https://commons.wikimedia.org/w/api.php"

# key -> English Wikipedia article
ARTICLES = {
    "star:sun": "Sun", "planet:mercury": "Mercury (planet)", "planet:venus": "Venus", "planet:earth": "Earth",
    "moon:moon": "Moon", "planet:mars": "Mars", "moon:phobos": "Phobos (moon)", "moon:deimos": "Deimos (moon)",
    "dwarf:ceres": "Ceres (dwarf planet)", "planet:jupiter": "Jupiter", "moon:io": "Io (moon)", "moon:europa": "Europa (moon)",
    "moon:ganymede": "Ganymede (moon)", "moon:callisto": "Callisto (moon)", "planet:saturn": "Saturn", "moon:mimas": "Mimas (moon)",
    "moon:enceladus": "Enceladus", "moon:rhea": "Rhea (moon)", "moon:titan": "Titan (moon)", "moon:iapetus": "Iapetus (moon)",
    "planet:uranus": "Uranus", "moon:miranda": "Miranda (moon)", "moon:titania": "Titania (moon)", "planet:neptune": "Neptune",
    "moon:triton": "Triton (moon)", "dwarf:pluto": "Pluto", "moon:charon": "Charon (moon)", "dwarf:haumea": "Haumea",
    "dwarf:makemake": "Makemake", "dwarf:eris": "Eris (dwarf planet)",
}

import subprocess
def get(url, params):
    import time
    full = url + "?" + urllib.parse.urlencode(params)
    for attempt in range(6):
        time.sleep(1.5 + attempt * 4)
        r = subprocess.run(["curl", "-s", "--fail", "-A", UA["User-Agent"], full], capture_output=True)
        if r.returncode == 0: return json.loads(r.stdout)
    raise RuntimeError("failed " + full)

out = {}
for key, title in ARTICLES.items():
    d = get(API, {"action": "query", "format": "json", "prop": "pageimages", "piprop": "name", "titles": title, "redirects": 1})
    page = next(iter(d["query"]["pages"].values()))
    name = page.get("pageimage")
    if not name:
        out[key] = None; print(key, "NO IMAGE"); continue
    info = get(CAPI, {"action": "query", "format": "json", "prop": "imageinfo", "titles": "File:" + name,
                      "iiprop": "url|extmetadata|size", "iiurlwidth": 1024})
    p = next(iter(info["query"]["pages"].values()))
    if "imageinfo" not in p:
        out[key] = {"file": name, "license": "NOT ON COMMONS"}; print(key, name, "NOT ON COMMONS"); continue
    ii = p["imageinfo"][0]; m = ii.get("extmetadata", {})
    val = lambda k: m.get(k, {}).get("value", "")
    out[key] = {"file": name, "license": val("LicenseShortName"), "artist": val("Artist"), "credit": val("Credit"),
                "url": ii.get("thumburl") or ii["url"], "w": ii["width"], "h": ii["height"], "page": ii.get("descriptionurl")}
    print(key, "|", name, "|", val("LicenseShortName"))

json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
