# Barre du bas « Cockpit » et bouton aux coins coupés : python Tools/Logo/make_cockpit.py -> Assets/Art/UI/Cockpit.png, Cockpit_trait.png et Coupe.png
# Cockpit : 1080 x 270 unités, posé sur le bas de la barre (haute de 196) ; le milieu monte à 258.
import os
import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Art/UI/")
W, H, S, K = 1080, 270, 1.5, 3                                 # S : taille de l'image, K : dessinée 3 fois plus grande puis réduite
BAR, TOP = 196, 258
DARK = [7, 8, 12]
lin = lambda v: ((v / 255 + .055) / 1.055) ** 2.4            # Unity mélange les couleurs en linéaire
Z = S * K
def pts(p): return [(x * Z, (H - y) * Z) for x, y in p]
def mask(draw):
    im = Image.new("L", (int(W * Z), int(H * Z))); draw(ImageDraw.Draw(im)); return np.asarray(im.resize((int(W * S), int(H * S)), Image.LANCZOS)) / 255.
path = [(-20, BAR), (346, BAR), (408, TOP), (672, TOP), (734, BAR), (1100, BAR)]
body = mask(lambda d: d.polygon(pts([(300, 0), (300, BAR), *path[1:5], (780, BAR), (780, 0)]), fill=255))
line = mask(lambda d: d.line(pts(path), fill=255, width=round(4 * Z), joint="curve"))
tab = mask(lambda d: d.polygon(pts([(470, TOP), (610, TOP), (602, TOP - 10), (478, TOP - 10)]), fill=255))
y, x = np.mgrid[0:int(H * S), 0:int(W * S)] / S; y = H - y
glow = .28 * np.clip(1 - np.hypot(x - 540, y - 250) / 230, 0, 1)
fade = np.clip(np.minimum(x, W - x) / 378, 0, 1)
gold = np.maximum(line * fade, tab)
soft = np.clip(np.minimum(x - 300, 780 - x) / 90, 0, 1) * np.clip(y / 40, 0, 1)   # dans la barre, les bords se fondent : pas de cassure dans le noir
body = np.where(y < BAR, body * soft, body)
glow = (lin(8 + 179 * glow) - lin(8)) / (lin(187) - lin(8)) * body    # même lueur que la maquette, une fois mélangée par Unity
def save(rgb, a, name): Image.fromarray(np.dstack([np.broadcast_to(c, a.shape) for c in rgb] + [255 * a]).round().astype(np.uint8), "RGBA").save(OUT + name)
save(DARK, body, "Cockpit.png")
# Trait et lueur en gris clair, teintés par la palette. La lueur est dans le gris, pas dans la transparence : sinon elle fait des anneaux
ga = np.clip(glow / .02, 0, 1); a = gold + (1 - gold) * ga; grey = (gold + (1 - gold) * np.maximum(glow, .02) * ga) / np.maximum(a, 1e-6)
grey = 255 * (1.055 * np.clip(grey, 1e-6, 1) ** (1 / 2.4) - .055); save([grey] * 3, a, "Cockpit_trait.png")

# Bouton blanc étirable (bords de 56) : coin coupé de 48 pixels, affiché 30 unités avec « Pixels Per Unit Multiplier » = 1,6
im = Image.new("L", (1024, 1024)); c = 48 * 8; n = 1023
ImageDraw.Draw(im).polygon([(c, 0), (n - c, 0), (n, c), (n, n - c), (n - c, n), (c, n), (0, n - c), (0, c)], fill=255)
im = im.resize((128, 128), Image.LANCZOS); white = Image.new("RGBA", im.size, "white"); white.putalpha(im); white.save(OUT + "Coupe.png")
