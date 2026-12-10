import json, sys, time, subprocess, urllib.parse

UA = "CielProfondCardTool/0.1 (card game asset research)"
CAPI = "https://commons.wikimedia.org/w/api.php"
files = [l.strip() for l in open(sys.argv[1], encoding="utf-8") if l.strip()]
out = {}
for i in range(0, len(files), 10):
    chunk = files[i:i+10]
    params = {"action": "query", "format": "json", "titles": "|".join("File:" + f for f in chunk),
              "prop": "imageinfo", "iiprop": "url|extmetadata|size", "iiurlwidth": 1024}
    full = CAPI + "?" + urllib.parse.urlencode(params)
    for attempt in range(6):
        time.sleep(1.5 + attempt * 4)
        r = subprocess.run(["curl", "-s", "--fail", "-A", UA, full], capture_output=True)
        if r.returncode == 0: break
    d = json.loads(r.stdout)
    for p in d["query"]["pages"].values():
        name = p["title"][5:]
        if "imageinfo" not in p: print("MISSING |", name); continue
        ii = p["imageinfo"][0]; m = ii.get("extmetadata", {})
        lic = m.get("LicenseShortName", {}).get("value", "")
        out[name] = {"file": name, "license": lic, "artist": m.get("Artist", {}).get("value", ""),
                     "credit": m.get("Credit", {}).get("value", ""), "url": ii.get("thumburl") or ii["url"],
                     "w": ii["width"], "h": ii["height"], "page": ii.get("descriptionurl")}
        print(ii["width"], "x", ii["height"], "|", name, "|", lic)
json.dump(out, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
