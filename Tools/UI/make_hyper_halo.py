# Fabrique Assets/Art/UI/Halo_hyper.png : le contour des Hyper sur les petites cartes de combat (prefab ConquestTile, objet Hyper/Halo).
# Trait blanc épais + flammes bleu électrique et violettes vers l'extérieur : rien à voir avec le trait bleu ciel des Lunaires.
# Image étirable (9 morceaux) : bord = BORD px de chaque côté. Usage : python -P Tools/UI/make_hyper_halo.py
import os
import numpy as np
from PIL import Image
M, R, LINE, C = 40, 16, 8, 16      # marge pour la lueur, rayon des coins de la carte, épaisseur du trait, partie étirée
BORD = M + R + 8
N = 2 * BORD + C; S = 4
y, x = (np.mgrid[0:N * S, 0:N * S] + .5) / S - N / 2
h = N / 2 - M - R
d = np.hypot(np.maximum(np.abs(x) - h, 0), np.maximum(np.abs(y) - h, 0)) + np.minimum(np.maximum(np.abs(x), np.abs(y)) - h, 0) - R   # distance au bord de la carte (<0 dedans)
white = np.clip(1 - np.abs(d + LINE / 2) + LINE / 2, 0, 1)
out = np.where(d > 0, np.exp(-d / 11) * np.clip((M - d) / 14, 0, 1), 0)
inn = np.where(d <= 0, np.exp((d + LINE) / 7) * .75, 0) * (d < -LINE)
k = np.clip(d / 26, 0, 1)[..., None]
blue = np.array([.30, .50, 1.]) * (1 - k) + np.array([.50, .22, 1.]) * k
a = np.clip(np.maximum(white, np.maximum(out, inn)), 0, 1)
rgb = blue * (1 - white[..., None]) + np.array([.93, .97, 1.]) * white[..., None]
im = np.concatenate([rgb * a[..., None], a[..., None]], 2).reshape(N, S, N, S, 4).mean((1, 3))
im[..., :3] /= np.maximum(im[..., 3:], 1e-4)
p = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Art", "UI", "Halo_hyper.png")
Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype("uint8"), "RGBA").save(p); print(N, "px, bord", BORD, "marge", M)
