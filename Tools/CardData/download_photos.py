# Télécharge la photo de chaque objet d'un catalogue en 1280 px max (Unity la réduit à 1024)
# dans Assets/Resources/Cards/Photos/<clé>.jpg|png (ex. messier:m31 -> messier_m31.jpg), et écrit credits_<nom>.json.
# Usage : python -I Tools/CardData/download_photos.py messier       (lit catalog_messier.json)
#         python -I Tools/CardData/download_photos.py exploration   (lit catalog_exploration.json)
#         python -I Tools/CardData/download_photos.py caldwell grandes   (seulement les photos de plus de 1280 px)
# Les photos de 1280 px ou moins sont servies en original par Wikimedia, qui les bloque plus vite (429, 10 min) :
# faire d'abord un passage « grandes », puis un passage normal pour les petites (plus lent).
# Relançable : saute les photos déjà là. Une photo posée à la main dans _download (bon nom) est gardée.
# Les photos sont d'abord téléchargées dans Tools/CardData/_download (hors Assets), puis déplacées
# toutes ensemble à la fin : Unity ne voit jamais de fichier à moitié écrit (sinon il réimporte sans arrêt et peut se fermer).
import hashlib, json, os, subprocess, sys, time, urllib.parse

def direct_url(name, width, orig_width):
    # Adresse directe sur upload.wikimedia.org (Special:FilePath redirige maintenant vers thumb.wikimedia.org, parfois bloqué par le réseau).
    # None si le format n'a pas de miniature simple (tif, svg...) : on garde alors Special:FilePath.
    u = name.replace(" ", "_"); h = hashlib.md5(u.encode("utf-8")).hexdigest(); q = urllib.parse.quote(u)
    base = "https://upload.wikimedia.org/wikipedia/commons/"
    if orig_width <= width: return base + "%s/%s/%s" % (h[0], h[:2], q)          # plus petite que demandé : l'original
    if os.path.splitext(u)[1].lower() not in (".jpg", ".jpeg", ".png"): return None
    return base + "thumb/%s/%s/%s/%dpx-%s" % (h[0], h[:2], q, width, q)

UA = "CielProfondCardTool/0.1 (card game asset research)"
HERE = os.path.dirname(os.path.abspath(__file__))
NAME = sys.argv[1]
BIG_ONLY = sys.argv[2:] == ["grandes"]
DEST = os.path.join(HERE, "..", "..", "Assets", "Resources", "Cards", "Photos")
STAGE = os.path.join(HERE, "_download")
os.makedirs(STAGE, exist_ok=True)

def complete(path):  # image entière ? (début ET fin du fichier JPEG/PNG)
    if not os.path.exists(path) or os.path.getsize(path) < 1000: return False
    data = open(path, "rb").read()
    if data.startswith(b"\xff\xd8"): return data.rstrip(b"\0\r\n ").endswith(b"\xff\xd9")  # certains JPEG finissent par un retour à la ligne
    if data.startswith(b"\x89PNG"): return b"IEND" in data[-16:]
    return False

credits, failed, ready = [], [], []
for obj in json.load(open(os.path.join(HERE, "catalog_%s.json" % NAME), encoding="utf-8")):
    key = obj.get("key") or "messier:m%d" % obj["messier"]
    if not obj.get("photoInfo"): failed.append(key); print("PAS DE PHOTO", key, flush=True); continue
    p = obj["photoInfo"][0]
    small = p["width"] <= 1280   # Wikimedia renvoie l'original (limite plus stricte)
    width = 960 if 960 < p["width"] <= 1280 else 1280   # 960 = autre taille standard : une miniature plutôt que l'original
    if BIG_ONLY and small: continue
    name = p["file"].removeprefix("File:")
    ext = os.path.splitext(name)[1].lower().replace(".jpeg", ".jpg")
    if ext not in (".jpg", ".png"): ext = ".jpg"   # .tif/.svg... : Commons renvoie une miniature en JPEG
    photo = key.replace(":", "_") + ext
    final, tmp = os.path.join(DEST, photo), os.path.join(STAGE, photo)
    if os.path.exists(final) and not complete(final): os.remove(final)  # reste d'un essai interrompu
    url = "https://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(name) + "?width=%d" % width  # taille standard de Wikimedia (les autres déclenchent des refus 429)
    url = direct_url(name, 960 if p["width"] <= 960 else width, p["width"]) or url
    for attempt in range(2):   # 2 essais au plus : une photo qui bloque est sautée (liste à la fin), on ne s'acharne pas
        if complete(final) or complete(tmp): break
        time.sleep((60 if small else 8) + attempt * (300 if small else 30))  # poli avec Wikimedia, qui répond 429 (trop de demandes, 10 min de blocage) si on va trop vite (~20 photos en 2 min = bloqué)
        code = subprocess.run(["curl", "-s", "--fail", "-L", "-A", UA, "-o", tmp, "-w", "%{http_code}", url],
                              capture_output=True, text=True).stdout.strip()
        if code != "200": print("  essai", attempt + 1, "raté (code", code + ")", key, flush=True)
        if code == "429":   # bloqué : réessayer pendant le blocage le prolonge, on attend qu'il soit fini (10 min)
            print("429 (trop de demandes), pause de 11 min", key, flush=True); time.sleep(660)
    if not (complete(final) or complete(tmp)):   # vérifié après le dernier essai, qui peut avoir réussi
        if os.path.exists(tmp): os.remove(tmp)
        failed.append(key); print("BLOQUÉE, sautée :", key, url, flush=True); continue
    if complete(tmp): ready.append((tmp, final))
    credits.append({"key": key, "photo": photo, "file": name,
                    "license": p["license"], "artist": p["artist"][:200], "credit": p["credit"][:200],
                    "source": "https://commons.wikimedia.org/wiki/File:" + urllib.parse.quote(name),
                    "w": p["width"], "h": p["height"]})
    print(key, "ok", flush=True)

for tmp, final in ready: os.replace(tmp, final)
json.dump(credits, open(os.path.join(HERE, "credits_%s.json" % NAME), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("FIN :", len(credits), "photos,", len(failed), "échecs", failed, flush=True)
