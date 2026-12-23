# Bosse dorée derrière l'onglet Boosters de la barre du bas : python Tools/Logo/make_hump.py -> Assets/Art/UI/Bosse.png
# 320 x 420 unités (image 2x) : 270 au-dessus du bas de l'écran, le reste descend sous la barre (téléphones à bord arrondi).
import os
import numpy as np
from PIL import Image

W, H, TOP, S = 320, 420, 270, 4
y, x = np.mgrid[0:H * S, 0:W * S] / S + .5 / S
t = np.clip((y - 10) / TOP, 0, 1)
half = 148 * (1 - (1 - t) ** 2.4) ** .48                       # arche bien ronde
d = np.where(y < 10, -1, half - abs(x - W / 2))                # distance (horizontale) au bord
gy, gx = np.gradient(d); d = d / np.maximum(1e-6, np.hypot(gx, gy)) / S    # distance vraie, à peu près
k = np.clip((y - 10) / 260, 0, 1)[..., None]
gold = np.array([255, 222, 138]) * (1 - k) + np.array([214, 150, 58]) * k
gold = np.where((d > 5)[..., None] & (d < 8)[..., None], np.array([255, 240, 200]) * (1 - k) + gold * k, gold)   # filet clair
rgb = np.where((d < 5)[..., None], np.array([7, 8, 12]), gold)                                                       # contour sombre
im = Image.fromarray(np.dstack([rgb, np.where(d > 0, 255, 0)]).astype(np.uint8), "RGBA")

im.resize((W * 2, H * 2), Image.LANCZOS).save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets/Art/UI/Bosse.png"))
